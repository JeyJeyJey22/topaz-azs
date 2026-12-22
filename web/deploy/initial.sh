#!/bin/bash
set -euo pipefail
cd /srv/azs-pilot/app
umask 077
test ! -e .env
test ! -e /etc/systemd/system/azs-pilot.service
install -m 644 deploy/fpm.conf /srv/azs-pilot/fpm.conf
install -m 644 deploy/azs-pilot.service /etc/systemd/system/azs-pilot.service
/opt/php82/sbin/php-fpm -t -y /srv/azs-pilot/fpm.conf
export STATION_PG_PASS="$(openssl rand -hex 32)" STATION_PG_USER=azspilot STATION_PG_DB=azspilot
printf "ALTER ROLE azspilot WITH PASSWORD '%s';\n" "$STATION_PG_PASS" | runuser -u postgres -- psql -v ON_ERROR_STOP=1 -d azspilot
/opt/php82/bin/php setup.php https://azs.solo-gsm.ru > /srv/azs-pilot/access.tmp
unset STATION_PG_PASS
chown root:azspilot .env
chmod 640 .env
mkdir -p storage/framework/{cache/data,sessions,views} storage/logs bootstrap/cache
chown -R azspilot:azspilot storage bootstrap/cache
chmod -R u+rwX,go-rwx storage bootstrap/cache
runuser -u azspilot -- /opt/php82/bin/php prepare.php ../initial-data.json | grep -x OK
systemctl daemon-reload
systemctl enable --now azs-pilot
systemctl is-active azs-pilot
install -m 644 deploy/nginx-app.inc /etc/nginx/conf.d/station-pilot.inc
install -m 644 deploy/nginx.conf /etc/nginx/conf.d/station-pilot.conf
nginx -t && systemctl reload nginx
