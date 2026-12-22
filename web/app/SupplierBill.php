<?php
namespace App;

use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

final class SupplierBill
{
    public function index()
    {
        $statuses=DB::table('station_jobs')->where('worker',DB::table('stations')->where('id',Sites::id())->value('worker'))->where('kind','bill')->pluck('status','target');
        return response()->json(Sites::table('supplier_bills')->orderByDesc('id')->get()->map(
            fn($r)=>['id'=>$r->id,'exported'=>$r->exported,'delivery'=>$statuses[$r->id]??null]+json_decode($r->payload,true,16,JSON_THROW_ON_ERROR)
        ))->header('Cache-Control','private,no-store');
    }

    public function save(Request $request)
    {
        $code='required|string|max:64|regex:/^[^\x00-\x1F]+$/uD';
        $bill=$request->validate([
            'number'=>$code,'date'=>'required|date_format:Y-m-d|after_or_equal:2000-01-01|before:2100-01-01',
            'topaz'=>['nullable','string','regex:/^[0-9]{1,10}$/D'],
            'supplier'=>$code,'partner'=>$code,'storage'=>$code,'priceType'=>$code,
            'within'=>'required|boolean','lines'=>'required|array|list|min:1|max:200',
            'lines.*'=>'array:name,item,unit,nds,qty,price,factor,total',
            'lines.*.name'=>'required|string|max:200','lines.*.item'=>$code,
            'lines.*.unit'=>$code,'lines.*.nds'=>$code,
            'lines.*.qty'=>['required','string','regex:/^\d{1,7}(\.\d{1,3})?$/D'],
            'lines.*.factor'=>['required','string','regex:/^\d{1,7}(\.\d{1,3})?$/D'],
            'lines.*.price'=>['required','string','regex:/^\d{1,7}(\.\d{1,2})?$/D'],
            'lines.*.total'=>['required','string','regex:/^\d{1,10}(\.\d{1,2})?$/D'],
        ]);
        foreach(['supplier','partner','number','storage','priceType'] as $field){
            $bill[$field]=trim($bill[$field]);
        }
        if(($bill['topaz']??'')==='')$bill['topaz']=$bill['number'];
        abort_unless(preg_match('/^[0-9]{1,10}$/D',$bill['topaz']) && (int)$bill['topaz']>=1 && (int)$bill['topaz']<=2147483647,422);
        $bill['sum']='0.00';
        foreach($bill['lines'] as &$line){
            foreach(['item','unit','nds'] as $field)$line[$field]=trim($line[$field]);
            abort_if(bccomp($line['qty'],'0',3)<=0 || bccomp($line['factor'],'0',3)<=0,422);
            $line['amount']=bcadd(bcmul($line['qty'],$line['price'],5),'0.005',2);
            $cmp=bccomp($line['total'],$line['amount'],2);
            abort_if($cmp<0 || ($bill['within'] && $cmp!==0),422);
            $bill['sum']=bcadd($bill['sum'],$line['total'],2);
        }
        unset($line);
        self::xml($bill);
        $number=ctype_digit($bill['number'])?ltrim($bill['number'],'0'):$bill['number'];
        $key=hash('sha256',mb_strtolower(json_encode([$bill['partner'],$bill['date'],$number],JSON_UNESCAPED_UNICODE)));
        return DB::transaction(function()use($bill,$key,$request){
        $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
        abort_if($site->outbound && !Access::can($request,'topaz.send'),403,'Для сохранения нужна отправка в ТОПАЗ.');
        abort_if((bool)$site->outbound!==$request->boolean('auto'),409,'Режим записи изменился. Обновите страницу.');
        $bill['within']=(bool)$bill['within'];
        $inserted=Sites::table('supplier_bills')->insertOrIgnore(Sites::key()+[
            'identity'=>$key,'payload'=>json_encode($bill,JSON_UNESCAPED_UNICODE|JSON_THROW_ON_ERROR)
        ]);
        abort_unless($inserted,409,'Накладная этого поставщика с таким номером и датой уже есть в журнале.');
        $id=Sites::table('supplier_bills')->where('identity',$key)->value('id');
        if($site->outbound)self::enqueue($site,$id,$bill);
        $fields=['Дата'=>$bill['date'],'Поставщик'=>$bill['supplier'],'Контрагент'=>$bill['partner'],'Склад'=>$bill['storage'],
            'Сумма'=>$bill['sum'].' ₽','Отправка'=>$site->outbound?'В очереди':'В кабинете'];
        foreach($bill['lines'] as $i=>$line)$fields[($i+1).'. '.$line['name'].' № '.$line['item']]=$line['qty'].' × '.$line['price'].' ₽ = '.$line['total'].' ₽';
        Audit::record('bills','Создание накладной','№ '.$bill['number'].' · '.$bill['supplier'],[],$fields);
        return ['ok'=>true];
        });
    }

