# AIO Agent uninstaller: local uninstall always allowed, no server permission needed.
# Removes only the agent service + agent data folder; nothing else on the PC.
$ErrorActionPreference = 'Stop'
$svc = 'AIO_PC_Doctor_Agent'
if (Get-Service $svc -ErrorAction SilentlyContinue) {
  Stop-Service $svc -Force -ErrorAction SilentlyContinue
  sc.exe delete $svc | Out-Null
}
Unregister-ScheduledTask -TaskName 'AIO_PC_Doctor_Agent' -Confirm:$false -ErrorAction SilentlyContinue
$dir = Join-Path $env:ProgramData 'AIO_PC_Doctor\Agent'
if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
Write-Host 'AIO Agent removed (service + token/policy/logs). Admin: also revoke device in admin page.'
