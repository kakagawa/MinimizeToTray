@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:assets\app.ico /resource:assets\app.ico,app.ico /out:MinimizeToTray.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll MinimizeToTray.cs
