@echo off
cd /d "%~dp0"
set "fw=%windir%\Microsoft.NET\Framework64\v4.0.30319"
"%fw%\csc.exe" /nologo %1 /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:Doctor.exe /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll /r:"%fw%\WPF\PresentationFramework.dll" /r:"%fw%\WPF\PresentationCore.dll" /r:"%fw%\WPF\WindowsBase.dll" *.cs
