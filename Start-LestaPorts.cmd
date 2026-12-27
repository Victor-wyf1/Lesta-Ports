@echo off
setlocal
cd /d "%~dp0"
if not exist "LestaPorts-Choices-v2.1.exe" (
 echo Missing LestaPorts-Choices-v2.1.exe. Place both files together.
 pause
 exit /b 1
)
echo Starting Lesta Ports v2.1. Check Alt+Tab for a Windows security prompt.
start "" explorer.exe "%~dp0LestaPorts-Choices-v2.1.exe"
powershell.exe -NoProfile -Command "$ws=New-Object -ComObject WScript.Shell; Add-Type -AssemblyName UIAutomationClient; $file=(Get-Item -LiteralPath '.\LestaPorts-Choices-v2.1.exe').FullName; $all=[System.Windows.Automation.Condition]::TrueCondition; for($i=0;$i -lt 40;$i++){Start-Sleep -Milliseconds 500; $p=Get-Process -Name 'LestaPorts-Choices-v2.1' -ErrorAction SilentlyContinue; if($p -and $p.MainWindowHandle){Write-Host 'Assistant started';exit 0}; foreach($w in [System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,$all)){if($w.Current.ClassName -ne '#32770'){continue}; $labels=$w.FindAll([System.Windows.Automation.TreeScope]::Descendants,$all) | ForEach-Object {$_.Current.Name}; if($labels -contains $file){Write-Host 'Windows dialog found. Activation requested:' $ws.AppActivate($w.Current.Name);exit 0}}};exit 1"
if errorlevel 1 (
 echo No window detected. Check Alt+Tab and Windows security notifications.
 pause
)
