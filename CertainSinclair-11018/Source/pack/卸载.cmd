@echo off
setlocal DisableDelayedExpansion
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0CertainSinclair.ps1" -Action uninstall
set result=%errorlevel%
pause
exit /b %result%
