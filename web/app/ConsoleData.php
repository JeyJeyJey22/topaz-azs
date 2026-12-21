<?php
namespace App;
use Illuminate\Support\Facades\DB;

class ConsoleData {
    static function all():array {
        $site=DB::table('stations')->first(['name','worker','seen','outbound','writer_seen']);
        $site->jobs=DB::table('station_jobs')->where('worker',$site->worker)
            ->orderByRaw("case when status='done' then 1 else 0 end")->orderByDesc('id')->limit(100)
            ->get(['job','kind','target','created','status','result']);
        $balances=[];$review=[];$shifts=[];$history=[];
        foreach(DB::table('partners')->get() as $p)$balances[$p->pid]=(array)$p+['charged'=>0,'paid'=>0,'orders'=>0];
        $ensure=function($id)use(&$balances){
            $balances[$id]??=['pid'=>$id,'name'=>'Контрагент № '.$id,'charged'=>0,'paid'=>0,'opening'=>0,'orders'=>0];
        };
        $payments=DB::table('payments')->orderByDesc('paid')->orderByDesc('id')->get();
        foreach($payments as $p){
            $ensure($p->pid);
            if(!$p->voided)$balances[$p->pid]['paid']+=$p->amount;
        }
        foreach(DB::table('shifts')->orderByDesc('sid')->cursor() as $row){
            $b=json_decode($row->payload,true,512,JSON_THROW_ON_ERROR);
            $d=$b['data'];$s=$d['shift'];
            if($s['deleted'])continue;
            $byMode=[];$byTank=[];
            if(!$row->revision){
                $byMode=$b['fuelGroups'];$byTank=$b['byTank'];
                if($b['unassigned']??0)$review[]=['sid'=>$row->sid,'reason'=>'summary','amount'=>$b['unassigned'],'count'=>$b['unassignedCount']];
            }else{
                foreach($d['fuel'] as $o){
                    foreach([['mode',&$byMode],['tankId',&$byTank]] as $pair){
                        $key=$o[$pair[0]];
                        $pair[1][$key]??=['mode'=>$o['mode'],'name'=>$o['modeName'],'tankId'=>$o['tankId'],'count'=>0,'amount'=>0,'volume'=>0];
                        $pair[1][$key]['count']++;
                        $pair[1][$key]['amount']+=Snapshot::number($o['amount']);
                        $pair[1][$key]['volume']+=Snapshot::number($o['volume']);
                    }
                }
                foreach($b['statementCharges'] as $c){
                    $entry=['sid'=>$row->sid,'number'=>$s['number'],'start'=>$s['start'],'orderId'=>$c['orderId'],'partnerId'=>$c['partnerId']??null,'amount'=>Snapshot::number($c['amount']),'reason'=>$c['reason'],'count'=>1];
                    if($c['state']==='matched'){
                        $id=$c['partnerId']; $ensure($id);
                        $balances[$id]['charged']+=$entry['amount'];$balances[$id]['orders']++;
                        $history[]=$entry;
                    }else $review[]=$entry;
                }
            }
            $shop=$row->revision?['count'=>count($d['shop']),'lines'=>count($d['lines']),'total'=>array_sum(array_map(fn($l)=>Snapshot::number($l['total']),$d['lines']))]:$b['shopSummary'];
            $shifts[]=$s+['revision'=>$row->revision,'received'=>$row->received,'groups'=>array_values($byMode),'byTank'=>array_values($byTank),'tanks'=>$d['tanks'],'shop'=>$shop,'warnings'=>$b['warnings'],'receipts'=>$d['receipts']];
        }
        $extra=DB::table('item_codes')->orderBy('code')->get()->groupBy('item');
        $items=DB::table('items')->orderBy('name')->get();
        foreach($items as $item){
            $item->codes=$item->barcode===null?[]:[$item->barcode];
            foreach($extra[$item->item]??[] as $row)$item->codes[]=$row->code;
        }
        return ['site'=>$site,'shifts'=>$shifts,'partners'=>array_values($balances),'review'=>$review,'charges'=>$history,'payments'=>$payments,
        'catalog'=>ShopCatalog::latest(),'items'=>$items,'stock'=>DB::table('stock_entries')->orderByDesc('date')->orderByDesc('id')->get()];
    }
}
