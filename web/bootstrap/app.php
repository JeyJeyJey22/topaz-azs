<?php
use Illuminate\Foundation\Application;
use Illuminate\Foundation\Configuration\Exceptions;
use Illuminate\Foundation\Configuration\Middleware;
return Application::configure(basePath:dirname(__DIR__))
    ->withRouting(web:__DIR__.'/../routes/web.php',api:__DIR__.'/../routes/worker.php',apiPrefix:'')
    ->withMiddleware(function(Middleware $m){
        $m->use([Illuminate\Http\Middleware\ValidatePostSize::class]);
    })->withExceptions(function(Exceptions $e){
        $e->shouldRenderJsonWhen(fn($r,$e)=>true);
    })->create();
