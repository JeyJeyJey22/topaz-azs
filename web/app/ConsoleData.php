<?php
namespace App;
use Illuminate\Support\Facades\DB;

class ConsoleData {
    public static function csv(array $actor,int $sid){
        $s=self::all($actor,$sid)['shifts'][0]??null;
        abort_unless($s,404);
        $dec=fn($n)=>number_format($n/100,2,',','');
        $rows=[['Смена','Начало','Окончание','Источник'],
            [$s['number'],$s['start'],$s['end'],$s['revision']?'Воркер':'Файл'],[],
            ['Код','Оплата','Заказы','Литры','Сумма, ₽']];
        foreach($s['groups'] as $g)$rows[]=[$g['mode'],$g['name'],$g['count'],$dec($g['volume']),$dec($g['amount'])];
        $rows[]=[];
        $rows[]=['Резервуар','Марка','Начало, л','Приём, л','Отпуск, л','Замер, л'];
        foreach($s['tanks'] as $t)$rows[]=[$t['number'],$t['fuel'],$t['start'],$t['received'],$t['pumped'],$t['measured']??null];
        $rows[]=[];
        $rows[]=['Документы магазина','Строки','Сумма строк, ₽'];
        $rows[]=[$s['shop']['count'],$s['shop']['lines'],$dec($s['shop']['total'])];
        $csv="\xEF\xBB\xBF";
        $cell=static function($v){
            if(is_string($v)&&preg_match('/^[=+@\s-]/u',$v))$v="'".$v;
            return '"'.str_replace('"','""',(string)$v).'"';
        };
        foreach($rows as $line)$csv.=implode(';',array_map($cell,$line))."\r\n";
        Audit::record('reports','Выгрузка CSV','Смена № '.$s['number'],force:true);
        return response($csv)->header('Content-Type','text/csv; charset=utf-8')
            ->header('Content-Disposition',"attachment; filename=shift-$sid.csv");
    }

    static function all(array $actor,?int $sid=null):array {
        $can=fn($key)=>in_array($key,$actor['rights'],true);
        $partners=$sid===null && $can('partners.view');
        $shopAccess=$sid===null && $can('shop.view');
        $reports=$can('reports.view');
        $fuel=$can('fuel.view');
        $site=DB::table('stations')->where('id',Sites::id())->first(['id','name','worker','seen','outbound','writer_seen','writer_version']);
        if($can('topaz.manage'))$site->jobs=DB::table('station_jobs')->where('worker',$site->worker)
            ->orderByRaw("case when status='done' then 1 else 0 end")->orderByDesc('id')->limit(100)
            ->get(['job','kind','target','created','status','result']);
        $catalog=$shopAccess?ShopCatalog::latest():null;
        $pending=$shopAccess?Intake::pending($catalog,$site->worker):[];
        if(!$actor['owner'])unset($site->worker,$site->seen);
        if(!$can('topaz.manage'))unset($site->writer_seen);
        if(!$shopAccess&&!$can('topaz.manage'))unset($site->outbound);
        $balances=[];$review=[];$shifts=[];$history=[];
        if($partners)foreach(Sites::table('partners')->get() as $p)$balances[$p->pid]=(array)$p+['charged'=>0,'paid'=>0,'orders'=>0];
        $ensure=function($id)use(&$balances){
            $balances[$id]??=['pid'=>$id,'name'=>'Контрагент № '.$id,'charged'=>0,'paid'=>0,'opening'=>0,'orders'=>0];
        };
        $payments=$partners?Sites::table('payments')->orderByDesc('paid')->orderByDesc('id')->get():[];
        foreach($payments as $p){
            $ensure($p->pid);
            if(!$p->voided)$balances[$p->pid]['paid']+=$p->amount;
        }
        foreach(Sites::table('shifts')->when($sid!==null,fn($q)=>$q->where('sid',$sid))->orderByDesc('sid')->cursor() as $row){
            $b=json_decode($row->payload,true,512,JSON_THROW_ON_ERROR);
            $d=$b['data'];$s=$d['shift'];
            if($s['deleted'])continue;
            $byMode=[];$byTank=[];
            if(!$row->revision){
                $byMode=$b['fuelGroups'];$byTank=$b['byTank'];
                if($partners && ($b['unassigned']??0))$review[]=['sid'=>$row->sid,'reason'=>'summary','amount'=>$b['unassigned'],'count'=>$b['unassignedCount']];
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
                if($partners)foreach($b['statementCharges'] as $c){
                    $entry=['sid'=>$row->sid,'number'=>$s['number'],'start'=>$s['start'],'orderId'=>$c['orderId'],'partnerId'=>$c['partnerId']??null,'amount'=>Snapshot::number($c['amount']),'reason'=>$c['reason'],'count'=>1];
                    if($c['state']==='matched'){
                        $id=$c['partnerId']; $ensure($id);
                        $balances[$id]['charged']+=$entry['amount'];$balances[$id]['orders']++;
                        $history[]=$entry;
                    }else $review[]=$entry;
                }
            }
            $shop=$row->revision?['count'=>count($d['shop']),'lines'=>count($d['lines']),'total'=>array_sum(array_map(fn($l)=>Snapshot::number($l['total']),$d['lines']))]:$b['shopSummary'];
            if(!$actor['owner']){
                if(!$shopAccess && !$reports && !$fuel)continue;
                $entry=array_intersect_key($s,array_flip(['id','number','start','end','fuelUnknown']));
                $entry+=['revision'=>$row->revision,'received'=>$row->received];
                if($reports||$fuel){
                    $entry+=['groups'=>array_values($byMode),'byTank'=>array_values($byTank),'tanks'=>$d['tanks']];
                }
                if($fuel){
                    $fields=array_flip(['id','documentVolume','discrepancy','price']);
                    if($partners)$fields['partnerId']=1;
                    $entry['receipts']=array_map(fn($r)=>array_intersect_key($r,$fields),$d['receipts']);
                }
                if($shopAccess || $reports)$entry['shop']=$shopAccess?$shop:array_intersect_key($shop,array_flip(['count','lines','total']));
                $shifts[]=$entry;
                continue;
            }
            $shifts[]=$s+['revision'=>$row->revision,'received'=>$row->received,'groups'=>array_values($byMode),'byTank'=>array_values($byTank),'tanks'=>$d['tanks'],'shop'=>$shop,'warnings'=>$b['warnings'],'receipts'=>$d['receipts']];
        }
        $extra=$shopAccess?Sites::table('item_codes')->orderBy('code')->get()->groupBy('item'):[];
        $items=$shopAccess?Sites::table('items')->orderBy('name')->get():[];
        foreach($items as $item){
            $item->codes=$item->barcode===null?[]:[$item->barcode];
            foreach($extra[$item->item]??[] as $row)$item->codes[]=$row->code;
        }
        return ['sites'=>request()->attributes->get('sites'),'me'=>$actor,'site'=>$site,'shifts'=>$shifts,'partners'=>array_values($balances),'review'=>$review,'charges'=>$history,'payments'=>$payments,
        'catalog'=>$catalog,'pending'=>$pending,'items'=>$items,'stock'=>$shopAccess?Sites::table('stock_entries')->orderByDesc('date')->orderByDesc('id')->get():[]];
    }
}
