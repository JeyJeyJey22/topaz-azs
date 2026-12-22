<?php
namespace App;

use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Validation\Rule;

final class Access
{
    // Ordered so a missing parent also disables all descendants.
    const RIGHTS=[
        'reports.view'=>['Отчёты','Обзор и сводные итоги смен',null],
        'reports.export'=>['Отчёты','Скачивание сводок CSV','reports.view'],
        'fuel.view'=>['Отчёты','Топливо, заказы и приёмки',null],
        'shop.view'=>['Магазин','Каталог, склад и продажи магазина',null],
        'items.edit'=>['Магазин','Изменение товаров, цен и штрихкодов','shop.view'],
        'stock.edit'=>['Магазин','Остатки, приходы и списания вручную','shop.view'],
        'bills.view'=>['Поставщики','Просмотр приходных накладных','shop.view'],
        'bills.create'=>['Поставщики','Оформление накладных','bills.view'],
        'bills.xml'=>['Поставщики','Выгрузка накладных в XML','bills.view'],
        'onec.export'=>['Поставщики','Выгрузка товаров и приходов для 1С','bills.view'],
        'partners.view'=>['Контрагенты','Балансы, ведомости и оплаты',null],
        'partners.edit'=>['Контрагенты','Карточки и начальный долг','partners.view'],
        'payments.add'=>['Контрагенты','Внесение оплат','partners.view'],
        'payments.void'=>['Контрагенты','Отмена оплат','partners.view'],
        'topaz.send'=>['Обмен с ТОПАЗом','Отправка своих изменений товаров и накладных','shop.view'],
        'audit.view'=>['Журнал','Все изменения на доступных АЗС, включая суммы и цены',null],
        'topaz.manage'=>['Обмен с ТОПАЗом','Включение записи и повтор заданий',null],
    ];
    const DEFAULTS=[
        'Наблюдатель'=>['reports.view','fuel.view','shop.view'],
        'Кладовщик'=>['shop.view','stock.edit','bills.view','bills.create'],
        'Бухгалтер'=>['reports.view','reports.export','shop.view','bills.view','bills.xml','partners.view','payments.add'],
        'Управляющий'=>['reports.view','reports.export','fuel.view','shop.view','items.edit','stock.edit','bills.view','bills.create','bills.xml','partners.view','partners.edit','payments.add','payments.void'],
    ];

    static function effective(array $base,array $allow=[],array $deny=[]):array {
        $selected=array_diff(array_merge($base,$allow),$deny);
        $rights=[];
        foreach(self::RIGHTS as $key=>[,, $parent]){
            if(in_array($key,$selected,true) && (!$parent || in_array($parent,$rights,true)))$rights[]=$key;
        }
        return $rights;
    }

    static function login(Request $r,string $login,string $password):void {
        $owner=hash_equals(config('station.user'),$login);
        $row=$owner?null:DB::table('employees')->where('login',mb_strtolower(trim($login)))->first();
        $ok=password_verify($password,$row->password_hash??config('station.password'));
        abort_unless($ok && ($owner || ($row && $row->active)),401,'Проверьте логин и пароль.');
        $session=$r->session();
        $session->invalidate();
        $session->regenerateToken();
        if($owner)$session->put('admin',true);
        else $session->put(['staffId'=>(int)$row->id,'staffVersion'=>(int)$row->version]);
    }

    static function actor(Request $r):array {
        if($r->session()->get('admin')===true)
            return ['owner'=>true,'login'=>config('station.user'),'name'=>'Администратор','role'=>'Владелец','rights'=>array_keys(self::RIGHTS)];
        $id=$r->session()->get('staffId');
        abort_unless($id,401,'Нужен вход.');
        $u=DB::table('employees as e')->join('staff_roles as r','r.id','=','e.role_id')
            ->where('e.id',$id)->where('e.active',true)->where('e.version',$r->session()->get('staffVersion'))
            ->first(['e.id','e.name','e.login','e.station_ids','e.extra','e.denied','r.name as role','r.rights']);
        abort_unless($u,401,'Доступ изменился. Войдите снова.');
        return ['owner'=>false,'login'=>$u->login,'station_ids'=>json_decode($u->station_ids,true),'id'=>(int)$u->id,'name'=>$u->name,'role'=>$u->role,
            'rights'=>self::effective(json_decode($u->rights,true),json_decode($u->extra,true),json_decode($u->denied,true))];
    }

