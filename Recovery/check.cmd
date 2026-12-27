@echo off
chcp 65001 >nul
pushd "%~dp0"
dotnet Nocturne.Profile.dll --check "..\.."
set "result=%errorlevel%"
popd
pause
exit /b %result%
