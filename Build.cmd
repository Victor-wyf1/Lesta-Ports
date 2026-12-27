@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:exe /out:LestaPorts.exe /resource:SHA256SUMS.txt,Checksums /resource:Ports12.txt,Ports12 /resource:Table.txt,Table /r:System.IO.Compression.dll /r:System.Windows.Forms.dll Ports.cs
exit /b %errorlevel%
