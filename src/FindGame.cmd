@echo off
if "%~1"=="" (
  "%~dp0Setup.exe" find
) else (
  "%~dp0Setup.exe" find "%~f1"
)
pause
