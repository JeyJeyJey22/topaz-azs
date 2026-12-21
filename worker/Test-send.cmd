@echo off
setlocal
"%~dp0Worker\StationWorker.exe" test-send
if errorlevel 1 echo Test not completed. Review the message above.
pause
