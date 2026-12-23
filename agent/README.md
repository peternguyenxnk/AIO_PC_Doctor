# AIO Agent — Phase 2 prototype (branch only, do not merge/deploy yet)

Isolated from the WinForms app (no locked-area change). Design: `docs/AGENT_REMOTE_PLAN.md` (EN/VI).

## Pieces
- `protocol.py` — allowlisted commands, policy schema, token hashing, disk-health
  normalization (power-on hours, SSD wear, honest N/A). Shared by server + tests;
  the C# agent mirrors it and re-validates every command.
- `server.py` — stdlib-only admin server + UI (machine list; tabs Overview /
  Software / License / Disk HDD-SSD / Policy / Log; send-command; history/audit).
  Enrollment codes one-time 15 min, device tokens stored as SHA-256 hash only,
  revocable, admin login via `AIO_ADMIN_PASSWORD_HASH` + HttpOnly session cookie.
  Plain HTTP refused except localhost; LAN/VPN needs `--cert/--key` (HTTPS).
- `AioAgent/Program.cs` + `AioAgent.csproj` (.NET Framework 4.8, standalone,
  not in the solution) — Windows service, outbound HTTPS polling only, DPAPI
  token storage, replay cache. Real execution: `inventory_now`, `list_apps`,
  `license_status` (status only, no keys), `disk_health` (MSFT_PhysicalDisk +
  reliability counters; hours/wear or honest N/A), `set_policy` (allowlisted
  keys). `uninstall_app` stays **dry-run** in Phase 2; `update_agent` refused
  until signed installer (Phase 3); `uninstall_agent` only if local
  `allow_remote_uninstall=true` (default false). Never arbitrary shell.
- `install-agent.ps1` / `uninstall-agent.ps1` — consent-gated install
  (`-IConsent`, https only, enroll then register service); local uninstall
  always allowed, removes only agent service + data folder.

## Try it (test LAN/VM only)
```powershell
# server (admin PC): set hash, then run with TLS cert for LAN
$env:AIO_ADMIN_PASSWORD_HASH = (python -c "import hashlib;print(hashlib.sha256(b'CHANGE-ME').hexdigest())")
python agent/server.py --host 0.0.0.0 --port 8443 --cert cert.pem --key key.pem
# user PC (admin PowerShell): build AioAgent, create enrollment code in admin UI, then
.\agent\install-agent.ps1 -ServerUrl https://<admin-lan-ip>:8443 -EnrollmentCode <code> -IConsent
```

## Tests
`python -m unittest discover -s agent/tests` (protocol + server end-to-end:
login, enrollment one-time/consent, allowlist rejection, destructive
confirm+reason, dry-run default, replay idempotent, revoke, audit, no secrets).
CI also builds `AioAgent.csproj` with MSBuild.
