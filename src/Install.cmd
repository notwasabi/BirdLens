@echo off
if "%~1"=="" (
  "%~dp0Setup.exe" install
) else (
  "%~dp0Setup.exe" install "%~f1"
)
pause
