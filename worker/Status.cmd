@echo off
setlocal
"%SystemRoot%\System32\sc.exe" query TopazStationWorker
"%ProgramFiles%\TopazStationWorker\StationWorker.exe" status
pause
