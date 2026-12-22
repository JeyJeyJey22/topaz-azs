<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

final class RetailSync
{
    private static function sources($site){
        return DB::table('station_jobs')->where('worker',$site->worker)
            ->whereIn('kind',['product','bill'])->where('status','done');
    }

    public function index(){
        $site=DB::table('stations')->find(Sites::id());
        $links=Sites::table('retail_links')->get(['id','scope','token','seen','after_id']);
        foreach($links as $link){
            $link->active=(bool)$link->token;
            unset($link->token);
            $link->rows=DB::table('retail_imports as i')->join('station_jobs as s','s.id','=','i.source_id')
                ->where('i.link_id',$link->id)->orderByRaw("case when i.state='failed' then 0 else 1 end")
                ->orderByDesc('i.id')->limit(50)->get(['i.id','s.kind','s.target','i.state','i.result','i.updated']);
        }
        $examples=self::sources($site)->orderByDesc('id')->limit(30)->get(['id','kind','target','payload']);
        foreach($examples as $e){
            $data=json_decode($e->payload,true,16,JSON_THROW_ON_ERROR);
            $e->label=$e->kind==='bill'?'№ '.$data['number'].' · '.$data['supplier'].' · '.$data['date']:$data['name'];
            unset($e->payload);
        }
        return compact('links','examples');
    }

    private static function add($link,int $source):void {
        DB::table('retail_imports')->insertOrIgnore(['link_id'=>$link->id,'source_id'=>$source,
            'state'=>'queued','updated'=>gmdate('c')]);
    }

    public function manage(Request $r){
        $v=$r->validate(['scope'=>'required|in:test,live','op'=>'required|in:issue,disable,retry,sample',
            'id'=>'required_if:op,retry,sample|integer|min:1']);
        return DB::transaction(function()use($v){
            $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
            $key=Sites::key()+['scope'=>$v['scope']];
            $link=DB::table('retail_links')->where($key)->lockForUpdate()->first();
            $reply=['ok'=>true];
            $subject=$site->name.($v['scope']==='test'?' · копия':' · рабочая база');
            if($v['op']==='issue'){
                $reply['token']=bin2hex(random_bytes(32));
                $update=['token'=>hash('sha256',$reply['token']),'seen'=>null];
                if(!$link) $update['after_id']=DB::table('station_jobs')->max('id')??0;
                DB::table('retail_links')->updateOrInsert($key,$update);
                $action='Выпуск ключа 1С';
            }else{
                abort_unless($link&&$link->token,409,'Обмен выключен.');
                if($v['op']==='disable'){
                    DB::table('retail_links')->where($key)->update(['token'=>null]);
                    $action='Отключение 1С';
                }elseif($v['op']==='sample'){
                    abort_unless($link->scope==='test',403);
                    $source=self::sources($site)->find($v['id']);
                    abort_unless($source,404);
                    self::add($link,$source->id);
                    $action='Выбор примера для копии 1С';
                    $subject.=' · № '.$source->id;
                }else{
                    $changed=DB::table('retail_imports')->where(['link_id'=>$link->id,'id'=>$v['id'],'state'=>'failed'])
                        ->update(['state'=>'queued','result'=>null,'updated'=>gmdate('c')]);
                    abort_unless($changed,409,'Повтор недоступен.');
                    $action='Повтор загрузки в 1С';
                    $subject.=' · № '.$v['id'];
                }
            }
            Audit::record('station',$action,$subject,force:true);
            return $reply;
        });
    }

    private static function packet($site,$link,$source):array {
        $body=json_decode($source->payload,true,16,JSON_THROW_ON_ERROR);
        $data=['schema'=>1,'station'=>(string)$site->id,'scope'=>$link->scope,'key'=>$source->job,
            'kind'=>$source->kind,'source'=>(string)$source->target];
        if($source->kind==='product'){
            $row=Sites::table('intake_products')->find($source->target);
            if(!$row || $row->barcode!==$body['barcode'] || $row->ext!==$body['ext'])return ['error'=>'Проверьте карточку товара.'];
            $item=array_intersect_key($body,array_flip(['name','barcode','group','unit','ext']));
            $item['unitKey']='name:'.$item['unit'];
            $item['taxKey']=isset($body['ndsId'])?'id:'.$body['ndsId']:'';
            return $data+['lines'=>[$item]];
        }
        $packet=OneC::prepare($source->target,true);
        if(!$packet['bill']['confirmed'] || !$packet['lines'] || $packet['issues'])
            return ['error'=>$packet['issues'][0]??'Проверьте подтверждение накладной.'];
        $bill=$packet['bill'];
        $bill['sum']=(float)$bill['sum'];
        $lines=$packet['lines'];
        foreach($lines as &$line)foreach(['qty','price','amount','total'] as $k)$line[$k]=(float)$line[$k];
        return $data+compact('bill','lines');
    }

    public function exchange(Request $r,string $site,string $scope,string $op){
        $token=$r->bearerToken()??'';
        abort_unless(preg_match('/^[a-f0-9]{64}$/D',$token),401);
        return DB::transaction(function()use($r,$site,$scope,$op,$token){
            $link=DB::table('retail_links')->where(['station_id'=>$site,'scope'=>$scope])
                ->where('token',hash('sha256',$token))->lockForUpdate()->first();
            abort_unless($link,401);
            $r->attributes->set('station_id',(int)$site);
            $station=DB::table('stations')->find($site);
            DB::table('retail_links')->where('id',$link->id)->update(['seen'=>gmdate('c')]);
            $imports=DB::table('retail_imports')->where('link_id',$link->id);
            if($op==='ack'){
                $v=$r->validate(['key'=>'required|uuid','state'=>'required|in:done,failed','result'=>'required|string|max:200']);
                $source=self::sources($station)->where('job',$v['key'])->first();
                abort_unless($source,404);
                $row=$imports->where('source_id',$source->id)->first();
                abort_unless($row,404);
                if($row->state==='sent')$imports->update(['state'=>$v['state'],'result'=>$v['result'],'updated'=>gmdate('c')]);
                else abort_unless($row->state===$v['state'] && $row->result===$v['result'],409);
                return response('',204);
            }
            // TOPAZ acknowledgements can arrive out of order. Never move a cursor past a pending job.
            $next=self::sources($station)->where('id','>',$link->after_id)
                ->whereNotIn('id',(clone $imports)->select('source_id'))->orderBy('id')->limit(20)->pluck('id');
            foreach($next as $sourceId)self::add($link,$sourceId);
            $row=$imports->whereIn('state',['sent','queued'])->orderByRaw("case when state='sent' then 0 else 1 end")->orderBy('id')->first();
            if(!$row)return response('',204);
            $source=self::sources($station)->find($row->source_id);
            abort_unless($source,409);
            $packet=$row->packet;
            if(!$packet){
                $data=self::packet($station,$link,$source);
                if(isset($data['error'])){
                    DB::table('retail_imports')->where('id',$row->id)->update(['state'=>'failed',
                        'updated'=>gmdate('c'),'result'=>mb_substr($data['error'],0,200)]);
                    return response()->json(['error'=>'check_source'],409);
                }
                $packet=json_encode($data,JSON_THROW_ON_ERROR|JSON_UNESCAPED_UNICODE);
            }
            if($op==='next' && $row->state==='queued')DB::table('retail_imports')->where('id',$row->id)
                ->update(['state'=>'sent','packet'=>$packet,'updated'=>gmdate('c')]);
            return response($packet)->header('Content-Type','application/json')->header('Cache-Control','no-store');
        },3);
    }
}
