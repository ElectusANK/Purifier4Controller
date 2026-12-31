@echo off
setlocal
cd /d "%~dp0src" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Missing .NET Framework C# compiler.
  exit /b 1
)
if not exist "..\bin" mkdir "..\bin"
set "FLAGS=/nologo /codepage:65001 /platform:anycpu /optimize+ /resource:Strings.txt,Strings.txt /resource:Mark.ico,Mark.ico /resource:..\LICENSE,LICENSE /r:System.Runtime.Serialization.dll /r:System.Security.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll"
"%CSC%" %FLAGS% /target:winexe /win32icon:Mark.ico /out:..\bin\Purifier4Controller-v1.0.2.exe *.cs
if errorlevel 1 exit /b 1
echo Built bin\Purifier4Controller-v1.0.2.exe
if /i not "%~1"=="test" exit /b 0
"%CSC%" %FLAGS% /target:exe /main:Purifier4.Smoke /out:..\bin\Smoke.exe *.cs ..\tests\Smoke.cs
if errorlevel 1 exit /b 1
"..\bin\Smoke.exe"
exit /b %errorlevel%
