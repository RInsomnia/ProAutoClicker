@echo off
rem Builds ProAutoClicker.exe with the C# compiler that ships with Windows.
rem Nothing needs to be installed. Usage: build.bat   (add "ci" to skip pause / auto-start)
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework 4 compiler not found.
  exit /b 1
)
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:assets\icon.ico /out:dist\ProAutoClicker.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /recurse:src\*.cs
if errorlevel 1 (
  echo Build failed.
  if /i not "%~1"=="ci" pause
  exit /b 1
)
echo Build OK: dist\ProAutoClicker.exe
if /i not "%~1"=="ci" start "" dist\ProAutoClicker.exe
