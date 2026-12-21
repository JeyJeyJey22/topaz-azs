@echo off
setlocal
"%ProgramFiles%\TopazStationWorker\StationWorker.exe" connect
if errorlevel 1 echo Check the message above. Install or update the worker first.
pause
