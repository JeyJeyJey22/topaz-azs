<?php
namespace App;

use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

// Prepares spreadsheet data only. TOPAZ delivery and 1C posting are independent.
final class OneC
{
    private static function catalog(): array {
        $items=[];$keys=[];$owners=[];$created=[];
        $add=function(string $key,string $id)use(&$keys){
            if($key!=='')$keys[$key][$id]=true;
        };
        $codes=function(string $id,array $codes)use(&$owners){
            foreach($codes as $code)if($code!=='')$owners[$code][$id]=true;
        };
        foreach(ShopCatalog::latest()['items']??[] as $item){
            $id='@id:'.$item['item'];
            $items[$id]=$item;
            $add($id,$id);
            $add($item['ext'],$id);
            $codes($id,$item['codes']);
        }
        // A web card can share the numeric TOPAZ ID, but its codes may still be pending.
        $extra=Sites::table('item_codes')->get()->groupBy('item');
        foreach(Sites::table('items')->get() as $row){
            $id='@id:'.$row->item;
            $list=array_values(array_filter([$row->barcode,...collect($extra[$row->item]??[])->pluck('code')],fn($v)=>$v!==null&&$v!==''));
            $codes($id,$list);
            $add($id,$id);
            if(!isset($items[$id]))$items[$id]=['name'=>$row->name,'unit'=>$row->unit,'codes'=>$list];
            elseif($list && $items[$id]['codes'] && $items[$id]['codes'][0]!==$list[0])
                $items[$id]['issue']='Основной штрихкод в кабинете и ТОПАЗе различается';
        }
        foreach(Sites::table('intake_products')->orderBy('id')->get() as $row){
            $item=json_decode($row->payload,true,16,JSON_THROW_ON_ERROR);
            $key=$row->ext;
            $created[]=$key;
            if(!isset($keys[$key])){
                $id='new:'.$key;
                $add($key,$id);
                $items[$id]=$item+['codes'=>[$row->barcode]];
            }
            foreach($keys[$key] as $id=>$_){
                $codes($id,[$row->barcode]);
                if(!in_array($row->barcode,$items[$id]['codes'],true))
                    $items[$id]['issue']='Проверьте штрихкод новой карточки в ТОПАЗе';
                else $items[$id]['preferred']=$row->barcode;
            }
        }
        return [$items,$keys,$owners,$created];
    }

    public static function prepare(?int $id,bool $exchange=false):array {
        $station=Sites::id();
        $bill=null;
        if($id!==null){
            $doc=Sites::table('supplier_bills')->find($id);
            abort_unless($doc,404);
            $bill=json_decode($doc->payload,true,16,JSON_THROW_ON_ERROR);
            $source=$bill['lines'];
            unset($bill['lines']);
            $bill['id']=$id;
            $worker=DB::table('stations')->where('id',$station)->value('worker');
            $bill['confirmed']=$worker && DB::table('station_jobs')->where([
                'worker'=>$worker,'kind'=>'bill','target'=>$id,'status'=>'done'
            ])->exists();
        }
        [$items,$keys,$owners,$created]=self::catalog();
        if(!$bill)$source=array_map(fn($key)=>['item'=>$key],$created);
        $products=[];$lines=[];$issues=[];
        foreach($source as $i=>$line){
            $key=$line['item'];
            $ids=array_keys($keys[$key]??[]);
            $item=count($ids)===1?$items[$ids[0]]:null;
            $code=$item['preferred']??$item['codes'][0]??'';
            $problem=match(true){
                !$ids=>'Товар не найден в каталоге',
                count($ids)>1=>'Код товара относится к нескольким карточкам',
                !empty($item['issue'])=>$item['issue'],
                !empty($item['service']) || !empty($item['restricted'])=>'Требуется отдельная проверка вида товара',
                !preg_match('/^[0-9A-Za-z._+-]{1,40}$/D',$code)=>'Нет подходящего штрихкода',
                count($owners[$code])!==1=>'Штрихкод относится к нескольким товарам',
                $bill && bccomp($line['factor'],'1',3)!==0=>'Проверьте коэффициент упаковки в 1С',
                default=>null,
            };
            if($problem){
                $issues[]='Строка '.($i+1).' · '.($line['name']??$key).' · '.$problem;
                continue;
            }
            $product=['barcode'=>$code,'name'=>$item['name'],'unit'=>$item['unit']??'','group'=>$item['group']??''];
            if($exchange){
                $product['taxKey']=isset($item['ndsId'])?'id:'.$item['ndsId']:'';
                if($line['nds']!=='@base')$product['taxKey']=str_starts_with($line['nds'],'@id:')?substr($line['nds'],1):'ext:'.$line['nds'];
                $product['unitKey']=$line['unit']==='@base'?'name:'.$product['unit']:'code:'.$line['unit'];
            }
            $products[$ids[0]]=$product;
            if($bill)$lines[]=$product+array_intersect_key($line,array_flip(['qty','price','total','amount','item','nds']));
        }
        $products=array_values($products);
        $name=DB::table('stations')->where('id',$station)->value('name');
        $data=compact('station','name','bill','lines','products','issues');
        $data['version']=hash('sha256',json_encode($data,JSON_THROW_ON_ERROR));
        return $data;
    }

    public function export(Request $request,?int $id=null){
        return DB::transaction(function()use($request,$id){
            $write=$request->isMethod('post');
            if($write && $id!==null)abort_unless(Sites::table('supplier_bills')->lockForUpdate()->find($id),404);
            $data=self::prepare($id);
            $subject=$id===null?'Новые карточки из приёмки':'Накладная № '.$data['bill']['number'].' · ID '.$id;
            $action='Выгрузка строк прихода для 1С';
            $last=fn()=>$id===null?null:Sites::table('audit_events')->where([
                'area'=>'bills','action'=>$action,'subject'=>$subject
            ])->max('id');
            $previous=$last();
            if(!$write)return $data+['previous'=>$previous];
            $v=$request->validate(['kind'=>'required|in:bill,products','version'=>'required|string|size:64','previous'=>'nullable|integer']);
            abort_unless(hash_equals($data['version'],$v['version']),409,'Каталог изменился. Откройте выгрузку заново.');
            $isBill=$v['kind']==='bill';
            abort_if($data['issues']||!$data['products']||($isBill&&!$id),409,'Проверьте состав выгрузки.');
            abort_if($isBill && $previous!==($v['previous']??null),409,'Файл уже выдавался. Откройте выгрузку заново и проверьте документ.');
            Audit::record('bills',$isBill?$action:'Выгрузка номенклатуры для 1С',$subject,[],
                ['Строк'=>count($data[$isBill?'lines':'products']),'Сумма документа'=>$isBill?$data['bill']['sum'].' ₽':null]);
            return $data+['previous'=>$isBill?$last():$previous];
        });
    }
}
