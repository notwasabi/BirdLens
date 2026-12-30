@echo off
if "%~1"=="" (
  "%~dp0Setup.exe" restore
) else (
  "%~dp0Setup.exe" restore "%~f1"
)
pause
