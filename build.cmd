@echo off
setlocal
pushd "%~dp0" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:exe /optimize+ /platform:anycpu /codepage:65001 /out:ThemeParkRU.exe src\Installer.cs src\ReleaseFiles.cs
set "result=%errorlevel%"
popd
exit /b %result%
