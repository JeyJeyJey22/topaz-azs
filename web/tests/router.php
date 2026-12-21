<?php
if(preg_match('~^/(app\.(js|css)|mark\.svg|[A-Za-z0-9._-]+\.woff2)$~',parse_url($_SERVER['REQUEST_URI'],PHP_URL_PATH)))return false;
require __DIR__.'/../public/index.php';
