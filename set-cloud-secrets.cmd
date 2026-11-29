@echo off
rem Saves the four MonsterASP connection strings (User Secrets id nta-crms-dev).
rem Double-click it. What you paste is hidden; each string is tested before it is saved.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\set-cloud-secrets.ps1"
echo.
pause
