# Feature check tree · AIO_PC_Doctor

Owner workflow (2026-12-22): check one item at a time in the running app, then report by ID. Mark: `OK` works · `UI` display error · `FAIL` feature broken · `BLOCKED` cannot test safely · `?` unsure. Screenshot name = ID (for example `3.2.1.png`). Destructive items (cleanup, secure erase, registry writes, driver install, restore, `/unsafe`): VM snapshot / fresh restore point first, otherwise `BLOCKED`.

Report template (copy, fill, send):

```text
ID: 3.2.1
Status: UI / FAIL / OK / BLOCKED
Scaling: 100% / 125% / 150%
What happened:
Screenshot: attached
```

## 1 · HOME

- [x] 1.1 Overview — Done, LOCKED (owner 2026-12-22: display OK)
  - [ ] 1.1.1 Health score + score details dialog
  - [ ] 1.1.2 Metric cards + 1m/5m range
  - [ ] 1.1.3 Shortcuts / quick actions navigation
  - [ ] 1.1.4 Detail panels (drives, priority, volumes)
  - [x] 1.1.5 Done — LOCKED (owner 2026-12-22): About Overview page revision, sample at ui-demo/about-overview.html — Warm Paper soft-light default / Forest Slate Dark tokens, content figures/thresholds unchanged, Not exposed as own note block, 960px anti-overflow, tabular-nums, 6 shortcut grid, top theme toggle + localStorage. Full spec in docs/DESIGN_RULES.md.
- [ ] 1.2 Playbooks
  - [ ] 1.2.1 Toolbar buttons (known: mixed styles, clipped borders)
  - [ ] 1.2.2 Start / step done / skip / verify / rollback / evidence / finish
  - [ ] 1.2.3 Printer / Windows Update / Crash Dumps troubleshooters

## 2 · SYSTEM & APPS

- [ ] 2.1 General (new sidebar hub 2026-12-22)
  - [ ] 2.1.1 General toggle sections (scroll, columns, filter box)
  - [ ] 2.1.2 Windows Features sections (System/Privacy/Gaming/Taskbar/Extras)
  - [ ] 2.1.3 Toggle on/off + state read-back + undo recording
  - [ ] 2.1.4 Advanced (only in UNSAFE_MODE — expect hidden otherwise)
- [ ] 2.2 System Tweaks
  - [ ] 2.2.1 Registry Fixes
  - [ ] 2.2.2 Shell & Fonts → About / Info / Add-Modify
  - [ ] 2.2.3 Shell & Fonts → Delete (desktop entries list)
  - [ ] 2.2.4 Shell & Fonts → Ready Menus
  - [ ] 2.2.5 Shell & Fonts → Run Dialog (keywords list)
  - [ ] 2.2.6 Shell & Fonts → System Variables (list + add)
  - [ ] 2.2.7 Shell & Fonts → Fonts (list, make default, duplicate count known)
- [ ] 2.3 Apps & Software
  - [ ] 2.3.1 App Installer (catalog, install)
  - [ ] 2.3.2 Portable Apps
  - [ ] 2.3.3 UWP / Startup / Autoruns
    - [ ] 2.3.3.1 Startup tab after MainForm partial split (2026-12-23, source-only): CI green on the split commit, then Windows check - cards load, search/filter/status/sort, select-all, enable/disable, backup strip, footer layout, both themes, EN/VI/zh, narrow + 200% DPI. Region moved verbatim to Forms/MainForm.StartupTab.cs; not Done until this passes
  - [ ] 2.3.4 Software License audit
- [ ] 2.4 Recovery & History
  - [ ] 2.4.1 Restore points / Restore & Undo
  - [ ] 2.4.2 System & Scan History

## 3 · SECURITY & COMPLIANCE

- [ ] 3.1 Compliance & Policy
  - [ ] 3.1.1 CIS Benchmark (scan, list, restore defaults)
    - [ ] 3.1.1.1 Defender batch DEF-CLOUD: probe vs Get-MpPreference, apply (confirm+restore point), verify, Restore Item undo; absent-policy FAIL honesty
    - [ ] 3.1.1.2 Defender batch DEF-TAMPER: read-only IsTamperProtected vs Get-MpComputerStatus, Apply/Restore show guidance and change nothing
    - [ ] 3.1.1.3 Defender batch DEF-ASR-OFFICE: Audit/Warn = FAIL, apply Block only this GUID, other ASR rules untouched, undo removes only this rule
    - [ ] 3.1.1.4 Defender batch DEF-SMARTSCREEN: Warn = FAIL, apply Block, unknown-download dialog has no bypass, undo
    - [ ] 3.1.1.5 Defender batch BL-RDV-DENY: unprotected USB mounts read-only, BitLocker drive writable, undo; warn users first
    - [ ] 3.1.1.6 Defender batch safeguards: none bulk-applied (Select Safe L1 excludes all five), tamper/GPO override failure rolls back with honest error, Restore All counts (36 Win11 / 35 Win10, 3 read-only untouched), both themes + EN/VI/zh screenshots
  - [ ] 3.1.2 Execution Control
  - [ ] 3.1.3 Browser / Account security posture
