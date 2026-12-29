@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
"%FX%\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /warnaserror /optimize+ /out:FuruTerminalTidy.exe /r:"%FX%\WPF\UIAutomationClient.dll" /r:"%FX%\WPF\UIAutomationTypes.dll" /r:"%FX%\WPF\WindowsBase.dll" src\Tidy.cs src\Policy.cs src\LocalRules.cs src\Updates.cs
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
