<?php
use Illuminate\Support\Facades\Route;
Route::post('/v1/stations/{station}/jobs',[App\StationJobs::class,'poll'])->where('station','[a-f0-9]{32}');
Route::put('/v1/stations/{station}/jobs/{job}',[App\StationJobs::class,'ack'])->where('station','[a-f0-9]{32}')->whereUuid('job');
Route::put('/v1/stations/{station}/shifts/{sid}', fn(Illuminate\Http\Request $r,string $station,string $sid)=>App\Snapshot::receive($r,$station,$sid))
    ->where(['station'=>'[a-f0-9]{32}','sid'=>'[1-9][0-9]{0,9}']);
Route::put('/v1/stations/{station}/catalog',fn(Illuminate\Http\Request $r,string $station)=>App\ShopCatalog::receive($r,$station))
    ->where('station','[a-f0-9]{32}');
Route::put('/v1/catalog-trial',[App\CatalogTrial::class,'receive']);
Route::post('/v1/retail/{site}/{scope}/{op}',[App\RetailSync::class,'exchange'])
    ->where(['site'=>'[1-9][0-9]{0,12}','scope'=>'test|live','op'=>'next|preview|ack']);
