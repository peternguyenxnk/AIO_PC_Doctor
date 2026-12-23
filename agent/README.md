# AIO Agent — Phase 1 prototype (branch only)

Isolated prototype, **not** wired into the WinForms app, no real remote execution.
See `docs/AGENT_REMOTE_PLAN.md` (EN/VI) for consent/auth/LAN-VPN design and phases.

- `protocol.py` — allowlisted commands, policy schema, token hashing, dry-run-only
  uninstall, disk-health normalization (power-on hours, SSD wear, honest N/A).
- `install-agent.ps1` / `uninstall-agent.ps1` — consent-gated; refuse without
  `-IConsent` (install) and only remove the agent folder/task (uninstall).
- `tests/test_protocol.py` — `python3 -m unittest discover -s agent/tests`
