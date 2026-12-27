@echo off
chcp 65001 >nul
pushd "%~dp0"
dotnet Nocturne.Profile.dll --verify "..\.."
set "result=%errorlevel%"
popd
pause
exit /b %result%
