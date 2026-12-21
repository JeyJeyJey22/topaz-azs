@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "APP=%ProgramFiles%\TopazStationWorker"
set "SC=%SystemRoot%\System32\sc.exe"
"%SC%" query TopazStationWorker >nul 2>nul
if not errorlevel 1 goto exists
if exist "%APP%" goto exists
if exist "%ProgramData%\TopazStationWorker\settings.dpapi" echo Existing configuration and API destination will be retained.
echo StationWorker 0.3.2 installs a local Windows service with read-only Firebird transactions.
echo Optional setup with SYSDBA creates a separate Firebird reader after confirmation.
echo No API is configured on first install. Requires Windows administrator.
"%SystemRoot%\System32\choice.exe" /C YN /M "Install TopazStationWorker"
if not "%ERRORLEVEL%"=="1" exit /b 0
"%~dp0Worker\StationWorker.exe" init || goto retry
mkdir "%APP%" || goto fail
"%SystemRoot%\System32\robocopy.exe" "%~dp0Worker" "%APP%" /E /R:1 /W:1 /NFL /NDL /NJH /NJS
if errorlevel 8 goto fail
"%SC%" create TopazStationWorker binPath= "\"%APP%\StationWorker.exe\" service" start= auto obj= "NT AUTHORITY\LocalService" DisplayName= "Topaz Station Worker" || goto fail
"%SC%" failure TopazStationWorker reset= 86400 actions= restart/60000/restart/120000/restart/300000
"%SC%" start TopazStationWorker || goto fail
echo Start requested. Run Connect.cmd as administrator to link the cabinet.
echo Check worker.log in "%ProgramData%\TopazStationWorker"
pause
exit /b 0
:exists
echo Service or destination exists. See README.txt.
goto fail
:retry
echo Setup incomplete. Service was not registered. See README.txt.
:fail
pause
exit /b 1
