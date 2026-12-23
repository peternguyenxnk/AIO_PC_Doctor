# AIO Agent uninstaller (prototype): removes only the agent folder/task.
$ErrorActionPreference = 'Stop'
$dir = Join-Path $env:ProgramData 'AIO_PC_Doctor\Agent'
Unregister-ScheduledTask -TaskName 'AIO_PC_Doctor_Agent' -Confirm:$false -ErrorAction SilentlyContinue
if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
Write-Host 'AIO Agent removed (local uninstall always allowed).'
