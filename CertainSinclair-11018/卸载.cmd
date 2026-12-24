@echo off
setlocal DisableDelayedExpansion
if exist "%~dp0changes.json" goto :run_ps1
chcp 65001 >nul
echo.
echo ================================================================
echo  [提示] 您下载的是 GitHub 源码仓库，不包含完整整合包资源！
echo  请前往 GitHub Releases 下载完整整合包（CertainSinclair_BepInEx_v2.28.1.zip）：
echo  https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases/tag/CertainSinclair-v2.28.1
echo ================================================================
echo.
pause
exit /b 1
:run_ps1
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0CertainSinclair.ps1" -Action uninstall
set result=%errorlevel%
pause
exit /b %result%
