@echo off
rem Removes a branch made while rehearsing "add a branch" (Tenant C), so the rehearsal can run again.
rem Shows what would be removed first. Nothing is changed unless you type the branch name again.
rem Close the CRMS app and the Provider Console first.
rem   remove-demo-branch.cmd Toril              (club TENANT-C)
rem   remove-demo-branch.cmd "Toril" TENANT-B   (another club)
rem   remove-demo-branch.cmd                    (lists the branch workstations added on this PC)
cd /d "%~dp0"
set TOOL=tools\dev\remove-demo-branch
if "%~1"=="" (
  dotnet run --project %TOOL% -c Release --disable-build-servers -- --list
  echo.
  echo Usage: remove-demo-branch.cmd "branch name" [club code]
  goto end
)
set CLUB=%~2
if "%CLUB%"=="" set CLUB=TENANT-C
dotnet run --project %TOOL% -c Release --disable-build-servers -- --club %CLUB% --branch "%~1"
if errorlevel 1 goto end
echo.
set CONFIRM=
set /p CONFIRM=Type the branch name again to remove it (anything else cancels):
if /i not "%CONFIRM%"=="%~1" (
  echo Cancelled. Nothing was changed.
  goto end
)
dotnet run --project %TOOL% -c Release --no-build -- --club %CLUB% --branch "%~1" --yes
:end
dotnet build-server shutdown >nul 2>&1
echo.
pause
