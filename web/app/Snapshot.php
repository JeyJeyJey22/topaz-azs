<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

class Snapshot
{
    static function number($n, int $scale=2): int {
        abort_unless(is_int($n)||is_float($n),422,'Ожидалось число.');
        $v=$n*10**$scale;
        abort_if(!is_finite($v)||abs($v)>1e13||abs(round($v)-$v)>.001,422,'Некорректная точность.');
        return (int)round($v);
    }
    static function check(bool $ok): void {abort_unless($ok,422,'Проверьте структуру смены.');}
    static function validate(array $body, string $station, int $sid):void {
        self::check(($body['schema']??0)===1 && ($body['stationId']??'')===$station);
        $d=$body['data']??null;
        $s=$d['shift']??[];
        self::check(($s['id']??null)===$sid && is_int($s['number']??null) && is_int($s['fault']??null) && is_int($s['deleted']??null));
        foreach(['start','end'] as $k){
            self::check(array_key_exists($k,$s));
            if($k==='end' && $s[$k]===null)continue;
            self::check(is_string($s[$k])&&preg_match('/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d/', $s[$k])&&strtotime($s[$k])!==false);
        }
        foreach(['fuel'=>'id mode tankId fuelId status','tanks'=>'id number','shop'=>'id status storageId mode returnFlag','lines'=>'id itemId headId','debtRows'=>'id orderId partnerId','cash'=>'id kind docId cashId','movements'=>'id kind docId tankId fuelId','receipts'=>'id tankId fuelId'] as $name=>$fields) {
            self::check(is_array($d[$name]??null)&&array_is_list($d[$name]));
            $ids=[];
            foreach($d[$name] as $r){
                foreach(explode(' ',$fields) as $k)self::check(is_int($r[$k]??null));
                self::check(!isset($ids[$r['id']])); $ids[$r['id']]=true;
                $numbers=match($name){'tanks'=>'start received pumped inDuct outDuct loss surplus','fuel'=>'amount volume ordered','lines'=>'total quantity','shop'=>'cashField noncashField','receipts'=>'documentVolume','movements'=>'volume',default=>'amount'};
                foreach(explode(' ',$numbers) as $k)self::number($r[$k]??null,$k==='quantity'?3:2);
                if($name==='tanks'){
                    self::check(is_string($r['fuel']??null));
                    if(isset($r['measured']))self::number($r['measured']);
                }
                if(in_array($name,['shop','fuel']))self::check(is_string($r['modeName']??null)&&is_string($r['at']??null));
                if($name==='fuel')self::check(is_int($r['number']??null));
            }
        }
        $heads=array_column($d['shop'],null,'id');
        foreach($d['lines'] as $r)self::check(isset($heads[$r['headId']]));
        $orders=array_column($d['fuel'],null,'id');
        foreach(['statementCharges','warnings','fuelGroups'] as $field)self::check(is_array($body[$field]??null)&&array_is_list($body[$field]));
        foreach($body['warnings'] as $warning)self::check(is_string($warning));
        $seen=[];
        foreach($body['statementCharges'] as $c){
            self::check(is_int($c['orderId']??null)&&is_string($c['reason']??null)&&in_array($c['state']??null,['review','matched'],true));
            $id=$c['orderId'];$o=$orders[$id]??[];
            self::check(!isset($seen[$id]) && ($o['mode']??null)===105 && self::number($c['amount']??null)===self::number($o['amount']));
            $seen[$id]=1;
            if(isset($c['partnerId']))self::check(is_int($c['partnerId'])&&$c['partnerId']>0);
            if($c['state']==='matched'){
                self::check($c['reason']==='matched' && isset($c['partnerId']) && $s['end'] && strtotime($s['end'])>strtotime($s['start']) && !$s['fault'] && !$s['deleted'] && $o['status']===0 && $o['amount']>0 && $o['volume']>0 && $o['modeName']==='Ведомость');
                $rows=array_values(array_filter($d['debtRows'],fn($v)=>$v['orderId']===$id));
                self::check(count($rows)===1 && $rows[0]['partnerId']===$c['partnerId'] && self::number($rows[0]['amount'])===self::number($c['amount']) && (($o['agentPartnerId']??0)<=0||$o['agentPartnerId']===$c['partnerId']));
                $flows=array_values(array_filter($d['movements'],fn($v)=>$v['kind']===6 && $v['docId']===$id));
                self::check(count($flows)===1 && $flows[0]['tankId']===$o['tankId'] && $flows[0]['fuelId']===$o['fuelId'] && self::number($flows[0]['volume'])===-self::number($o['volume']));
            }
        }
        foreach($orders as $o)if($o['mode']===105)self::check(isset($seen[$o['id']]));
    }
    static function receive(Request $r,string $station,string $sid) {
        $rev=$r->header('X-Shift-Revision','');
        $key="$station-$sid-$rev";
        abort_unless(preg_match('/^[1-9]\d{0,16}$/D',$rev) && $r->header('Idempotency-Key')===$key,400);
        abort_unless($r->isJson(),415);
        $raw=$r->getContent();
        abort_if(strlen($raw)>8*1024*1024,413);
        $digest=hash('sha256',$raw);
        $token=hash('sha256',$r->bearerToken()??'');
        $auth=fn($s)=>$s && $s->worker===$station && $s->token && hash_equals($s->token,$token);
        abort_unless($auth(DB::table('stations')->find(1)),401);
        $body=json_decode($raw,true);
        self::check(is_array($body));
        self::validate($body,$station,(int)$sid);
        DB::transaction(function()use($auth,$sid,$rev,$digest,$raw){
            abort_unless($auth(DB::table('stations')->lockForUpdate()->find(1)),401);
            $row=DB::table('shifts')->where('sid',$sid)->first();
            abort_if($row && $row->revision==(int)$rev && !hash_equals($row->digest,$digest),409);
            if(!$row||$row->revision<(int)$rev){
                DB::table('shifts')->updateOrInsert(['sid'=>(int)$sid],['revision'=>(int)$rev,'digest'=>$digest,'payload'=>$raw,'received'=>gmdate('c')]);
            }
            DB::table('stations')->where('id',1)->update(['seen'=>gmdate('c')]);
        },3);
        return response('',204)->header('X-Ack-Key',$key);
    }
}
