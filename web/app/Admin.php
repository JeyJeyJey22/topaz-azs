<?php
namespace App;

class Admin {
    public function handle($request,$next){
        $actor=Access::actor($request);
        $request->attributes->set('actor',$actor);
        // Only explicitly named routes are open to employees. Unnamed routes
        // (including account and worker credential administration) are owner-only.
        if(!$actor['owner']){
            $permission=$request->route()->getName();
            $allowed=match($permission){
                'dashboard','password'=>true,
                'shift.details'=>Access::can($request,'shop.view') || Access::can($request,'fuel.view'),
                'topaz.retry'=>Access::can($request,'topaz.manage'),
                default=>$permission!==null && Access::can($request,$permission)
            };
            abort_unless($allowed,403,'У вас нет прав на это действие.');
        }
        Sites::select($request,$actor);
        return $next($request)->header('Cache-Control','private, no-store');
    }
}
