<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Str;

final class StationJobs
{
    public function toggle(Request $r)
    {
        $r->validate(['enabled'=>'required|boolean']);
        return DB::transaction(function()use($r){
            $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
            $enabled=$r->boolean('enabled');
            abort_if($enabled && (!$site->worker || !$site->seen || !$site->writer_seen ||
                strtotime($site->writer_seen)<time()-180),409,'Нет свежего сигнала от модуля записи. Проверьте настройку на станции.');
            DB::table('stations')->where('id',Sites::id())->update(['outbound'=>$enabled]);
            Audit::record('station','Запись в ТОПАЗ',$site->name,['Режим'=>$site->outbound?'Включена':'Выключена'],['Режим'=>$enabled?'Включена':'Выключена']);
            return ['ok'=>true];
        });
    }

    // Called while the station row and the business edit share one transaction.
    public static function queue($site,string $kind,int $target,array $body):void
    {
        $json=json_encode($body,JSON_UNESCAPED_UNICODE|JSON_THROW_ON_ERROR);
        abort_if(strlen($json)>400000,409,'Разделите накладную на меньшие документы.');
        DB::table('station_jobs')->insert(['job'=>(string)Str::uuid(),'worker'=>$site->worker,
            'kind'=>$kind,'target'=>$target,'payload'=>$json,'status'=>'queued','created'=>gmdate('c')]);
    }

    public static function item($site,?array $catalog,array $v,array $codes):void
    {
        $id=(int)$v['item'];
        $product=collect($catalog['items']??[])->firstWhere('item',$id);
        abort_unless($product && !$product['service'] && isset($v['price_type']) && $v['price']>0,409,
            'Для отправки выберите товар из ТОПАЗа, вид цены и положительную цену.');
        $prices=collect($product['prices'])->where('type',$v['price_type']);
        abort_if($prices->count()>1,409,'В ТОПАЗе несколько цен одного вида.');
        $prior=DB::table('station_jobs')->where(['worker'=>$site->worker,'kind'=>'item','target'=>$id])->orderByDesc('id')->first();
        abort_if($prior && in_array($prior->status,['queued','sending']),409,'Дождитесь обработки предыдущего изменения товара.');
        $expected=$prices->first()['price']??null;
        if($prior && $prior->status==='done' && strtotime($catalog['received'])<=strtotime($prior->created)){
            abort(409,'Дождитесь нового снимка каталога.');
        }
        self::queue($site,'item',$id,['item'=>$id,'type'=>(int)$v['price_type'],'cents'=>(int)$v['price'],
            'expected'=>$expected,'codes'=>$codes,'name'=>$product['name']]);
    }

    public function poll(Request $r,string $station)
    {
        return DB::transaction(function()use($r,$station){
            $site=Sites::authenticate($r,$station,true);
            DB::table('stations')->where('id',Sites::id())->update(['writer_seen'=>gmdate('c'),
                'writer_version'=>$r->header('X-Writer-Protocol')==='5'?'5':'legacy']);
            if(!$site->outbound)return response('',204);
            $row=DB::table('station_jobs')->where('worker',$station)->whereIn('status',['queued','sending'])->orderBy('id')->first();
            if(!$row)return response('',204);
            if($r->header('X-Writer-Protocol')!=='5' && ($row->kind==='product' || str_contains($row->payload,'"@base"')||str_contains($row->payload,'"@id:')))
                return response('',204);
            $payload=json_decode($row->payload,true,16,JSON_THROW_ON_ERROR);
            if($row->kind==='bill'){
                $ids=Sites::table('intake_products')->whereIn('ext',array_column($payload['lines'],'item'))->pluck('id');
                if($ids->count()!==DB::table('station_jobs')->where(['worker'=>$station,'kind'=>'product','status'=>'done'])->whereIn('target',$ids)->count()){
                    DB::table('station_jobs')->where('id',$row->id)->update(['status'=>'failed','result'=>'Карточка не подтверждена. Сначала повторите создание товара, затем приход.']);
                    return response('',204);
                }
            }
            DB::table('station_jobs')->where('id',$row->id)->update(['status'=>'sending']);
            return response()->json(['station'=>$station,'job'=>$row->job,'kind'=>$row->kind,
                'body'=>$payload],200,[],JSON_UNESCAPED_UNICODE)
                ->header('Cache-Control','no-store');
        });
    }

    public function ack(Request $r,string $station,string $job)
    {
        return DB::transaction(function()use($r,$station,$job){
            Sites::authenticate($r,$station,true);
            $v=$r->validate(['status'=>'required|in:done,failed','result'=>'required|string|max:230']);
            $row=DB::table('station_jobs')->where(['worker'=>$station,'job'=>$job])->first();
            abort_unless($row,404);
            if($row->status==='sending')DB::table('station_jobs')->where('id',$row->id)->update($v);
            else abort_unless($row->status===$v['status'] && $row->result===$v['result'],409);
            return response('',204)->header('X-Ack-Key',$job);
        });
    }

    public function retry(string $job)
    {
        return DB::transaction(function()use($job){
            $site=DB::table('stations')->lockForUpdate()->find(Sites::id());
            $row=DB::table('station_jobs')->where(['worker'=>$site->worker,'job'=>$job])->first();
            abort_unless($site->outbound && $row && $row->status==='failed',409,'Повтор недоступен.');
            abort_if(DB::table('station_jobs')->where(['worker'=>$site->worker,'kind'=>$row->kind,'target'=>$row->target])->where('id','>',$row->id)->exists(),
                409,'Уже есть более новое изменение.');
            DB::table('station_jobs')->where('job',$job)->update(['status'=>'queued','result'=>null]);
            Audit::record('station','Повтор задания',($row->kind==='bill'?'Накладная':'Товар')." № $row->target · $job",['Статус'=>'Ошибка'],['Статус'=>'В очереди']);
            return ['ok'=>true];
        });
    }
}
