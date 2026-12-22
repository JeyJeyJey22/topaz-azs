    root /srv/azs-pilot/app/public;
    client_max_body_size 8m;
    add_header X-Content-Type-Options nosniff always;
    add_header X-Frame-Options DENY always;
    add_header Referrer-Policy no-referrer always;
    add_header X-Robots-Tag noindex always;
    location ~ ^/(app\.(css|js)|mark\.svg|solo\.png|[A-Za-z0-9_-]+\.woff2)$ {
        try_files $uri =404;
        expires -1;
    }
    location ~ /\. { return 404; }
    location / {
        include fastcgi_params;
        fastcgi_param SCRIPT_FILENAME /srv/azs-pilot/app/public/index.php;
        fastcgi_param SCRIPT_NAME /index.php;
        fastcgi_param HTTPS on;
        fastcgi_param HTTP_AUTHORIZATION $http_authorization;
        fastcgi_pass unix:/run/azs-pilot/app.sock;
    }
