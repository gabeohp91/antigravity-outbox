@echo off
rem Build AntigravityOutbox.exe (tray server) and outbox.exe (client) with the C# compiler that ships with Windows.
rem Bien dich AntigravityOutbox.exe (may chu o khay) va outbox.exe (client) bang trinh bien dich C# co san trong Windows.
rem Exit the tray app first if you build inside the install folder. / Thoat app o khay truoc neu build ngay trong thu muc cai.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /optimize+ /out:AntigravityOutbox.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll AntigravityOutbox.cs || exit /b 1
"%CSC%" /nologo /target:exe /optimize+ /out:outbox.exe /r:System.Core.dll outbox.cs || exit /b 1
echo OK
