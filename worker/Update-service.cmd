@echo off
setlocal
cd /d "%~dp0" || exit /b 1
"%~dp0Worker\StationWorker.exe" update
if errorlevel 1 echo Check the message above and verify service status with Status.cmd.
pause
