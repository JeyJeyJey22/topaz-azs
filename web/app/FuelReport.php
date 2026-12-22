<?php
namespace App;

use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

final class FuelReport
{
    // All quantities are hundredths of a litre and all amounts are kopecks.
    private const ZERO=['count'=>0,'volume'=>0,'amount'=>0];

    private static function add(array &$sum,array $values):void {
        foreach(self::ZERO as $key=>$_)$sum[$key]+=$values[$key];
    }

    private static function group(array &$groups,string $label,array $values):void {
        $groups[$label]??=['name'=>$label]+self::ZERO;
        self::add($groups[$label],$values);
    }

    private static function grade(string $name):string {
        $name=mb_strtoupper(trim($name));
        return $name===''?'Марка не указана':preg_replace('/^АИ[ -]?(\d+)/u','АИ-$1',$name);
    }

    private static function line(array &$site,string $grade,string $payment,array $values):void {
        $key=json_encode([$grade,$payment],JSON_THROW_ON_ERROR);
        $site['rows'][$key]??=compact('grade','payment')+self::ZERO;
        self::add($site['rows'][$key],$values);
        self::add($site['total'],$values);
    }

    // Keyset paging keeps a newly arrived shift from moving the page boundary
    // for other stations. Shift identifiers are unique only within one station.
    private static function shifts(array $ids): iterable {
        foreach($ids as $id){
            yield from DB::table('shifts')->select('station_id','sid','revision','payload')
                ->where('station_id',$id)->lazyById(40,'sid');
        }
    }

    private static function report(Request $r):array {
        $v=$r->validate([
            'from'=>'required|date_format:Y-m-d','to'=>'required|date_format:Y-m-d|after_or_equal:from',
            'sites'=>'sometimes|array|list|min:1','sites.*'=>'required|integer|distinct|min:1'
        ]);
        $from=$v['from'];$to=$v['to'];
        $allowed=$r->attributes->get('sites')->keyBy('id');
        $ids=isset($v['sites'])?array_map('intval',$v['sites']):$allowed->keys()->all();
        abort_if(array_diff($ids,$allowed->keys()->all()),403,'Нет доступа к выбранной АЗС.');
        $sites=[];$grades=[];$payments=[];$sessions=[];
        foreach($ids as $id){
            $sites[$id]=['id'=>$id,'name'=>$allowed[$id]->name,'total'=>self::ZERO,'rows'=>[],
                'summaries'=>0,'incomplete'=>0,'undated'=>0];
        }
        // Each stored row is the latest revision of one station's shift. Use the local
        // TOPAZ order timestamp, including for overnight shifts and open shifts.
        foreach(self::shifts($ids) as $shift){
            $payload=json_decode($shift->payload,true,512,JSON_THROW_ON_ERROR);
            $data=$payload['data'];$session=$data['shift'];
            if($session['deleted'])continue;
            $site=&$sites[$shift->station_id];
            $record=function($day,$grade,$payment,$values)use(&$sessions,&$site,$session,$shift){
                self::line($site,$grade,$payment,$values);
                $key=$day.'/'.$site['id'].'/'.$shift->sid;
                $sessions[$key]??=['day'=>$day,'station'=>$site['name'],'id'=>$shift->sid,'number'=>$session['number'],
                    'start'=>$session['start'],'end'=>$session['end'],'total'=>self::ZERO,'rows'=>[]];
                self::line($sessions[$key],$grade,$payment,$values);
            };
            $tanks=array_column($data['tanks'],'fuel','id');
            $grade=fn($item)=>self::grade($tanks[$item['tankId']]??'');
            if(!$shift->revision){
                // Old file summaries have separate payment and tank totals only.
                $start=substr($session['start'],0,10);
                $end=substr($session['end']??'',0,10);
                if($start>$to || ($end!=='' && $end<$from))continue;
                if($start<$from || $end==='' || $end>$to || ($payload['fuelUnknown']??false)){
                    $site['incomplete']++;
                    continue;
                }
                $byTank=self::ZERO;$byMode=self::ZERO;
                foreach($payload['byTank'] as $g)self::add($byTank,$g);
                foreach($payload['fuelGroups'] as $g)self::add($byMode,$g);
                if($byTank!==$byMode){$site['incomplete']++;continue;}
                $site['summaries']++;
                foreach($payload['byTank'] as $g)self::group($grades,$grade($g),$g);
                foreach($payload['fuelGroups'] as $g){
                    self::group($payments,$g['name'],$g);
                    $record($start===$end?$start:$start.' — '.$end,'Сводка по всем маркам',$g['name'],$g);
                }
                continue;
            }
            foreach($data['fuel'] as $order){
                if($order['status']!==0 || $order['volume']<=0)continue;
                $day=substr($order['at'],0,10);
                if(!preg_match('/^(\d{4})-(\d{2})-(\d{2})$/D',$day,$parts) || !checkdate($parts[2],$parts[3],$parts[1])){
                    $site['undated']++;
                    continue;
                }
                if($day<$from || $day>$to)continue;
                $name=$grade($order);
                $payment=trim($order['modeName']);
                if($payment==='')$payment='Код '.$order['mode'];
                $values=['count'=>1,'volume'=>Snapshot::number($order['volume']),'amount'=>Snapshot::number($order['amount'])];
                self::group($grades,$name,$values);
                self::group($payments,$payment,$values);
                $record($day,$name,$payment,$values);
            }
        }
        unset($site);
        $combined=['total'=>self::ZERO,'rows'=>[]];
        $order=fn($a,$b)=>[$a['grade'],$a['payment']]<=>[$b['grade'],$b['payment']];
        foreach($sites as &$station){
            foreach($station['rows'] as $row)self::line($combined,$row['grade'],$row['payment'],$row);
            usort($station['rows'],$order);
        }
        unset($station);
        $total=$combined['total'];
        $rows=$combined['rows'];
        usort($rows,$order);
        usort($grades,fn($a,$b)=>$b['volume']<=>$a['volume']);
        usort($payments,fn($a,$b)=>$b['amount']<=>$a['amount']);
        foreach($sessions as &$one){
            usort($one['rows'],$order);
        }
        unset($one);
        usort($sessions,fn($a,$b)=>[$b['day'],$b['start'],$b['id']]<=>[$a['day'],$a['start'],$a['id']]);
        $sites=array_values($sites);
        return compact('from','to','sites','total','grades','payments','rows','sessions');
    }

