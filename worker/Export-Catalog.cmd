@echo off
setlocal
cd /d "%~dp0" || exit /b 1
"%~dp0Worker\StationWorker.exe" export-catalog
if errorlevel 1 echo Export failed. Please review the message above.
pause
