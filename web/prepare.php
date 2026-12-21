<?php
if(PHP_SAPI!=='cli')exit(1);
require __DIR__.'/vendor/autoload.php';
use Illuminate\Support\Facades\Schema;
use Illuminate\Support\Facades\DB;
use Illuminate\Database\Schema\Blueprint;
$app=require __DIR__.'/bootstrap/app.php';
$app->make(Illuminate\Contracts\Console\Kernel::class)->bootstrap();
if(!Schema::hasTable('stations')){
 Schema::create('stations',function(Blueprint $t){
  $t->id();$t->string('name');$t->string('worker')->nullable()->unique();$t->string('token')->nullable();$t->string('seen')->nullable();
 });
}
DB::table('stations')->insertOrIgnore(['id'=>1,'name'=>'АЗС № 1']);
if(!Schema::hasTable('shifts'))Schema::create('shifts',function(Blueprint $t){
 $t->integer('sid')->primary();$t->bigInteger('revision');$t->string('digest');$t->text('payload');$t->string('received');
});
if(!Schema::hasTable('partners'))Schema::create('partners',function(Blueprint $t){
 $t->integer('pid')->primary();$t->string('name');$t->bigInteger('opening')->default(0);
});
if(!Schema::hasTable('payments'))Schema::create('payments',function(Blueprint $t){
 $t->id();$t->integer('pid');$t->bigInteger('amount');$t->string('paid');$t->string('note');$t->string('request_id')->unique();$t->string('voided')->nullable();
});
if(!Schema::hasTable('items'))Schema::create('items',function(Blueprint $t){
 $t->integer('item')->primary();$t->string('name');$t->string('barcode')->nullable()->unique();$t->bigInteger('price');$t->string('unit');
});
if(!Schema::hasColumn('items','price_type'))Schema::table('items',function(Blueprint $t){
 $t->integer('price_type')->nullable();
});
if(!Schema::hasTable('item_codes'))Schema::create('item_codes',function(Blueprint $t){
 $t->string('code',64)->primary();$t->integer('item')->index();
});
if(!Schema::hasTable('stock_entries'))Schema::create('stock_entries',function(Blueprint $t){
 $t->id();$t->integer('item');$t->integer('warehouse');$t->bigInteger('qty');$t->string('kind');$t->string('reference');$t->string('date');$t->string('request_id')->unique();
});
if(!Schema::hasTable('shop_catalogs'))Schema::create('shop_catalogs',function(Blueprint $t){
 $t->integer('id')->primary();$t->bigInteger('revision');$t->string('digest');$t->text('payload');$t->integer('item_count');$t->string('received');
});
if(!Schema::hasTable('supplier_bills'))Schema::create('supplier_bills',function(Blueprint $t){
 $t->id();$t->string('identity',64)->unique();$t->text('payload');$t->string('exported')->nullable();
});
if(!Schema::hasColumn('stations','outbound'))Schema::table('stations',function(Blueprint $t){
 $t->boolean('outbound')->default(false);$t->string('writer_seen')->nullable();
});
if(!Schema::hasTable('station_jobs'))Schema::create('station_jobs',function(Blueprint $t){
 $t->id();$t->uuid('job')->unique();$t->string('worker',32);$t->string('kind',16);
 $t->bigInteger('target');$t->text('payload');$t->string('status',20);
 $t->string('created');$t->string('result')->nullable();
 $t->index(['worker','status','id']);$t->index(['kind','target']);
});
if(!Schema::hasTable('staff_roles')){
 Schema::create('staff_roles',function(Blueprint $t){
  $t->id();$t->string('name',80);$t->string('name_key')->unique();$t->text('rights');
 });
 foreach(App\Access::DEFAULTS as $name=>$rights){
  DB::table('staff_roles')->insert(['name'=>$name,'name_key'=>mb_strtolower($name),'rights'=>json_encode($rights)]);
 }
}
if(!Schema::hasTable('employees'))Schema::create('employees',function(Blueprint $t){
 $t->id();$t->string('name',80);$t->string('login',128)->unique();$t->string('password_hash');
 $t->foreignId('role_id')->constrained('staff_roles')->restrictOnDelete();
 $t->boolean('active');$t->integer('version')->default(1);$t->text('extra');$t->text('denied');
});
if(isset($argv[1])){
 $data=json_decode(file_get_contents($argv[1]),true,512,JSON_THROW_ON_ERROR);
 foreach($data as $s){
  $payload=json_encode($s,JSON_UNESCAPED_UNICODE|JSON_THROW_ON_ERROR);
  DB::table('shifts')->insertOrIgnore(['sid'=>$s['data']['shift']['id'],'revision'=>0,'digest'=>hash('sha256',$payload),'received'=>gmdate('c'),'payload'=>$payload]);
 }
}
echo "OK\n";
