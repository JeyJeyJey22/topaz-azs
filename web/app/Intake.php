<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

final class Intake
{
    // New products use an external code until TOPAZ assigns its own numeric ID.
    public static function pending(?array $catalog,?string $worker):array {
        $known=[];
        foreach($catalog['items']??[] as $i)foreach($i['codes'] as $c)$known[$i['ext'].'/'.$c]=true;
        $jobs=DB::table('station_jobs')->where(['worker'=>$worker,'kind'=>'product'])->pluck('status','target');
        $out=[];
        foreach(Sites::table('intake_products')->orderByDesc('id')->get() as $row){
            if(isset($known[$row->ext.'/'.$row->barcode]))continue;
            $out[]=self::card($row,$jobs[$row->id]??null);
        }
        return $out;
    }

    private static function card($row,?string $status):array {
        return ['item'=>-$row->id,'delivery'=>$status,'codes'=>[$row->barcode],'pending'=>true]
            +json_decode($row->payload,true,8,JSON_THROW_ON_ERROR);
    }

    public function create(Request $r){
        $v=$r->validate(['name'=>'required|string|max:128','barcode'=>['required','string','regex:/^[0-9A-Za-z._+-]{1,40}$/D'],
            'template'=>'required|integer|min:1','priceType'=>'required|integer','price'=>'required|integer|min:1|max:1000000000']);
        return DB::transaction(function()use($r,$v){
            $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
            abort_if((bool)$site->outbound!==$r->boolean('auto'),409,'Режим записи изменился. Обновите страницу.');
            if($site->outbound)self::permit($site,$r);
            $catalog=ShopCatalog::latest();
            $source=collect($catalog['items']??[])->firstWhere('item',(int)$v['template']);
            abort_unless($source&&!$source['service']&&!($source['restricted']??false)&&isset($catalog['prices'][$v['priceType']]),
                409,'Выберите обычный товар из актуального каталога и вид цены.');
            $code=$v['barcode'];
            foreach($catalog['items'] as $i)abort_if(in_array($code,$i['codes'],true),409,'Код уже есть в ТОПАЗе. Обновите каталог.');
            foreach(['items'=>'barcode','item_codes'=>'code','intake_products'=>'barcode'] as $table=>$field)
                abort_if(Sites::table($table)->where($field,$code)->exists(),409,'Код уже занят. Обновите каталог и отсканируйте ещё раз.');
            $ext='S'.strtoupper(bin2hex(random_bytes(7)));
            $data=['name'=>trim($v['name']),'barcode'=>$code,'ext'=>$ext,'template'=>$source['item'],
                'templateName'=>$source['name'],'unit'=>$source['unit'],'group'=>$source['group'],'ndsId'=>$source['ndsId'],
                'price'=>(int)$v['price'],'priceType'=>(int)$v['priceType']];
            abort_if($data['name']===''||preg_match('/[\x00-\x1f]/',$data['name']),422,'Проверьте название товара.');
            $id=Sites::table('intake_products')->insertGetId(Sites::key()+['barcode'=>$code,'ext'=>$ext,
                'payload'=>json_encode($data,JSON_THROW_ON_ERROR|JSON_UNESCAPED_UNICODE)]);
            if($site->outbound)StationJobs::queue($site,'product',$id,$data);
            Audit::record('items','Создание по штрихкоду',$data['name'],[],['Код'=>$code,'Образец'=>$source['name'],
                'Цена'=>Audit::money($data['price']),'Внешний код'=>$ext],force:true);
            return self::card(Sites::table('intake_products')->find($id),$site->outbound?'queued':null);
        },3);
    }

    private static function permit($site,Request $r):void {
        abort_unless(Access::can($r,'topaz.send'),403,'Требуется право отправки в ТОПАЗ.');
        abort_unless($site->outbound&&$site->writer_version==='5',409,'Для новых товаров требуется настроить службу «Соло · Приёмка» и включить запись.');
    }

    public function send(Request $r,int $id){
        return DB::transaction(function()use($r,$id){
            $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
            self::permit($site,$r);
            $row=Sites::table('intake_products')->find($id);
            abort_unless($row,404);
            abort_if(DB::table('station_jobs')->where(['kind'=>'product','target'=>$id])->exists(),409,'Товар уже передан.');
            StationJobs::queue($site,'product',$id,json_decode($row->payload,true,8,JSON_THROW_ON_ERROR));
            Audit::record('items','Отправка нового товара',$row->ext,force:true);
            return ['ok'=>true];
        });
    }
}
