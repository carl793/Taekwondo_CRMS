@echo off
rem Starts the Provider Console (developer / super admin) WITHOUT Visual Studio (Release build).
rem Needs the local Master SQL instance running:  net start MSSQL$NTA_MASTER
cd /d "%~dp0"

echo Building (Release)...
dotnet build NTA.PROVIDER\NTA.PROVIDER.csproj -c Release -v q -nologo
if errorlevel 1 (
  echo.
  echo Build failed - see the messages above.
  pause
  exit /b 1
)

start "" NTA.PROVIDER\bin\Release\net10.0-windows\NTA_Provider.exe