    static function can(Request $r,string $right):bool {
        return in_array($right,$r->attributes->get('actor')['rights'],true);
    }

    public function index(){
        $roles=DB::table('staff_roles')->orderBy('id')->get(['id','name','rights']);
        foreach($roles as $role)$role->rights=json_decode($role->rights,true);
        $staff=DB::table('employees')->orderBy('name')->get(['id','role_id','name','login','active','extra','denied','station_ids']);
        foreach($staff as $user){
            $user->station_ids=json_decode($user->station_ids,true);
            $user->active=(bool)$user->active;
            $user->extra=json_decode($user->extra,true);
            $user->denied=json_decode($user->denied,true);
        }
        return ['sites'=>request()->attributes->get('sites'),'current'=>Sites::id(),'roles'=>$roles,'employees'=>$staff,'rights'=>self::RIGHTS,'owner'=>config('station.user')];
    }

    private function fields(Request $r,array $more=[]):array {
        $v=$r->validate($more+['name'=>'required|string|max:80','rights'=>'required|array|list|min:1|max:32',
            'rights.*'=>['string','distinct:strict',Rule::in(array_keys(self::RIGHTS))]]);
        $v['name']=trim($v['name']);
        abort_if($v['name']==='' || count($v['rights'])!==count(self::effective($v['rights'])),422,'Проверьте имя и права на просмотр разделов.');
        return $v;
    }

    private static function rightsText(array $keys):string {
        return implode(', ',array_map(fn($key)=>self::RIGHTS[$key][1],self::effective($keys)));
    }

    private static function roleFields($role):array {
        return $role?['Название'=>$role->name,'Права'=>self::rightsText(json_decode($role->rights,true))]:[];
    }

    private static function employeeFields($user):array {
        if(!$user)return [];
        $role=DB::table('staff_roles')->find($user->role_id);
        $rights=self::effective(json_decode($role->rights,true),json_decode($user->extra,true),json_decode($user->denied,true));
        $names=DB::table('stations')->whereIn('id',json_decode($user->station_ids,true))->orderBy('id')->pluck('name');
        return ['Имя'=>$user->name,'Логин'=>$user->login,'Вход'=>$user->active?'Разрешён':'Заблокирован',
            'Роль'=>$role->name,'АЗС'=>$names->implode(', '),'Права'=>self::rightsText($rights)];
    }

    public function role(Request $r,?int $id=null){
        $v=$this->fields($r);
        $key=mb_strtolower($v['name']);
        return DB::transaction(function()use($id,$v,$key){
            $roles=DB::table('staff_roles');
            $old=$id===null?null:(clone $roles)->lockForUpdate()->find($id);
            if($id!==null)abort_unless($old,404);
            abort_if(in_array($key,['владелец','администратор'],true) ||
                (clone $roles)->where('name_key',$key)->where('id','<>',$id??0)->exists(),409,'Название роли уже занято.');
            $row=['name'=>$v['name'],'name_key'=>$key,'rights'=>json_encode(self::effective($v['rights']))];
            if($id===null)$id=$roles->insertGetId($row);
            else{
                $roles->where('id',$id)->update($row);
                DB::table('employees')->where('role_id',$id)->increment('version');
            }
            Audit::record('access',$old?'Изменение роли':'Создание роли',"Роль № $id · ".$row['name'],self::roleFields($old),self::roleFields((object)$row));
            return ['id'=>$id];
        });
    }

