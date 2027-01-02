@echo off
cd /d "%~dp0"
set "fw=%windir%\Microsoft.NET\Framework64\v4.0.30319"
if not exist Doctor.ico (
  "%fw%\csc.exe" /nologo /r:System.Drawing.dll /out:IconTool.exe tools\Icon.cs
  if errorlevel 1 exit /b 1
  IconTool.exe
  if errorlevel 1 exit /b 1
)
"%fw%\csc.exe" /nologo %1 /win32manifest:app.manifest /win32icon:Doctor.ico /resource:Doctor.ico,Doctor.ico /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:Doctor.exe /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll /r:"%fw%\WPF\PresentationFramework.dll" /r:"%fw%\WPF\PresentationCore.dll" /r:"%fw%\WPF\WindowsBase.dll" *.cs
