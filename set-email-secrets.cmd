@echo off
rem Chooses how the API sends email: test files, Gmail to one test inbox, or off (User Secrets).
rem Double-click it. The App Password you paste is hidden. It sends nothing itself.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\set-email-secrets.ps1"
echo.
pause
