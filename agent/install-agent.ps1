# AIO Agent Phase 1 installer (prototype). Consent-gated; no silent install.
param([Parameter(Mandatory=$true)][string]$ServerUrl,
      [Parameter(Mandatory=$true)][string]$EnrollmentCode,
      [switch]$IConsent)
$ErrorActionPreference = 'Stop'
if (-not $IConsent) { throw 'Refusing: re-run with -IConsent after reading what the agent collects/controls (docs/AGENT_REMOTE_PLAN.md).' }
if ($ServerUrl -notmatch '^https://') { throw 'ServerUrl must be https:// (LAN/VPN only).' }
# Phase 2 will: exchange one-time EnrollmentCode for per-device token, store via DPAPI,
# install signed service polling outbound only. Phase 1 records consent only.
$dir = Join-Path $env:ProgramData 'AIO_PC_Doctor\Agent'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
@{ server=$ServerUrl; consentUtc=(Get-Date).ToUniversalTime().ToString('o'); phase=1 } |
  ConvertTo-Json | Set-Content (Join-Path $dir 'consent.json') -Encoding UTF8
Write-Host "Consent recorded in $dir. Phase 1 prototype: no service installed yet."
