<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

final class ShopCatalog
{
    private static function check(bool $ok):void {
        abort_unless($ok,422,'Проверьте структуру каталога.');
    }

    private static function id($v):int {
        self::check(is_int($v) && $v>=-2147483648 && $v<=2147483647);
        return $v;
    }

    private static function text($v):string {
        self::check($v===null || (is_string($v) && strlen($v)<=4096 && !str_contains($v,"\0")));
        return trim($v??'');
    }

    public static function normalize($body,string $station):array {
        self::check(is_array($body) && ($body['schema']??null)===1 && ($body['stationId']??null)===$station);
        $at=$body['captured']??null;
        self::check(is_string($at) && preg_match('/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d{1,7})?(?:Z|[+-]\d\d:\d\d)$/D',$at) && strtotime($at)!==false);
        $t=$body['tables']??null;
        self::check(is_array($t));
        $keys=['dcItems'=>'ItemID','dcItemsGrps'=>'ItemsGrpID','dcUnits'=>'UnitID','dcItemCodes'=>'ItemCodeID',
            'dcPrices'=>'PriceID','dcItemPrices'=>'ItemPriceID','dcStorages'=>'StorageID',
            'rgItemRests'=>null,'rgItemRestsChange'=>null];
        foreach($keys as $table=>$key){
            self::check(is_array($t[$table]??null) && array_is_list($t[$table]));
            $seen=[];
            foreach($t[$table] as $r){
                self::check(is_array($r));
                $id=$key ? self::id($r[$key]??null) : self::id($r['StorageID']??null).'/'.self::id($r['ItemID']??null);
                self::check(!isset($seen[$id]));
                $seen[$id]=true;
            }
        }
        $labels=function($table)use($keys,$t){
            $out=[];
            foreach($t[$table] as $r){
                $id=$r[$keys[$table]];
                $out[$id]=self::text($r['Name']??null) ?: "№ $id";
            }
            return $out;
        };
        $units=$labels('dcUnits');
        $groups=$labels('dcItemsGrps');
        $priceTypes=$labels('dcPrices');
        $stores=$labels('dcStorages');
        $items=[];$counts=['codes'=>0,'prices'=>0];
        foreach($t['dcItems'] as $r){
            $id=$r['ItemID'];
            $name=self::text($r['Name']??null);
            $full=self::text($r['FullName']??null);
            self::check($name!=='' || $full!=='');
            $code=self::text($r['ItemCode']??null);
            $items[$id]=['item'=>$id,'name'=>$name!==''?$name:$full,'fullName'=>$full,
                'group'=>isset($r['ItemsGrpID'])?($groups[self::id($r['ItemsGrpID'])]??''):'',
                'unit'=>isset($r['UnitID'])?($units[self::id($r['UnitID'])]??''):'',
                'ext'=>self::text($r['ExtCode']??null),'service'=>self::id($r['IsService']??0)!==0,
                'ndsId'=>isset($r['NdsID'])?self::id($r['NdsID']):null,
                'codes'=>$code!==''?[$code]:[], 'prices'=>[]];
        }
        foreach($t['dcItemCodes'] as $r){
            $id=self::id($r['ItemID']??null);
            $code=self::text($r['ItemCode']??null);
            if(!isset($items[$id])){$counts['codes']++;continue;}
            if($code!=='' && !in_array($code,$items[$id]['codes'],true))$items[$id]['codes'][]=$code;
        }
        foreach($t['dcItemPrices'] as $r){
            $id=self::id($r['ItemID']??null);
            $type=self::id($r['PriceID']??null);
            self::check(array_key_exists('Value',$r));
            $price=$r['Value']===null?null:Snapshot::number($r['Value']);
            if(!isset($items[$id])){$counts['prices']++;continue;}
            $priceTypes[$type]??="№ $type";
            $items[$id]['prices'][]=['type'=>$type,'price'=>$price];
        }
        $stock=[];
        foreach(['rgItemRests'=>'rests','rgItemRestsChange'=>'changes'] as $table=>$field){
            foreach($t[$table] as $r){
                $id=$r['ItemID'];$store=$r['StorageID'];
                $stores[$store]??="№ $store";
                $key="$store/$id";
                $stock[$key]??=['warehouse'=>$store,'item'=>$id,'rests'=>null,'changes'=>null];
                $stock[$key][$field]=Snapshot::number($r['QuantitySum']??null,3);
            }
        }
        return ['captured'=>$at,'items'=>array_values($items),'prices'=>(object)$priceTypes,
            'warehouses'=>(object)$stores,'stock'=>array_values($stock),'unmatched'=>$counts];
    }

    public static function receive(Request $r,string $station) {
        $rev=$r->header('X-Catalog-Revision','');
        $key="$station-catalog-$rev";
        abort_unless(preg_match('/^[1-9]\d{0,16}$/D',$rev) && $r->header('Idempotency-Key')===$key,400);
        abort_unless($r->isJson(),415);
        $token=hash('sha256',$r->bearerToken()??'');
        $auth=fn($s)=>$s && $s->worker===$station && $s->token && hash_equals($s->token,$token);
        abort_unless($auth(DB::table('stations')->find(1)),401);
        $raw=$r->getContent();
        abort_if(strlen($raw)>8*1024*1024,413);
        $digest=hash('sha256',$raw);
        $catalog=self::normalize(json_decode($raw,true,16),$station);
        $payload=json_encode($catalog,JSON_UNESCAPED_UNICODE|JSON_THROW_ON_ERROR);
        DB::transaction(function()use($auth,$rev,$digest,$payload,$catalog){
            abort_unless($auth(DB::table('stations')->lockForUpdate()->find(1)),401);
            $row=DB::table('shop_catalogs')->find(1);
            abort_if($row && ($row->revision>(int)$rev || ($row->revision==(int)$rev && !hash_equals($row->digest,$digest))),409);
            if($row && $row->revision==(int)$rev)return;
            abort_if($row && $row->item_count>0 && !$catalog['items'],422,'Пустой каталог требует проверки.');
            $now=gmdate('c');
            DB::table('shop_catalogs')->updateOrInsert(['id'=>1],['revision'=>(int)$rev,'digest'=>$digest,
                'payload'=>$payload,'item_count'=>count($catalog['items']),'received'=>$now]);
            DB::table('stations')->where('id',1)->update(['seen'=>$now]);
        },3);
        return response('',204)->header('X-Ack-Key',$key);
    }

    public static function latest():?array {
        $row=DB::table('shop_catalogs')->find(1);
        if(!$row)return null;
        return json_decode($row->payload,true,16,JSON_THROW_ON_ERROR)+['received'=>$row->received];
    }
}