- [ ] 3.2 Threat & Privacy
  - [ ] 3.2.1 YARA scanner (rules, scan, quarantine)
  - [ ] 3.2.2 Secure Erase (VM only)

## 4 · DIAGNOSTICS

- [ ] 4.1 Network
  - [ ] 4.1.1 Toolbox (ping, DNS switcher, LAN tools)
  - [ ] 4.1.2 Monitor (live traffic, adapters)
  - [ ] 4.1.3 Wi-Fi Analyzer / Optimizer tabs
  - [ ] 4.1.4 Hosts editor (entries list, search, restore default)
- [ ] 4.2 Hardware & Disk
  - [ ] 4.2.1 Hardware sensors / inventory
  - [ ] 4.2.2 Diagnostics commands / error catalog
  - [ ] 4.2.3 Device drivers
  - [ ] 4.2.4 Disk health SMART / USB / battery / Disk I/O
  - [ ] 4.2.5 Processes & Performance (2026-12-23, source-only): Hardware hub pill + Ctrl+K EN/VI/zh, grouped Apps/Background/Windows, CPU % on second sample, memory/I/O/threads/handles vs Task Manager spot-check, search/sort/group toggle/pause, totals strip CPU/RAM/Disk/Network/GPU/Power (GPU honest N/A if counters absent), End task decline = nothing dies + critical refused + disposable app ends, About EN/VI/zh, both themes narrow + 200% DPI, sampling stops when tab hidden

## 5 · MAINTENANCE & REPORTS

- [ ] 5.1 Maintenance & Tools
  - [ ] 5.1.1 Cleaner (VM/snapshot first)
  - [ ] 5.1.2 File Unlocker / File Recovery
  - [ ] 5.1.3 Utilities (PDF, capture, compress, ISO, hex, hash)
- [ ] 5.2 Reports & Audit
  - [ ] 5.2.1 Reports export (HTML/CSV, redaction)
  - [ ] 5.2.2 Alerts & Audit chain
  - [ ] 5.2.3 Cloud Readiness

## 6 · APP SETTINGS

- [ ] 6.1 Settings (theme light/dark, EN/VI language, DPI, tray, autostart, update check)
  - [x] 6.1.1 Done — LOCKED (owner 2026-12-22): always-visible header SegmentedToggle — Warm Paper / Forest Dark + EN (default) / VI / 简体中文, 44px, 30px separation. Windows verification pending. Segmented pill theme select — Soft Light (warm off-white #F4F1EA, low-glare) / Dark, 48px tall; segmented language select EN (default) / VI / 简体中文; 30px separation between groups, labelled groups, wraps narrow. Sample: theme-language-toggle-sample.html. Scope Settings/sidebar only, Overview locked.
- [ ] 6.2 Cross-cutting: sidebar collapse, Ctrl+K palette, F8 dashboard, About tab in each workspace, window resize narrow/wide
- [ ] 6.3 Language matrix EN -> VI -> zh -> EN, no restart (code pass 2026-12-23, Windows evidence pending)
  - [ ] 6.3.1 Hero pills every hub (labels + widths, no clipping, no raw tab keys)
  - [ ] 6.3.2 Ctrl+K entries + search (EN/VI/zh keywords, ipBlock/urlFilter findable)
  - [ ] 6.3.3 Tooltips: menu bar, app hover, startup sort, Playbooks, IpBlock
  - [ ] 6.3.4 About tab EN/VI/zh incl. new ipBlockTab About; no empty bodies
  - [ ] 6.3.5 Network > IP Blacklist labels/status/tooltips in EN/VI/zh after switch
  - [ ] 6.3.6 Playbooks catalog EN/VI/zh: all 15 titles/symptoms, step titles/details/undo/linked-tool labels, toolbar buttons, dialogs/status after switch, zh search (code pass 2026-12-23, Windows evidence pending)
  - [ ] 6.3.7 Network > Hosts backup bar (Backup/Restore/Open folder + tooltips/dialogs) EN/VI/zh after switch, narrow width + 200% DPI wrapped height (code pass 2026-12-23, Windows evidence pending)
- [ ] 6.4 Orphan forms decision (owner, pending): SubForm / SplashForm / FileUnlockForm are on disk (.cs + .Designer.cs + .resx) but intentionally NOT in the csproj and not deleted - see docs/ISSUE_LOG.md 2026-12-23. Owner picks: delete in a separate commit, or revive (fix CheckForIllegalCrossThreadCalls = false, legacy theme, EN/VI/zh first). Do not add them to the csproj as-is

## Owner comment protocol

- `<path>: Done` — lock this UI + feature hard; Pepper must not change it.
- `<path>: please fix ...` — fix exactly that, scoped, no impact on other parts.

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](../docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