    private static function native(array $bill):bool {
        foreach(['priceType','partner','storage'] as $key)if(str_starts_with($bill[$key],'@id:'))return true;
        foreach($bill['lines'] as $line)
            foreach(['unit','nds','item'] as $key)
                if($line[$key]==='@base'||str_starts_with($line[$key],'@id:'))return true;
        return false;
    }

    private static function enqueue($site,int $id,array $bill):void {
        abort_if(self::native($bill)&&$site->writer_version!=='5',409,'Для подстановки реквизитов из ТОПАЗа нужна служба «Соло · Приёмка».');
        foreach($bill['lines'] as $line){
            $product=Sites::table('intake_products')->where('ext',$line['item'])->first();
            if($product){
                $status=DB::table('station_jobs')->where(['worker'=>$site->worker,'kind'=>'product','target'=>$product->id])->value('status');
                abort_unless(in_array($status,['queued','sending','done'],true),409,'Сначала отправьте новую карточку из каталога и проверьте ошибки обмена.');
            }
        }
        StationJobs::queue($site,'bill',$id,$bill);
    }

    public function send(Request $r,int $id){
        return DB::transaction(function()use($r,$id){
            $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
            abort_unless(Access::can($r,'topaz.send'),403);
            $row=Sites::table('supplier_bills')->lockForUpdate()->find($id);
            abort_unless($row,404);
            abort_if(!$site->outbound||$row->exported||DB::table('station_jobs')->where(['kind'=>'bill','target'=>$id])->exists(),
                409,'Накладная уже выгружалась или запись приостановлена.');
            self::enqueue($site,$id,json_decode($row->payload,true,16,JSON_THROW_ON_ERROR));
            Audit::record('bills','Отправка накладной в ТОПАЗ','ID '.$id,force:true);
            return ['ok'=>true];
        });
    }

    public static function xml(array $b):string
    {
        $xml=new \DOMDocument('1.0','windows-1251');
        $xml->formatOutput=true;
        $add=static function($parent,$tag,$text=null,$attrs=[])use($xml){
            $node=$parent->appendChild($xml->createElement($tag));
            foreach($attrs as $key=>$value)$node->setAttribute($key,$value);
            if($text!==null)$node->appendChild($xml->createTextNode((string)$text));
            return $node;
        };
        $link=fn($p,$field,$value)=>$add($p,'objLink',$value,['field'=>$field]);
        $root=$add($xml,'content');
        $head=$add($add($root,'documents'),'trInBillH',null,['generatorName'=>'trGenInBillHID','keyField'=>'InBillHID']);
        $doc=$add($head,'doc');
        $add($doc,'NDoc',$b['topaz']);
        $add($doc,'DateDoc',(new \DateTimeImmutable($b['date']))->format('d.m.y'));
        $link($doc,'PriceID',$b['priceType']);
        $link($doc,'PartnerID',$b['partner']);
        $link($doc,'StorageID',$b['storage']);
        $add($doc,'IsReturn',0);
        $add($doc,'WithinNDS',(int)$b['within']);
        $add($doc,'Rem',$b['supplier'].' № '.$b['number']);
        $rows=$add($doc,'rows',null,['tableName'=>'trInBillD','relationField'=>'InBillHID']);
        foreach($b['lines'] as $l){
            $row=$add($rows,'row');
            $link($row,'ItemID',$l['item']);
            $unit=$add($row,'itemUnit');
            $link($unit,'UnitID',$l['unit']);
            $add($unit,'Factor',$l['factor']);
            $link($unit,'ItemID',$l['item']);
            $add($row,'Quantity',$l['qty']);
            $add($row,'Price',$l['price']);
            $add($row,'Amount',$l['amount']);
            $link($row,'NdsID',$l['nds']);
            $add($row,'Total',$l['total']);
        }
        $add($root,'objects');
        return $xml->saveXML();
    }

    public function download(Request $request,int $id)
    {
        return DB::transaction(function()use($id,$request){
            $row=Sites::table('supplier_bills')->lockForUpdate()->find($id);
            abort_unless($row,404);
            abort_if(DB::table('station_jobs')->where(['kind'=>'bill','target'=>$id])->exists(),409,'Накладная передана в очередь. Повторный импорт запрещён.');
            abort_if($row->exported && !$request->boolean('repeat'),409,'Файл уже выдавался. Обновите журнал и проверьте импорт.');
            $bill=json_decode($row->payload,true,16,JSON_THROW_ON_ERROR);
            abort_if(self::native($bill),
                    409,'Автоподстановка реквизитов доступна только через воркер.');
            $xml=self::xml($bill);
            Sites::table('supplier_bills')->where('id',$id)->update(['exported'=>gmdate('c')]);
            Audit::record('bills',$row->exported?'Повторная выгрузка XML':'Выгрузка XML','Накладная № '.json_decode($row->payload,true)['number']." · ID $id",force:true);
            return response($xml)->header('Content-Type','application/xml; charset=windows-1251')
                ->header('Content-Disposition',"attachment; filename=InBill-$id.xml")->header('Cache-Control','private,no-store');
        });
    }
}
