@echo off
rem Empties the demo tenants' day-to-day records (local and cloud) so fresh demo data is created.
rem Shows what would be removed first. Nothing is changed unless you type RESET.
rem One tenant only:  reset-demo-data.cmd A
cd /d "%~dp0"
set ONLY=
if not "%~1"=="" set ONLY=-Only %~1
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\reset-demo-data.ps1" -Apply %ONLY%
echo.
pause
