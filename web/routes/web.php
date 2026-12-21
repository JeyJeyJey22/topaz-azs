<?php
use Illuminate\Support\Facades\{Route,DB,RateLimiter};
use Illuminate\Http\Request;
use App\ConsoleData;

Route::get('/',function(){
    $csrf=csrf_token();
    return response(<<<HTML
<!doctype html><html lang="ru" data-type="software"><head>
<meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Станция · Управление АЗС</title><meta name="theme-color" content="#122f2b">
<meta name="page-type" content="software"><meta name="site-kind" content="software">
<meta name="csrf-token" content="$csrf"><link rel="icon" href="/mark.svg">
<link rel="stylesheet" href="/app.css"><script defer src="/app.js"></script>
</head><body style="margin:0"><div id="root"></div></body></html>
HTML)->header('Cache-Control','private,no-store');
});
Route::post('/login',function(Request $r){
    $key='login:'.$r->ip();
    abort_if(RateLimiter::tooManyAttempts($key,6),429,'Повторите через минуту.');
    RateLimiter::hit($key,60);
    $v=$r->validate(['user'=>'required|string|max:80','password'=>'required|string|max:200']);
    abort_unless(password_verify($v['password'],config('station.password'))&&hash_equals(config('station.user'),$v['user']),401,'Проверьте логин и пароль.');
    RateLimiter::clear($key);
    $r->session()->regenerate(true);$r->session()->put('admin',true);
    return ['csrf'=>csrf_token()];
});
Route::post('/logout',function(Request $r){$r->session()->invalidate();$r->session()->regenerateToken();return ['ok'=>true];});
Route::middleware([App\Admin::class])->group(function(){
    Route::post('/api/catalog-trial',[App\CatalogTrial::class,'issue']);
    Route::get('/api/catalog-trial',[App\CatalogTrial::class,'status']);
    Route::get('/api/dashboard',fn()=>ConsoleData::all());
    Route::get('/api/shifts/{sid}',function(int $sid){
        $q=DB::table('shifts')->where('sid',$sid)->first();
        abort_unless($q,404);
        return response($q->payload)->header('Content-Type','application/json');
    })->whereNumber('sid');
    Route::post('/api/station',function(Request $r){
        $in=$r->validate(['name'=>'required|string|max:70']);
        DB::table('stations')->where('id',1)->update(['name'=>trim($in['name'])]);return ['ok'=>true];
    });
    Route::post('/api/link',function(Request $r){
        $id=strtolower($r->validate(['worker'=>'required|regex:/^[0-9a-fA-F]{32}$/D'])['worker']);
        return DB::transaction(function()use($id){
            $s=DB::table('stations')->lockForUpdate()->find(1);
            abort_if($s->worker && $s->worker!==$id && $s->seen,409,'Кабинет уже получал данные с другой станции.');
            $plain=bin2hex(random_bytes(32));
            DB::table('stations')->where('id',1)->update(['worker'=>$id,'token'=>hash('sha256',$plain)]);
            return ['token'=>$plain];
        });
    });
    Route::post('/api/partner',function(Request $r){
        $v=$r->validate(['pid'=>'required|integer|min:1|max:2147483647','name'=>'required|string|max:120','opening'=>'required|integer|between:-100000000000,100000000000']);
        DB::table('partners')->updateOrInsert(['pid'=>$v['pid']],['name'=>trim($v['name']),'opening'=>$v['opening']]);return ['ok'=>true];
    });
    Route::post('/api/payment',function(Request $r){
        $v=$r->validate(['pid'=>'required|integer|min:1|max:2147483647','amount'=>'required|integer|min:1|max:100000000000','paid'=>'required|date_format:Y-m-d','note'=>'nullable|string|max:180','request_id'=>'required|uuid']);
        $v['note']=$v['note']??'';
        DB::table('payments')->insertOrIgnore($v);return ['ok'=>true];
    });
    Route::post('/api/payments/{id}/void',function(int $id){
        DB::table('payments')->where('id',$id)->whereNull('voided')->update(['voided'=>gmdate('c')]);return ['ok'=>true];
    })->whereNumber('id');
    Route::post('/api/item',function(Request $r){
        $v=$r->validate(['item'=>'required|integer|min:1|max:2147483647','name'=>'required|string|max:150','price'=>'required|integer|min:0|max:1000000000','barcode'=>'nullable|string|max:64','unit'=>'required|string|max:15']);
        $v['barcode']=trim($v['barcode']??'')?:null;
        abort_if($v['barcode']&&DB::table('items')->where('barcode',$v['barcode'])->where('item','<>',$v['item'])->exists(),409,'Штрихкод уже используется.');
        DB::table('items')->updateOrInsert(['item'=>$v['item']],$v);return ['ok'=>true];
    });
    Route::post('/api/stock',function(Request $r){
        $v=$r->validate(['item'=>'required|integer|min:1|max:2147483647','warehouse'=>'required|integer|min:1|max:2147483647','qty'=>'required|integer|min:1|max:100000000000','kind'=>'required|in:receipt,opening,writeoff','date'=>'required|date_format:Y-m-d','reference'=>'required|string|max:150','request_id'=>'required|uuid']);
        abort_unless(DB::table('items')->where('item',$v['item'])->exists()
            || in_array((int)$v['item'],array_column(App\ShopCatalog::latest()['items']??[],'item'),true),422,'Нет такого товара.');
        if($v['kind']==='writeoff')$v['qty']=-$v['qty'];
        DB::table('stock_entries')->insertOrIgnore($v);return ['ok'=>true];
    });
});
