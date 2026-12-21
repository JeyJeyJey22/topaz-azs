<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Database\Query\Builder;

final class Sites
{
    // The browser specifies its station per request. Tabs never share mutable session state.
    public static function select(Request $r,array $actor):void {
        $sites=DB::table('stations')->when(!$actor['owner'],fn($q)=>$q->whereIn('id',$actor['station_ids']))
            ->orderBy('id')->get(['id','name']);
        $id=$r->header('X-Station-Id',(string)($sites->first()->id??0));
        abort_unless(is_string($id) && preg_match('/^[1-9]\d{0,14}$/D',$id) && $sites->contains('id',(int)$id),
            403,'Нет доступа к этой АЗС.');
        $r->attributes->set('station_id',(int)$id);
        $r->attributes->set('sites',$sites);
    }

    public static function authenticate(Request $r,string $worker,bool $lock=false):object {
        $site=DB::table('stations')->where('worker',$worker)->when($lock,fn($q)=>$q->lockForUpdate())->first();
        abort_unless($site && $site->token && hash_equals($site->token,hash('sha256',$r->bearerToken()??'')),401);
        $r->attributes->set('station_id',(int)$site->id);
        return $site;
    }

    public static function id():int {
        return request()->attributes->get('station_id');
    }

    public static function key():array {
        return ['station_id'=>self::id()];
    }

    public static function table(string $name):Builder {
        return DB::table($name)->where(self::key());
    }

    public function create(Request $r){return $this->save($r,null);}
    public function rename(Request $r){return $this->save($r,self::id());}

    private function save(Request $r,?int $id){
        $name=trim($r->validate(['name'=>'required|string|max:70'])['name']);
        abort_if($name==='',422);
        return DB::transaction(function()use($id,$name){
            // Serialize naming and ID assignment, including installations seeded with explicit ID 1.
            DB::table('stations')->where('id',1)->lockForUpdate()->first();
            $sites=DB::table('stations')->orderBy('id')->get(['id','name']);
            foreach($sites as $s)abort_if($s->id!=$id && mb_strtolower($s->name)===mb_strtolower($name),409,'Такая АЗС уже есть.');
            $old=$id?$sites->firstWhere('id',$id):null;
            if($old)DB::table('stations')->where('id',$id)->update(['name'=>$name]);
            else{
                $id=DB::table('stations')->max('id')+1;
                DB::table('stations')->insert(['id'=>$id,'name'=>$name]);
            }
            Audit::record('station',$old?'Переименование АЗС':'Создание АЗС',"АЗС № $id · $name",
                $old?['Название'=>$old->name]:[],['Название'=>$name],$id);
            return ['id'=>$id,'ok'=>true];
        },3);
    }
}
