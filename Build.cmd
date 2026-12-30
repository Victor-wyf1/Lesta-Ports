@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:winexe /r:System.Drawing.dll /out:LestaPorts-Choices-v2.5.exe /resource:SkinIndex.txt,SkinIndex /resource:Index.txt,Index /resource:SHA256SUMS.txt,Checksums /resource:Ports12.txt,Ports12 /resource:Table.txt,Table /resource:Dorm.txt,Dorm /resource:AL.txt,AL /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /resource:Parts.txt,Parts Ports.cs Independent.cs BA.cs Hoshino.cs Native.cs /resource:Native.txt,Native
exit /b %errorlevel%


