# AIO Agent Phase 2 installer (prototype, branch only). Consent-gated; no silent install.
# Requires: local admin, AioAgent.exe, https server (LAN/VPN), one-time enrollment code.
param([Parameter(Mandatory=$true)][string]$ServerUrl,
      [Parameter(Mandatory=$true)][string]$EnrollmentCode,
      [switch]$IConsent)
$ErrorActionPreference = 'Stop'
if (-not $IConsent) {
  Write-Host 'Collects: hostname, user, OS, RAM, apps, license status, disk health (power-on hours / SSD wear).'
  Write-Host 'Admin sends allowlisted commands only (no shell). Pause/uninstall locally anytime.'
  throw 'Refusing: re-run with -IConsent after reading docs/AGENT_REMOTE_PLAN.md.'
}
if ($ServerUrl -notmatch '^https://') { throw 'ServerUrl must be https:// (LAN/VPN only).' }
$exe = Join-Path $PSScriptRoot 'AioAgent\AioAgent.exe'
if (-not (Test-Path $exe)) { $exe = Join-Path $PSScriptRoot 'AioAgent.exe' }
if (-not (Test-Path $exe)) { throw 'AioAgent.exe not found (build agent/AioAgent/AioAgent.csproj).' }
& $exe --enroll $ServerUrl $EnrollmentCode --consent
if ($LASTEXITCODE -ne 0) { throw "Enrollment failed (exit $LASTEXITCODE)." }
$svc = 'AIO_PC_Doctor_Agent'
if (Get-Service $svc -ErrorAction SilentlyContinue) { Stop-Service $svc -Force; sc.exe delete $svc | Out-Null; Start-Sleep 1 }
New-Service -Name $svc -BinaryPathName "`"$exe`"" -DisplayName 'AIO PC Doctor Agent' `
  -Description 'Outbound-only allowlisted remote management agent (consent-based).' -StartupType Automatic | Out-Null
Start-Service $svc
Write-Host 'AIO Agent installed + running. Local uninstall: agent/uninstall-agent.ps1'
