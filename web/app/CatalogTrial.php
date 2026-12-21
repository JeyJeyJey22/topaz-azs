<?php
namespace App;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\{Cache,RateLimiter};

final class CatalogTrial
{
    // One short-lived capability per signed-in browser. No worker credentials or DB writes.
    public static function issue(Request $r) {
        $limit='trial-create:'.$r->ip();
        abort_if(RateLimiter::tooManyAttempts($limit,12),429,'Повторите через минуту.');
        RateLimiter::hit($limit,60);
        $cache=Cache::store('file');
        $old=$r->session()->get('catalog_trial.'.Sites::id());
        if($old)$cache->forget($old);
        $code=bin2hex(random_bytes(10));
        $key='catalog-trial:'.hash('sha256',$code);
        $expires=time()+600;
        abort_unless($cache->put($key,['expires'=>$expires],600),503);
        $r->session()->put('catalog_trial.'.Sites::id(),$key);
        Audit::record('station','Выпуск кода для тестовой отправки','Каталог ТОПАЗа',force:true);
        return ['code'=>$code,'expires'=>$expires];
    }

    public static function status(Request $r) {
        $key=$r->session()->get('catalog_trial.'.Sites::id());
        $entry=$key?Cache::store('file')->get($key):null;
        return ['result'=>$entry['result']??null,'waiting'=>isset($entry['expires']) && $entry['expires']>time()];
    }

    public static function receive(Request $r) {
        $limit='trial-send:'.$r->ip();
        abort_if(RateLimiter::tooManyAttempts($limit,20),429);
        RateLimiter::hit($limit,60);
        $code=$r->bearerToken()??'';
        abort_unless(preg_match('/^[0-9a-f]{20}$/D',$code),401);
        $key='catalog-trial:'.hash('sha256',$code);
        $cache=Cache::store('file');
        abort_unless(($cache->get($key)['expires']??0)>time(),401);
        abort_unless($r->isJson(),415);
        $raw=$r->getContent();
        abort_if(strlen($raw)>8*1024*1024,413);
        $body=json_decode($raw,true,16);
        $station=$body['stationId']??'';
        abort_unless(is_string($station)&&preg_match('/^[0-9a-f]{32}$/D',$station),422);
        $cat=ShopCatalog::normalize($body,$station);
        $codes=[];$withPrice=0;$prices=0;$duplicates=[];
        foreach($cat['items'] as $item){
            foreach($item['codes'] as $code){
                if(isset($codes[$code]))$duplicates[$code]=true;
                $codes[$code]=true;
            }
            $count=0;
            foreach($item['prices'] as $p)if($p['price']!==null)$count++;
            if($count)$withPrice++;
            $prices+=$count;
        }
        $summary=['demo'=>$r->header('X-Trial-Sample')==='1','received'=>gmdate('c'),'captured'=>$cat['captured'],'items'=>count($cat['items']),
            'codes'=>count($codes),'duplicates'=>count($duplicates),'priceTypes'=>count((array)$cat['prices']),
            'prices'=>$prices,'noPrice'=>count($cat['items'])-$withPrice,'warehouses'=>count((array)$cat['warehouses']),
            'rests'=>count($body['tables']['rgItemRests']),'changes'=>count($body['tables']['rgItemRestsChange']),
            'unmatched'=>array_sum($cat['unmatched'])];
        $cache->lock($key.':lock',10)->block(3,function()use($cache,$key,$summary){
            abort_unless(($cache->get($key)['expires']??0)>time(),401);
            abort_unless($cache->put($key,['result'=>$summary],1800),503);
        });
        return response()->json(['trial'=>true,'digest'=>hash('sha256',$raw),'result'=>$summary])
            ->header('Cache-Control','private, no-store');
    }
}
