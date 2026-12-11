@echo off
rem Sets where the API keeps athlete photos: Cloudinary (paste the API secret, hidden), test files, or off (User Secrets).
rem Double-click it. It tests the keys with Cloudinary before saving them, and uploads nothing.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\set-cloudinary-secrets.ps1"
echo.
pause
