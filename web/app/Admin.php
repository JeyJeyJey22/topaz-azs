<?php
namespace App;
class Admin {
    public function handle($request,$next){
        abort_unless($request->session()->get('admin')===true,401,'Нужен вход.');
        return $next($request)->header('Cache-Control','private, no-store');
    }
}
