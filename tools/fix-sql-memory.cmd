@echo off
rem One-time fix: restarts the four NTA SQL instances and sets their memory cap to 512 MB.
rem Double-click it and click Yes when Windows asks for administrator permission.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0fix-sql-memory.ps1"
