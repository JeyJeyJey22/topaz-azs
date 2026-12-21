<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;

final class Audit
{
    const AREAS=['station'=>'АЗС и обмен','items'=>'Товары','stock'=>'Склад','bills'=>'Накладные',
        'partners'=>'Контрагенты','payments'=>'Оплаты','reports'=>'Отчёты','access'=>'Сотрудники и роли'];

    public static function money(int $value):string {
        return number_format($value/100,2,',',' ').' ₽';
    }

    // Only explicit, display-ready fields enter the journal. Never serialize a request or user row.
    public static function record(string $area,string $action,string $subject,array $before=[],array $after=[],?int $station=null,bool $force=false):void {
        $actor=request()->attributes->get('actor');
        $diff=[];
        foreach(array_keys($before+$after) as $field){
            $old=$before[$field]??null;
            $new=$after[$field]??null;
            if($old!==$new)$diff[]=compact('field','old','new');
        }
        if(!$diff && !$force)return;
        $changes=json_encode($diff,JSON_UNESCAPED_UNICODE|JSON_THROW_ON_ERROR);
        DB::table('audit_events')->insert([
            'station_id'=>$area==='access'?null:($station??Sites::id()),'created'=>time(),
            'actor_id'=>$actor['id']??0,'actor'=>$actor['name'],'login'=>$actor['login'],'role'=>$actor['role'],
            'area'=>$area,'action'=>$action,'subject'=>$subject,'changes'=>$changes,
            'search'=>mb_strtolower(implode(' ',[$actor['name'],$actor['login'],$actor['role'],$action,$subject,$changes]))
        ]);
    }

    public static function product($row,array $codes,array $prices):array {
        if(!$row)return [];
        $type=$row->price_type??null;
        $extra=array_slice($codes,1);
        sort($extra,SORT_STRING);
        return ['Название'=>$row->name,'Единица'=>$row->unit,'Цена'=>isset($row->price)?self::money($row->price):null,
            'Вид цены'=>$type===null?null:($prices[$type]??"№ $type"),'Основной штрихкод'=>$codes[0]??null,
            'Другие штрихкоды'=>implode(', ',$extra)?:null];
    }

    public function index(Request $r){
        $filter=$r->validate(['station'=>'sometimes|integer|min:1','page'=>'sometimes|integer|between:1,10000000','actor'=>'sometimes|integer|min:0',
            'area'=>'sometimes|string|in:'.implode(',',array_keys(self::AREAS)),'q'=>'sometimes|string|max:100',
            'from'=>'sometimes|integer','until'=>'sometimes|integer','scope'=>'sometimes|in:all,site,access']);
        $owner=$r->attributes->get('actor')['owner'];
        $scope=$filter['scope']??'site';
        abort_if(!$owner && $scope!=='site',403);
        $q=DB::table('audit_events');
        if($scope==='site'){
            $id=(int)($filter['station']??Sites::id());
            abort_unless($r->attributes->get('sites')->contains('id',$id),403);
            $q->where('station_id',$id);
        }
        if($scope==='access')$q->whereNull('station_id');
        $latest=(clone $q)->selectRaw('MAX(id)')->groupBy('actor_id');
        $actors=DB::table('audit_events')->whereIn('id',$latest)->orderBy('actor')->get(['actor_id','actor','login']);
        if(isset($filter['actor']))$q->where('actor_id',$filter['actor']);
        if(isset($filter['area']))$q->where('area',$filter['area']);
        if(isset($filter['from']))$q->where('created','>=',$filter['from']);
        if(isset($filter['until']))$q->where('created','<',$filter['until']);
        if(isset($filter['q'])){
            $term=strtr(mb_strtolower(trim($filter['q'])),['!'=>'!!','%'=>'!%','_'=>'!_']);
            $q->whereRaw("search LIKE ? ESCAPE '!'",["%$term%"]);
        }
        $total=$q->count();
        $rows=$q->orderByDesc('id')->forPage($filter['page']??1,25)
            ->get(['id','station_id','created','actor','actor_id','login','role','area','action','subject','changes']);
        foreach($rows as $row)$row->changes=json_decode($row->changes,true,512,JSON_THROW_ON_ERROR);
        $areas=self::AREAS;
        if(!$owner)unset($areas['access']);
        return compact('actors','areas','rows','total');
    }
}
