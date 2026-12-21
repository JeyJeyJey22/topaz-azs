<?php
if(PHP_SAPI!=='cli')exit(1);
umask(0077);
$path=__DIR__.'/.env';
if(file_exists($path))exit("Already configured\n");
$url=$argv[1]??'http://127.0.0.1:8782';
$local=str_starts_with($url,'http://127.0.0.1:');
if(!$local && !str_starts_with($url,'https://'))exit(1);
if(!is_readable(__DIR__.'/.env.example')){fwrite(STDERR,'Missing config template');exit(1);}
$cfg=file_get_contents(__DIR__.'/.env.example');
$pw=bin2hex(random_bytes(14));
$values=['APP_KEY'=>'base64:'.base64_encode(random_bytes(32)),'ADMIN_HASH'=>"'".password_hash($pw,PASSWORD_BCRYPT, ['cost'=>12])."'",'APP_URL'=>$url];
if(getenv('STATION_PG_PASS')){
 $values+=['DB_PASSWORD'=>getenv('STATION_PG_PASS'),'DB_PORT'=>getenv('STATION_PG_PORT')?:'5432','DB_DATABASE'=>getenv('STATION_PG_DB')?:'station','DB_USERNAME'=>getenv('STATION_PG_USER')?:'station'];
}else{
 $values+=['DB_CONNECTION'=>'sqlite','DB_DATABASE'=>"'".__DIR__."/database/station.sqlite'"];
 touch(__DIR__.'/database/station.sqlite');
}
if($local)$values['SESSION_SECURE_COOKIE']='false';
foreach($values as $key=>$v)$cfg=preg_replace_callback('/^'.$key.'=.*$/m',fn()=>"$key=$v",$cfg);
file_put_contents($path,$cfg);
echo "$url\nadmin\n$pw\n";
