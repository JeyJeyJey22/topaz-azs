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
DB::transaction(function(){
 // Keep the original station and all business IDs. Scoped uniqueness lets two
 // independent TOPAZ databases use the same shift, item, barcode or document.
 $tables=[
  'shifts'=>['sid',null,function($t){
   $t->integer('sid');$t->bigInteger('revision');$t->string('digest');$t->text('payload');$t->string('received');
  }],
  'partners'=>['pid',null,function($t){
   $t->integer('pid');$t->string('name');$t->bigInteger('opening')->default(0);
  }],
  'payments'=>[null,'request_id',function($t){
   $t->id();$t->integer('pid');$t->bigInteger('amount');$t->string('paid');$t->string('note');$t->string('request_id');$t->string('voided')->nullable();
  }],
  'items'=>['item','barcode',function($t){
   $t->integer('item');$t->string('name');$t->string('barcode')->nullable();$t->bigInteger('price');$t->string('unit');$t->integer('price_type')->nullable();
  }],
  'item_codes'=>['code',null,function($t){
   $t->string('code',64);$t->integer('item');$t->index(['station_id','item']);
  }],
  'stock_entries'=>[null,'request_id',function($t){
   $t->id();$t->integer('item');$t->integer('warehouse');$t->bigInteger('qty');$t->string('kind');$t->string('reference');$t->string('date');$t->string('request_id');
  }],
  'shop_catalogs'=>['id',null,function($t){
   $t->integer('id');$t->bigInteger('revision');$t->string('digest');$t->text('payload');$t->integer('item_count');$t->string('received');
  }],
  'supplier_bills'=>[null,'identity',function($t){
   $t->id();$t->string('identity',64);$t->text('payload');$t->string('exported')->nullable();
  }],
 ];
 foreach($tables as $table=>[$pk,$unique,$fields]){
  $exists=Schema::hasTable($table);
  if($exists && Schema::hasColumn($table,'station_id'))continue;
  if($exists && $table==='items' && !Schema::hasColumn($table,'price_type'))
   Schema::table('items',fn($t)=>$t->integer('price_type')->nullable());
  $keys=function(Blueprint $t)use($pk,$unique){
   if($pk)$t->primary(['station_id',$pk]);
   if($unique)$t->unique(['station_id',$unique]);
  };
  if($exists && DB::getDriverName()==='pgsql'){
   Schema::table($table,function(Blueprint $t)use($pk,$unique){
    $t->foreignId('station_id')->default(1)->constrained('stations');
    if($pk)$t->dropPrimary();
    if($unique)$t->dropUnique([$unique]);
   });
   Schema::table($table,$keys);
   DB::statement("ALTER TABLE $table ALTER COLUMN station_id DROP DEFAULT");
   continue;
  }
  // SQLite needs a table rebuild to change a primary key.
  if($exists)Schema::rename($table,'legacy_'.$table);
  Schema::create($table,function(Blueprint $t)use($keys,$fields){
   $t->foreignId('station_id')->constrained('stations');
   $fields($t);
   $keys($t);
  });
  if($exists){
   $columns=Schema::getColumnListing('legacy_'.$table);
   DB::table($table)->insertUsing(['station_id',...$columns],DB::table('legacy_'.$table)->select(DB::raw('1'),...$columns));
   if(DB::table($table)->count()!==DB::table('legacy_'.$table)->count())throw new RuntimeException('Migration failed');
   Schema::drop('legacy_'.$table);
  }
 }
});
if(!Schema::hasColumn('stations','outbound'))Schema::table('stations',function(Blueprint $t){
 $t->boolean('outbound')->default(false);$t->string('writer_seen')->nullable();
});
if(!Schema::hasColumn('stations','writer_version'))Schema::table('stations',fn($t)=>$t->string('writer_version',12)->nullable());
if(!Schema::hasTable('intake_products'))Schema::create('intake_products',function(Blueprint $t){
 $t->id();$t->foreignId('station_id')->constrained('stations');
 $t->string('barcode',40);$t->string('ext',15);$t->text('payload');
 $t->unique(['station_id','barcode']);$t->unique(['station_id','ext']);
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
if(!Schema::hasColumn('employees','station_ids'))Schema::table('employees',function(Blueprint $t){
 $t->text('station_ids')->default('[1]');
});
if(!Schema::hasTable('audit_events'))Schema::create('audit_events',function(Blueprint $t){
 $t->id();$t->foreignId('station_id')->nullable()->constrained('stations');
 $t->bigInteger('created');$t->bigInteger('actor_id');$t->string('actor');$t->string('login');$t->string('role');
 $t->string('area');$t->string('action');$t->text('subject');$t->text('changes');$t->text('search');
 $t->index(['station_id','id']);$t->index(['actor_id','id']);
});
if(!Schema::hasTable('retail_links'))Schema::create('retail_links',function(Blueprint $t){
 $t->id();$t->foreignId('station_id')->constrained('stations');$t->string('scope',8);
 $t->string('token',64)->nullable();$t->bigInteger('after_id');$t->string('seen')->nullable();
 $t->unique(['station_id','scope']);
});
if(!Schema::hasTable('retail_imports'))Schema::create('retail_imports',function(Blueprint $t){
 $t->id();$t->foreignId('link_id')->constrained('retail_links');$t->foreignId('source_id')->constrained('station_jobs');
 $t->string('state',16);$t->text('packet')->nullable();$t->string('result')->nullable();$t->string('updated');
 $t->unique(['link_id','source_id']);$t->index(['link_id','state','id']);
});
if(isset($argv[1])){
 $data=json_decode(file_get_contents($argv[1]),true,512,JSON_THROW_ON_ERROR);
 foreach($data as $s){
  $payload=json_encode($s,JSON_UNESCAPED_UNICODE|JSON_THROW_ON_ERROR);
  DB::table('shifts')->insertOrIgnore(['station_id'=>1,'sid'=>$s['data']['shift']['id'],'revision'=>0,'digest'=>hash('sha256',$payload),'received'=>gmdate('c'),'payload'=>$payload]);
 }
}
echo "OK\n";
