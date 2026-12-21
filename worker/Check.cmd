@echo off
setlocal
cd /d "%~dp0"
"Worker\StationWorker.exe" check 289 250
if errorlevel 1 echo Check failed. Please review the message above.
pause
