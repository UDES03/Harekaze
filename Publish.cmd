@echo off
setlocal
cd /d "%~dp0"
if not exist ".git" (
  echo Run Publish.cmd in your original Harekaze Git folder, not an extracted ZIP.
  pause
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Publish.ps1"
set "result=%errorlevel%"
if not "%result%"=="0" echo Publication stopped. See the message above.
pause
exit /b %result%
