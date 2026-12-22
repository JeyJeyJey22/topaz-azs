<?php
use Illuminate\Support\Facades\{Route,DB,RateLimiter};
use Illuminate\Http\Request;
use App\{ConsoleData,Access,Audit,Sites};

Route::get('/',function(){
    $csrf=csrf_token();
    return response(<<<HTML
<!doctype html><html lang="ru" data-type="software"><head>
<meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Соло · Управление АЗС</title><meta name="theme-color" content="#d61002">
<meta name="page-type" content="software"><meta name="site-kind" content="software">
<meta name="csrf-token" content="$csrf"><link rel="icon" href="/mark.svg?solo">
<link rel="stylesheet" href="/app.css"><script defer src="/app.js"></script>
</head><body style="margin:0"><div id="root"></div></body></html>
HTML)->header('Cache-Control','private,no-store');
});
Route::post('/login',function(Request $r){
    $key='login:'.$r->ip();
    abort_if(RateLimiter::tooManyAttempts($key,6),429,'Повторите через минуту.');
    RateLimiter::hit($key,60);
    $v=$r->validate(['user'=>'required|string|max:80','password'=>'required|string|max:200']);
    Access::login($r,$v['user'],$v['password']);
    RateLimiter::clear($key);
    return ['csrf'=>csrf_token()];
});
Route::post('/logout',function(Request $r){$r->session()->invalidate();$r->session()->regenerateToken();return ['ok'=>true];});
Route::middleware([App\Admin::class])->group(function(){
    Route::get('/api/retail',[App\RetailSync::class,'index']);
    Route::post('/api/retail',[App\RetailSync::class,'manage']);
    Route::get('/api/access',[Access::class,'index']);
    Route::post('/api/roles/{id?}',[Access::class,'role'])->whereNumber('id');
    Route::post('/api/roles/{id}/remove',[Access::class,'removeRole'])->whereNumber('id');
    Route::post('/api/employees/{id?}',[Access::class,'employee'])->whereNumber('id');
    Route::post('/api/password',[Access::class,'changePassword'])->name('password');
    Route::post('/api/outbound',[App\StationJobs::class,'toggle'])->name('topaz.manage');
    Route::post('/api/jobs/{job}/retry',[App\StationJobs::class,'retry'])->whereUuid('job')->name('topaz.retry');
    Route::match(['get','post'],'/api/onec/{id?}',[App\OneC::class,'export'])->whereNumber('id')->name('onec.export');
    Route::get('/api/bills',[App\SupplierBill::class,'index'])->name('bills.view');
    Route::post('/api/bills',[App\SupplierBill::class,'save'])->name('bills.create');
    Route::post('/api/bills/{id}/send',[App\SupplierBill::class,'send'])->whereNumber('id')->name('bills.create');
    Route::post('/api/bills/{id}/xml',[App\SupplierBill::class,'download'])->whereNumber('id')->name('bills.xml');
    Route::post('/api/catalog-trial',[App\CatalogTrial::class,'issue']);
    Route::get('/api/catalog-trial',[App\CatalogTrial::class,'status']);
    Route::get('/api/summary/{format?}',[App\FuelReport::class,'index'])->where('format','csv')->name('reports.view');
    Route::get('/api/dashboard',fn(Request $r)=>ConsoleData::all($r->attributes->get('actor')))->name('dashboard');
    Route::get('/api/shifts/{sid}/csv',fn(Request $r,int $sid)=>ConsoleData::csv($r->attributes->get('actor'),$sid))
        ->whereNumber('sid')->name('reports.export');
    Route::get('/api/shifts/{sid}',function(Request $r,int $sid){
        $q=Sites::table('shifts')->where('sid',$sid)->first();
        abort_unless($q,404);
        if($r->attributes->get('actor')['owner'])return response($q->payload)->header('Content-Type','application/json');
        $data=json_decode($q->payload,true,512,JSON_THROW_ON_ERROR)['data'];
        $rows=fn($key,$fields)=>array_map(fn($row)=>array_intersect_key($row,array_flip(explode(' ',$fields))),$data[$key]??[]);
        $out=[];
        if(Access::can($r,'fuel.view'))$out['fuel']=$rows('fuel','number at tankId modeName status ordered volume amount');
        if(Access::can($r,'shop.view')){
            $out['shop']=$rows('shop','id at modeName status returnFlag');
            $out['lines']=$rows('lines','headId itemId quantity price total');
        }
        return ['data'=>$out];
    })->whereNumber('sid')->name('shift.details');
    Route::get('/api/audit',[Audit::class,'index'])->name('audit.view');
    Route::post('/api/stations',[Sites::class,'create']);
    Route::post('/api/station',[Sites::class,'rename']);
    Route::post('/api/link',function(Request $r){
        $id=strtolower($r->validate(['worker'=>'required|regex:/^[0-9a-fA-F]{32}$/D'])['worker']);
        return DB::transaction(function()use($id){
            DB::table('stations')->where('id',1)->lockForUpdate()->first();
            $s=DB::table('stations')->lockForUpdate()->find(Sites::id());
            abort_if(DB::table('stations')->where('worker',$id)->where('id','<>',$s->id)->exists(),409,'Воркер подключён к другой АЗС.');
            abort_if($s->worker && $s->worker!==$id && $s->seen,409,'Эта АЗС уже получала данные другого воркера.');
            $plain=bin2hex(random_bytes(32));
            DB::table('stations')->where('id',Sites::id())->update(['worker'=>$id,'token'=>hash('sha256',$plain)]+($s->worker===$id?[]:['writer_seen'=>null,'writer_version'=>null]));
            Audit::record('station',$s->worker===$id?'Замена токена':'Подключение воркера',$s->name,['ID воркера'=>$s->worker],['ID воркера'=>$id],force:true);
            return ['token'=>$plain];
        });
    });
    Route::post('/api/partner',function(Request $r){
        $v=$r->validate(['pid'=>'required|integer|min:1|max:2147483647','name'=>'required|string|max:120','opening'=>'required|integer|between:-100000000000,100000000000']);
        return DB::transaction(function()use($v){
            DB::table('stations')->lockForUpdate()->find(Sites::id());
            $old=Sites::table('partners')->where('pid',$v['pid'])->first();
            $name=trim($v['name']);
            Sites::table('partners')->updateOrInsert(Sites::key()+['pid'=>$v['pid']],['name'=>$name,'opening'=>$v['opening']]);
            Audit::record('partners',$old?'Изменение контрагента':'Создание карточки','№ '.$v['pid'].' · '.$name,
                $old?['Название'=>$old->name,'Начальный долг'=>Audit::money($old->opening)]:[],
                ['Название'=>$name,'Начальный долг'=>Audit::money($v['opening'])]);
            return ['ok'=>true];
        });
    })->name('partners.edit');
    Route::post('/api/payment',function(Request $r){
        $v=$r->validate(['pid'=>'required|integer|min:1|max:2147483647','amount'=>'required|integer|min:1|max:100000000000','paid'=>'required|date_format:Y-m-d','note'=>'nullable|string|max:180','request_id'=>'required|uuid']);
        $v['note']=$v['note']??'';
        return DB::transaction(function()use($v){
            if(Sites::table('payments')->insertOrIgnore(Sites::key()+$v)){
                $id=Sites::table('payments')->where('request_id',$v['request_id'])->value('id');
                Audit::record('payments','Внесение оплаты','Оплата № '.$id.' · контрагент № '.$v['pid'],[],
                    ['Сумма'=>Audit::money($v['amount']),'Дата'=>$v['paid'],'Основание'=>$v['note']?:null]);
            }
            return ['ok'=>true];
        });
    })->name('payments.add');
    Route::post('/api/payments/{id}/void',function(int $id){
        return DB::transaction(function()use($id){
            $payment=Sites::table('payments')->lockForUpdate()->find($id);
            abort_unless($payment,404);
            if(!$payment->voided){
                Sites::table('payments')->where('id',$id)->update(['voided'=>gmdate('c')]);
                Audit::record('payments','Отмена оплаты',"Оплата № $id · контрагент № $payment->pid · ".Audit::money($payment->amount),
                    ['Статус'=>'Учтена'],['Статус'=>'Отменена']);
            }
            return ['ok'=>true];
        });
    })->whereNumber('id')->name('payments.void');
    Route::post('/api/intake',[App\Intake::class,'create'])->name('items.edit');
    Route::post('/api/intake/{id}/send',[App\Intake::class,'send'])->whereNumber('id')->name('items.edit');
    Route::post('/api/item',function(Request $r){
        $v=$r->validate(['item'=>'required|integer|min:1|max:2147483647','name'=>'required|string|max:150','price'=>'required|integer|min:0|max:1000000000','barcode'=>'nullable|string|max:64','unit'=>'required|string|max:15']);
        $options=$r->validate(['codes'=>'sometimes|array|list|max:50','codes.*'=>'required|string|max:64',
            'price_type'=>'nullable|integer|between:0,2147483647']);
        return DB::transaction(function()use($v,$options,$r){
            $station=DB::table('stations')->lockForUpdate()->find(Sites::id());
            abort_if($station->outbound && !Access::can($r,'topaz.send'),403,'Для сохранения нужна отправка в ТОПАЗ.');
            abort_if((bool)$station->outbound!==$r->boolean('auto'),409,'Режим записи изменился. Обновите страницу.');
            $catalog=App\ShopCatalog::latest();
            $id=(int)$v['item'];
            $codes=$options['codes']??array_merge([$v['barcode']??''],Sites::table('item_codes')->where('item',$id)->pluck('code')->all());
            $codes=array_values(array_filter(array_map('trim',$codes),'strlen'));
            abort_if(count($codes)!==count(array_unique($codes)),409,'Штрихкод повторяется в карточке.');
            foreach($codes as $code)abort_if(preg_match('/[\x00-\x1f\x7f]/',$code),422);
            if(isset($options['price_type'])){
                abort_unless(isset($catalog['prices'][$options['price_type']]),409,'Обновите каталог и выберите вид цены.');
            }
            if(array_key_exists('price_type',$options))$v['price_type']=$options['price_type'];
            foreach($catalog['items']??[] as $other){
                if($other['item']!=$id && array_intersect($other['codes'],$codes)){
                    abort(409,'Штрихкод уже есть в ТОПАЗе у товара № '.$other['item'].' «'.$other['name'].'».');
                }
            }
            foreach(['items'=>'barcode','item_codes'=>'code'] as $table=>$field){
                $owner=Sites::table($table)->where('item','<>',$id)->whereIn($field,$codes)->value('item');
                abort_if($owner!==null,409,'Штрихкод уже назначен товару № '.$owner.'.');
            }
            $source=collect($catalog['items']??[])->firstWhere('item',$id);
            foreach(Sites::table('intake_products')->whereIn('barcode',$codes)->get() as $card)
                abort_if($card->ext!==($source['ext']??null),409,'Код занят новой карточкой из приёмки.');
            if($station->outbound)App\StationJobs::item($station,$catalog,$v,$codes);
            $old=Sites::table('items')->where('item',$id)->first();
            $priorCodes=[];
            if($old){
                if($old->barcode!==null)$priorCodes[]=$old->barcode;
                $priorCodes=array_merge($priorCodes,Sites::table('item_codes')->where('item',$id)->pluck('code')->all());
                if(!array_key_exists('price_type',$v))$v['price_type']=$old->price_type;
            }elseif($source=collect($catalog['items']??[])->firstWhere('item',$id)){
                $priorCodes=$source['codes'];
                $prices=collect($source['prices']);
                $type=$v['price_type']??($prices->count()===1?$prices->first()['type']:null);
                $old=(object)['name'=>$source['name'],'unit'=>$source['unit']??null,'price_type'=>$type,
                    'price'=>$type===null?null:($prices->firstWhere('type',$type)['price']??null)];
            }
            $labels=(array)($catalog['prices']??[]);
            Audit::record('items',($old?'Изменение товара':'Создание товара').($station->outbound?' · в очереди ТОПАЗа':''),
                "№ $id · ".$v['name'],Audit::product($old,$priorCodes,$labels),Audit::product((object)$v,$codes,$labels),force:(bool)$station->outbound);
            $v['barcode']=array_shift($codes);
            Sites::table('items')->updateOrInsert(Sites::key()+['item'=>$id],$v);
            Sites::table('item_codes')->where('item',$id)->delete();
            foreach($codes as $code)Sites::table('item_codes')->insert(Sites::key()+['item'=>$id,'code'=>$code]);
            return ['ok'=>true];
        },3);
    })->name('items.edit');
    Route::post('/api/stock',function(Request $r){
        $v=$r->validate(['item'=>'required|integer|min:1|max:2147483647','warehouse'=>'required|integer|min:1|max:2147483647','qty'=>'required|integer|min:1|max:100000000000','kind'=>'required|in:receipt,opening,writeoff','date'=>'required|date_format:Y-m-d','reference'=>'required|string|max:150','request_id'=>'required|uuid']);
        abort_unless(Sites::table('items')->where('item',$v['item'])->exists()
            || in_array((int)$v['item'],array_column(App\ShopCatalog::latest()['items']??[],'item'),true),422,'Нет такого товара.');
        if($v['kind']==='writeoff')$v['qty']=-$v['qty'];
        return DB::transaction(function()use($v){
            if(Sites::table('stock_entries')->insertOrIgnore(Sites::key()+$v)){
                $kind=['writeoff'=>'Списание','receipt'=>'Приход','opening'=>'Начальный остаток'][$v['kind']];
                Audit::record('stock',$kind,'Товар № '.$v['item'].' · склад № '.$v['warehouse'],[],
                    ['Количество'=>number_format($v['qty']/1000,3,',',' '),'Дата'=>$v['date'],'Основание'=>$v['reference']]);
            }
            return ['ok'=>true];
        });
    })->name('stock.edit');
});
