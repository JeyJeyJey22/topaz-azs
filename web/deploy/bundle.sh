#!/bin/bash
set -eu
umask 077
COPYFILE_DISABLE=1 tar --no-xattrs -czf /tmp/topaz-web-release.tgz --exclude='bootstrap/cache' --exclude='*.DS_Store' app bootstrap config public routes vendor .env.example prepare.php setup.php deploy composer.json composer.lock