    public function index(Request $r,?string $format=null){
        if($format===null)return self::report($r);
        abort_unless(Access::can($r,'reports.export'),403,'Нет прав на выгрузку отчётов.');
        $report=self::report($r);
        $from=$report['from'];$to=$report['to'];
        $rows=[['Сводный отчет','С',$from,'По',$to],['АЗС','Марка топлива','Тип оплаты','Заправки','Литры','Сумма, ₽']];
        $stats=fn($row)=>[$row['count'],number_format($row['volume']/100,2,',',''),number_format($row['amount']/100,2,',','')];
        foreach($report['sites'] as $site){
            foreach($site['rows'] as $row)$rows[]=[$site['name'],$row['grade'],$row['payment'],...$stats($row)];
            if(!$site['rows'])$rows[]=[$site['name'],'','',...$stats($site['total'])];
        }
        $rows[]=['Итого','','',...$stats($report['total'])];
        if(count($report['sites'])>1){
            $rows[]=[];
            $rows[]=['Все выбранные АЗС','Марка топлива','Тип оплаты','Заправки','Литры','Сумма, ₽'];
            foreach($report['rows'] as $row)$rows[]=['',$row['grade'],$row['payment'],...$stats($row)];
        }
        foreach(['sites'=>'По АЗС','grades'=>'По маркам','payments'=>'По типам оплаты'] as $key=>$title){
            $rows[]=[];$rows[]=[$title,'Заправки','Литры','Сумма, ₽'];
            foreach($report[$key] as $entry)$rows[]=[$entry['name'],...$stats($entry['total']??$entry)];
        }
        foreach($report['sites'] as $site){
            foreach(['summaries'=>'Смены из сводок без пересечения марки и оплаты','incomplete'=>'Не учтены неполные сводки','undated'=>'Не учтены заправки без даты'] as $key=>$label){
                if($site[$key])$rows[]=[$site['name'],$label,$site[$key]];
            }
        }
        $rows[]=[];
        $rows[]=['Дата','АЗС','Смена','Открыта','Закрыта','Марка','Оплата','Заправки','Литры','Сумма, ₽'];
        foreach($report['sessions'] as $s){
            foreach($s['rows'] as $row)$rows[]=[$s['day'],$s['station'],$s['number'],$s['start'],$s['end']??'Открыта',
                $row['grade'],$row['payment'],...$stats($row)];
        }
        $cell=static function($v){
            if(is_string($v)&&preg_match('/^[=+@\s-]/u',$v))$v="'".$v;
            return '"'.str_replace('"','""',(string)$v).'"';
        };
        $csv="\xEF\xBB\xBF";
        foreach($rows as $row)$csv.=implode(';',array_map($cell,$row))."\r\n";
        DB::transaction(function()use($report,$from,$to){
            foreach($report['sites'] as $site){
                Audit::record('reports','Выгрузка сводного отчета CSV',$site['name']." · $from — $to",station:$site['id'],force:true);
            }
        });
        return response($csv)->header('Content-Type','text/csv; charset=utf-8')
            ->header('Content-Disposition',"attachment; filename=fuel-$from-$to.csv");
    }
}
