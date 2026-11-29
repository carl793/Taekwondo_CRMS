@echo off
rem Starts NTA Athlete CRMS WITHOUT Visual Studio (Release build: faster, far less memory).
rem Close Visual Studio first. Double-click this file to run.
cd /d "%~dp0"

echo Building (Release)...
dotnet build backend\backend.slnx -c Release -v q -nologo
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
