@echo off
setlocal DisableDelayedExpansion
chcp 65001 >nul
title Lesta Ports - Launcher 2.5.1
pushd "%~dp0" || (echo Cannot open launcher folder & pause & exit /b 1)
echo 正在启动莱服港口助手 v2.5.1，请勿重复点击。
echo 如果 Windows 正在等待确认，请按 Alt+Tab 查找安全提示。
echo.
if not exist "LestaPorts-Choices-v2.5.1.exe" (
 echo 未找到配套 EXE。请先右键 ZIP 选择全部解压，保留原始文件名。
 goto fail
)
powershell.exe -NoLogo -NoProfile -Command "$ErrorActionPreference='Stop'; try { $file=(Get-Item -LiteralPath '.\LestaPorts-Choices-v2.5.1.exe').FullName; if([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($file))).Replace('-','') -ne '71EBDE59015D01968B2D91994157B0808D9285C39BE68F66789DF377494DEEA4'){throw 'EXE SHA-256 mismatch. Download the complete ZIP again.'}; $si=[Diagnostics.ProcessStartInfo]::new($file); $si.UseShellExecute=$true; $si.WorkingDirectory=[IO.Path]::GetDirectoryName($file); $p=[Diagnostics.Process]::Start($si); for($i=0;$i -lt 80;$i++){Start-Sleep -Milliseconds 250; $windows=Get-Process -Name 'LestaPorts-Choices-v2.5.1' -ErrorAction SilentlyContinue; foreach($w in $windows){if($w.MainWindowHandle -and $w.MainWindowTitle -like '*v2.5.1* AL *' -and $w.Responding){Write-Host $w.MainWindowTitle; exit 0}}; if($p -and $p.HasExited -and $p.ExitCode -ne 0){throw ('Exit code: '+$p.ExitCode)}}; throw 'No main window after 20 seconds.' }catch{Write-Host $_.Exception.GetBaseException().Message;exit 1}"
if errorlevel 1 goto fail
popd
exit /b 0
:fail
echo.
echo 启动没有完成。请查看上面的信息，检查 Windows 安全通知。无需关闭安全防护。
echo 当前目录
cd
pause
popd
exit /b 1
