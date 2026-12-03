@echo off
cd /d "%~dp0"
dotnet run
if errorlevel 1 pause
