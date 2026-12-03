@echo off
rem Starts NTA Athlete CRMS WITHOUT Visual Studio (Release build: faster, far less memory).
rem Close Visual Studio first. Double-click this file to run.
cd /d "%~dp0"

rem Windows locks the files of a running program, so the build cannot replace them while it runs.
rem 1. The club app: you close it yourself, so nothing you are typing is lost.
:waitapp
powershell -NoProfile -Command "if (Get-Process NTA_CRMS -ErrorAction SilentlyContinue | Where-Object { $_.Path -like '*\backend\bin\Release\*' }) { exit 1 }"
if errorlevel 1 (
  echo NTA CRMS is still open. Close it first, then press any key here.
  pause >nul
  goto waitapp
)

rem 2. The sync API from the last run: stopped here and started again below, so it never has to be closed by hand.
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter 'Name=''dotnet.exe''' | Where-Object { $_.CommandLine -like '*NTA.API\bin\Release\*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force; Wait-Process -Id $_.ProcessId -Timeout 10 -ErrorAction SilentlyContinue }"

rem 3. Build helpers left running by earlier builds hold about 0.5 GB of memory. This PC has 8 GB, and SQL Server
rem    stalls ("The wait operation timed out", stuck on "Opening the branch database") when memory runs short.
rem    They are closed first, and this build starts none that stay behind.
dotnet build-server shutdown >nul 2>&1

echo Building (Release)...
dotnet build backend\backend.slnx -c Release -v q -nologo --disable-build-servers
if errorlevel 1 (
  echo.
  echo Build failed - see the messages above.
  pause
  exit /b 1
)

rem The sync API (needed only when you click "Sync to cloud"). Development = reads User Secrets.
set ASPNETCORE_ENVIRONMENT=Development
start "NTA API (leave open)" /min dotnet NTA.API\bin\Release\net10.0\NTA.API.dll --urls http://localhost:5088

rem The desktop app.
start "" backend\bin\Release\net10.0-windows\NTA_CRMS.exe