    public function removeRole(int $id){
        return DB::transaction(function()use($id){
            $old=DB::table('staff_roles')->lockForUpdate()->find($id);
            abort_unless($old,404);
            abort_if(DB::table('employees')->where('role_id',$id)->exists(),409,'Сначала назначьте сотрудникам другую роль.');
            DB::table('staff_roles')->where('id',$id)->delete();
            Audit::record('access','Удаление роли',"Роль № $id · $old->name",self::roleFields($old));
            return ['ok'=>true];
        });
    }

    private function password(string $password):string {
        abort_if(mb_strlen(trim($password))<12 || strlen($password)>72 || str_contains($password,"\0"),422,
            'Пароль должен содержать от 12 символов и не больше 72 байт.');
        return password_hash($password,PASSWORD_BCRYPT,['cost'=>12]);
    }

    public function employee(Request $r,?int $id=null){
        $v=$this->fields($r,['role_id'=>'required|integer|min:1','active'=>'required|boolean',
            'station_ids'=>'sometimes|array|list|min:1','station_ids.*'=>'required|integer|distinct|min:1|exists:stations,id',
            'login'=>['required','string','regex:/^[\pL\pN._@+\-]{3,64}$/uD'],
            'password'=>($id===null?'required':'nullable').'|string|max:72']);
        $login=mb_strtolower($v['login']);
        $password=($v['password']??'')!==''?$this->password($v['password']):null;
        return DB::transaction(function()use($v,$id,$login,$password){
            $role=DB::table('staff_roles')->lockForUpdate()->find($v['role_id']);
            abort_unless($role,409,'Роль больше не существует.');
            $base=json_decode($role->rights,true);
            $staff=DB::table('employees');
            $old=$id===null?null:(clone $staff)->lockForUpdate()->find($id);
            if($id!==null)abort_unless($old,404);
            abort_if($login===mb_strtolower(trim(config('station.user'))) ||
                (clone $staff)->where('login',$login)->where('id','<>',$id??0)->exists(),409,'Этот логин уже занят.');
            $stations=$v['station_ids']??($old?json_decode($old->station_ids,true):[Sites::id()]);
            $row=['station_ids'=>json_encode(array_map('intval',$stations)),'login'=>$login,'name'=>$v['name'],'active'=>(bool)$v['active'],'role_id'=>$role->id,
                'extra'=>json_encode(array_values(array_diff($v['rights'],$base))),
                'denied'=>json_encode(array_values(array_diff($base,$v['rights'])))];
            if($password!==null)$row['password_hash']=$password;
            if($id===null)$id=$staff->insertGetId($row);
            else $staff->where('id',$id)->update($row+['version'=>$old->version+1]);
            $fields=self::employeeFields((object)$row);
            if($password!==null)$fields['Пароль']=$old?'Сброшен':'Установлен';
            Audit::record('access',$old?'Изменение доступа':'Создание сотрудника',"Сотрудник № $id · ".$row['name'],self::employeeFields($old),$fields);
            return ['id'=>$id];
        });
    }

    public function changePassword(Request $r){
        $actor=$r->attributes->get('actor');
        abort_if($actor['owner'],403);
        $v=$r->validate(['current'=>'required|string|max:200','password'=>'required|string|max:72']);
        $u=DB::table('employees')->find($actor['id']);
        abort_unless($u && password_verify($v['current'],$u->password_hash),403,'Текущий пароль неверен.');
        $version=$r->session()->get('staffVersion');
        $hash=$this->password($v['password']);
        DB::transaction(function()use($u,$version,$hash){
            $count=DB::table('employees')->where('id',$u->id)->where('version',$version)->update([
                'password_hash'=>$hash,'version'=>$version+1]);
            abort_unless($count,409);
            Audit::record('access','Смена пароля',"Сотрудник № $u->id · $u->name",force:true);
        });
        $r->session()->regenerate(true);
        $r->session()->put('staffVersion',$version+1);
        return ['csrf'=>csrf_token()];
    }
}
