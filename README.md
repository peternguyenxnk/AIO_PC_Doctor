<h1 align="center">🩺 AIO PC Doctor</h1>

<p align="center">
  <strong>One Windows support suite for diagnosis, repair guidance, hardening, recovery and reporting.</strong><br>
  A modern WebView2 health dashboard on top of proven native WinForms tools — real machine state,
  clear warnings, and honest <code>N/A</code> instead of invented values.
</p>

<p align="center">
  <a href="https://github.com/peternguyenxnk/AIO_PC_Doctor/actions"><img src="https://github.com/peternguyenxnk/AIO_PC_Doctor/actions/workflows/build.yml/badge.svg" alt="CI: GitHub Actions"></a>
  <img src="https://img.shields.io/badge/Version-1.0.0%20Pilot-orange?style=for-the-badge" alt="Version 1.0.0 Pilot">
  <img src="https://img.shields.io/badge/Status-Windows%20verification%20pending-yellow?style=for-the-badge" alt="Status: Windows verification pending">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-purple?style=for-the-badge" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/Dashboard-WebView2-2F6BFF?style=for-the-badge" alt="WebView2 dashboard">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0-green?style=for-the-badge" alt="License: GPL-3.0"></a>
</p>

<p align="center">
  <a href="#-highlights">Highlights</a> ·
  <a href="#-dashboard">Dashboard</a> ·
  <a href="#-12-feature-groups--154-entries">Feature Groups</a> ·
  <a href="#-feature-table">Features</a> ·
  <a href="#-safety-by-design">Safety</a> ·
  <a href="#-build--run">Build</a> ·
  <a href="#-known-limitations">Limitations</a> ·
  <a href="#-documentation">Docs</a> ·
  <a href="README.vi.md">Tiếng Việt</a>
</p>

> [!WARNING]
> **AIO PC Doctor 1.0.0 is a dashboard pilot, not a release.** The revised WebView2
> overview and the single standard ZIP still need a fresh Windows verification run:
> startup, elevated WebView2 initialization, live data, navigation, native fallback,
> DPI scaling and screenshots. There is no approved public download yet.

---

## ✨ Highlights

| | Capability | What it gives you |
|---|---|---|
| 🩺 | **WebView2 health dashboard** | Live machine-health overview with score detail, CPU/RAM/disk/battery/driver cards and charts. C# collects real Windows data; the dashboard only renders it. Missing sensors stay `N/A`, never invented. |
| 🧭 | **154 entries · 12 groups** | A complete screen and workflow inventory, traced to source in [ui-demo/inventory.md](ui-demo/inventory.md), plus three shared Ctrl+K shortcuts. |
| 🛠️ | **18 guided IT playbooks** | Step-by-step help for lost internet, printer, Outlook, Teams, slow PC, full disk, Windows Update, Wi-Fi, domain, BSOD, suspected malware, VPN/RDP, high CPU/RAM and drivers — read-only checks first, confirmed changes after. |
| 🛡️ | **Hardening & policy** | Windows tweaks read from real state, CIS Benchmark scoring subset, execution control, browser/account posture, BitLocker status and certificate expiry. |
| 🔎 | **YARA & secure erase** | Bundled YARA triage with honest verdicts and manual quarantine; NIST SP 800-88 aligned secure-erase records. A match never auto-deletes a file. |
| 🌐 | **Network & hardware** | DNS presets/benchmark/backup-restore, ping, traceroute, ports, Wake-on-LAN, LAN scan, read-only Wi-Fi Optimizer analysis, hosts editing, URL filtering by category (online update, hosts-based), IP blacklist blocking (FireHOL/Spamhaus/Emerging Threats + custom sources, Windows Firewall), hardware inventory, SMART/disk health and interactive device tests. |
| ↩️ | **History & recovery** | Change history, tweak undo, restore points and recovery guidance with verification instead of fake success. |
| 📋 | **Reports & audit** | Offline HTML reporting, asset inventory, diagnostic bundle, snapshot diff, redaction and SHA-256 digest for ticket-ready evidence. |
| 🌍 | **Languages** | English, Vietnamese and Simplified Chinese UI, incl. hero pills, Ctrl+K, menu/app tooltips, IP Blacklist, the full Playbook catalog (titles/steps/undo/buttons) and Hosts backup bar; documented fallback where a panel is not yet fully localized. Windows language-matrix verification pending. |

## 🖥️ Dashboard

The overview is the pilot's centerpiece:

- **Native host, web renderer.** The WinForms host collects measurements in C# and
  sends them to the embedded WebView2 dashboard; charts keep a rolling five-minute
  window. The browser preview in [ui-demo/index.html](ui-demo/index.html) shares the
  template and stylesheet but uses fixture data — it is a visual reference, not proof
  of live behavior.
- **Score with receipts.** The health score and its deductions are decided in C#, so
  the dashboard cannot quietly invent a better result. Unknown values render as a
  dash with a reason.
- **Locked-down WebView2.** Navigation is restricted, new windows, permission prompts
  and host objects are blocked, and the native overview remains available as fallback.
  Press **F8** in the native window to reopen the dashboard.
- **Tools stay native.** Every existing tool keeps running in its native panel; the
  dashboard is an overview and launcher, not a rewrite of 154 workflows.

```mermaid
flowchart LR
    W["🪟 Windows state<br/>WMI · registry · services"] --> C["⚙️ C# host<br/>collect · score · redact"]
    C -->|"JSON, 1s"| D["🩺 WebView2 dashboard<br/>cards · charts · score"]
    D -->|"open workspace"| N["🧰 Native WinForms tools<br/>154 entries · 12 groups"]
    C --> R["📋 Reports<br/>HTML · bundle · snapshot"]
```

## 🧭 12 Feature Groups · 154 Entries

| # | Group | Entries | Covers |
|---:|---|---:|---|
| 1 | 🩺 Overview | 1 | System health, score detail, quick actions |
| 2 | 🛠️ IT Playbooks | 18 | Guided incident workflows, read-only checks first |
| 3 | 🎛️ Windows Tweaks | 9 | General/Advanced toggles, Registry, Integrator, context menu, environment, fonts |
| 4 | 📦 Apps & License | 10 | Winget, installed apps, startup, Autoruns, license status, Portable Apps official-icon wrapping cards |
| 5 | ↩️ Recovery & History | 5 | Undo, restore points, change history |
| 6 | 🛡️ CIS & Policy | 9 | CIS scoring, execution control, browser/account, BitLocker, certificates |
| 7 | 🔎 YARA & Secure Erase | 5 | Malware triage, quarantine, rule packs, secure-erase records |
| 8 | 🌐 Network & Connectivity | 21 | DNS, ping, traceroute, ports, Wake-on-LAN, LAN scan, read-only Wi-Fi Optimizer, hosts, traffic monitor |
| 9 | 💻 Hardware & Drives | 31 | Inventory, diagnostics, device tests, SMART, disk health, drivers |
| 10 | 🧹 Cleanup & Utilities | 21 | Cleanup, locked files, recovery, PDF tools, screenshot, file compression, hash, USB history, copy queue, ISO, hex |
| 11 | 📋 Reports & Audit | 17 | HTML report, asset inventory, alerts, diagnostic bundle, snapshots, local cloud readiness |
| 12 | ⚙️ Settings | 7 | Behavior, appearance, language, updates, settings backup, About |
| 13 | 🛰️ Security Operations (AiSOC) | 4 | Local triage queue correlating CIS gaps + last YARA verdict: explainable score, signal health, indicative MITRE ATT&CK, decision ledger, redacted export (14th sidebar workspace; entry recount owed with Task Manager panels) |

Plus three shared **Ctrl+K** pages: quick IT tools, machine profile export/import
with dry-run preview, and baseline drift comparison. Full traceability:
[ui-demo/inventory.md](ui-demo/inventory.md).

## 📋 Feature Table

| Area | Feature | Description | Status / Safety |
|---|---|---|---|
| Overview | WebView2 health dashboard | Live score, cards and charts from real Windows data; native fallback; F8 reopens | 🟡 Pilot — Windows verification pending |
| Playbooks | 15 guided playbooks + 3 quick troubleshooters, grouped Network/Mail/Performance/System/Security/Onboarding with group filter + search + Clear search; MANUAL checklist with NO auto-fix - numbered flow `1) Start checklist` -> `2) Open tool / Show manual instructions` -> `3) Mark selected step done` (record only) -> `4) Check: is it fixed?` -> `5) Finish & record result`, plus `About: how Playbooks work`, view-only undo help, always-visible next-action/disabled-reason guidance, catalog locked while running; catalog titles/symptoms/steps/undo/linked-tool labels, buttons, tooltips and About EN/VI/zh | Network, printer, Outlook, Teams, performance, update, Wi-Fi, domain, BSOD, malware suspicion, VPN/RDP, drivers | Available in source; manual guidance, not auto-fix; Windows verification pending |
| Tweaks | Real-state Windows toggles | Privacy, performance, Explorer/UI, security and update switches read from Windows | Available; undo recorded where the platform allows |
| Apps | Winget & software management | Search, upgrade list, confirmed install/upgrade, installed apps, startup, Autoruns | Available; exact package IDs, never silent |
| Apps | Task Manager companion (Details / Users / Services / App History) | Every process (PID, session, token user, status, CPU %, memory, threads), sessions grouped by user, ALL services (status/start type/PID/log-on), per-app CPU/memory since process start; startup impact stays on Startup Apps, process sockets stay in Network Monitor | Available in source; End task + service start/stop/restart confirm first, critical processes/services refused, PID-reuse identity guard; Windows SRUM App History is not exposed and never invented; Windows verification pending |
| Recovery | Undo & restore points | Change history, tweak undo, restore-point creation with verification | Available; success only when verified |
| CIS & Policy | CIS subset & execution control | Expected-vs-actual scoring, script/LOLBin blocking, browser/account posture, BitLocker, certificates | Partial by design; not the complete CIS Benchmark |
| YARA | Malware triage | File/folder/Downloads/Temp/Startup/process scans, rule packs, manual quarantine | Available; “No match” is never a safety guarantee |
| Security Operations (AiSOC) | Triage queue, findings, signal health, decision ledger | Rules-only local correlation of CIS FAILs + last operator YARA verdict (AiSOC never starts a scan): deterministic incidents, explainable capped score with breakdown, indicative MITRE ATT&CK mapping (N/A when unmapped), stale/not-run/error signal health, deep links to CIS/YARA/Playbooks, reason-required acknowledge/suppress-7-days in an append-only local ledger, redacted export with SHA-256; EN/VI/zh, About, Ctrl+K, both themes | Available in source; no auto-fix, no cloud, no AI summary, no duplicate scanner; human approval for every decision; CI/Windows verification pending, not Done |
| Secure Erase | NIST SP 800-88 records | Overwrite with verification options and hash-chained records; guided purge/destroy flows | Destructive paths are gated and confirmed |
| Network | Toolbox, monitor, hosts, URL filtering | Adapters (+ settings/copy/ping-gateway/confirmed DHCP renew), Top Talkers by socket count, Connection Map, DNS, Wi-Fi, LAN scan, traceroute, ports, Wake-on-LAN, HOSTS search + enable/disable toggle + diff vs latest backup | Available in source; resets and edits confirm first; per-process bandwidth is not exposed, so talkers/map rank by connection count only |
| Hardware | Inventory, diagnostics, tests | Spec cards, SMART/disk health with free-% donut in each drive card (detail left, pie right, honest `N/A`), keyboard/display/speaker/mic/webcam/mouse tests | Available in source; unavailable sensors stay `N/A`; Windows verification pending |
| Hardware | Processes & Performance | Task-Manager-style grouped Apps/Background/Windows process list (CPU %, memory, total I/O rate, threads, handles; search/sort/group/pause/copy/open location) + live CPU/RAM/Disk/Network/GPU/Power totals reusing the Overview sampler; About EN/VI/zh | Available in source; End task confirms first (default No), critical/own processes refused, PID identity re-verified; per-process GPU/power/network bandwidth honest `N/A` (ETW), network sockets stay in Network Monitor; Windows verification pending |
| Utilities | Files & documents | Cleanup, file compression, hash/duplicates, copy queue, ISO, hex, USB history | Available; originals are never overwritten silently |
| Utilities | PDF Tools (native, no PDF library) | Info/metadata, basic text extraction (not OCR), merge, split, extract/delete/rotate/reorder pages, metadata rewrite, embedded-JPEG extraction, images to PDF; outputs re-opened and page-count verified | Available in source; encrypted and object-stream PDFs refused for page-copy operations; no visual editor/watermark/protect/unlock; Windows verification pending |
| Reports | Audit evidence | Offline HTML report, asset inventory, diagnostic bundle, snapshot diff, redaction, SHA-256 | Available; mapping aid, not ISO certification |
| Cloud | Local readiness only | Readiness checks and payload schemas | ⚪ Not deployed — no server, fleet control or remote push |
| Settings | App configuration | Language, theme, behavior, settings export/import without secrets | Available |
| Theme consistency | Warm Paper / Forest Dark | Whole-project sweep: stale-surface guard, every panel IThemeable, palette semantic colors, no mixed light/dark | Implemented, Windows verification pending |

## 🛡️ Safety by Design

- **Real state first.** Toggle and posture values are read from Windows, not from the
  app's last saved value.
- **No fake success.** Incomplete scans are never reported clean, skipped restore
  points are never reported created, and unavailable sensors stay `N/A`.
- **Confirm destructive work.** Uninstall, secure erase, cleanup, process kill,
  driver removal and policy changes require explicit confirmation, with an undo or
  rollback path wherever the platform allows one.
- **Secrets stay local.** Local configuration, logs, reports, extracted tools and
  credentials stay out of source control. Review
  [Constants.cs](AIO_PC_Doctor/Constants.cs) and owner contact details before sharing
  externally.
- **Remote channels are gated.** Automated release checks, remote changelog and
  catalog retrieval stay disabled until ownership and release integrity are
  confirmed. The bundled catalog remains available offline.
- **Honest partials.** CIS is a probed subset, cloud is readiness-only, and the HTML
  report is an evidence/mapping aid — not ISO certification.

## 🚀 Build & Run

### Requirements

- Windows 10 or 11, 64-bit recommended.
- .NET Framework 4.8.
- Microsoft Edge WebView2 Runtime for the dashboard; the native overview is the
  fallback when it is missing.
- Administrator rights — expect a UAC prompt on launch.

### From source

```powershell
nuget restore .\AIO_PC_Doctor.sln -NonInteractive
msbuild .\AIO_PC_Doctor.sln /t:Rebuild /m /p:Configuration=Release '/p:Platform=Any CPU' /verbosity:minimal
```

CI ([.github/workflows/build.yml](.github/workflows/build.yml)) validates the
dashboard with Node, restores NuGet packages, builds Release, runs
[AIO_PC_Doctor.CoreTests](AIO_PC_Doctor.CoreTests/README.md), packages **one standard
ZIP** via [scripts/package-release.ps1](scripts/package-release.ps1), and verifies the
ZIP contents and SHA-256. `version.txt` is the version source of truth and currently
contains `1.0.0`.

> [!NOTE]
> There is no approved release download yet. A green CI run proves compilation,
> core tests and packaging — it does **not** prove the dashboard renders correctly
> on a real Windows machine. See Known Limitations below.

### Start here for contributors

See [CONTRIBUTING.md](CONTRIBUTING.md) for build, test and pull-request
guidance, and [SECURITY.md](SECURITY.md) for reporting security issues. The
[feature inventory](ui-demo/inventory.md) traces screens to source, while the
[dashboard guide](docs/DASHBOARD.md) and [design system](docs/DESIGN_SYSTEM.md)
cover the WebView2 contract and UI layout rules.

## ⚠️ Known Limitations

| Area | Current limit |
|---|---|
| Release status | Dashboard pilot only; no approved release, download or deployment channel |
| Windows evidence | Revised overview, elevated WebView2, live sensors, navigation, fallback and DPI screenshots still need a fresh Windows run |
| WebView2 | Requires a compatible runtime on the target machine; elevated-host behavior must be verified on real Windows |
| CIS Benchmark | Probed subset with expected-vs-actual detail; not the complete CIS Benchmark |
| Secure Erase | Clear implemented; purge is guided/attested, destroy is a physical/vendor process |
| YARA | A completed “No match” scan is not a guarantee that a computer is safe |
| Cloud | Readiness and design only; no server, fleet management, RBAC, remote control or script push |
| Remote feeds | Update checks, remote changelog and catalog retrieval are gated until ownership and release integrity are confirmed |
| Sensors | Honest `N/A` where Windows exposes no documented interface |
| WMI inventory | Reads go through `WmiSafe` (property-existence check, `SELECT *` fallback when a named property is not exposed, each distinct failure logged once per process); a property a provider does not expose shows honest `N/A` instead of failing the whole section. Windows verification pending |
| Code signing | Pilot builds are unsigned; verify SHA-256 before running any test package |

## 📚 Documentation

[Workspace theme and feature audit](docs/WORKSPACE_THEME_AUDIT.md) tracks all 13 sidebar workspaces, the build #144 follow-up, and pending Windows button checks.

[Workspace background regression](docs/ISSUE_LOG.md#late-workspace-pages) covers Registry Fixes, Settings and App Installer on first open and after switching themes.

**Active handoff** · [Build 119 repair plan and agent checkpoints](docs/BUILD_119_REPAIR.md) — System Tweaks and language fallback.

| Document | Purpose |
|---|---|
| [CONTRIBUTING.md](CONTRIBUTING.md) | Build, test and pull-request guidance |
| [SECURITY.md](SECURITY.md) | Security reporting and supported scope |
| [ui-demo/inventory.md](ui-demo/inventory.md) | 154 entries in 12 groups, traced to source |
| [docs/DASHBOARD.md](docs/DASHBOARD.md) | Dashboard design and validation guide |
| [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) | UI tokens, typography, cards and layout rules |
| [docs/DESIGN_RULES.md](docs/DESIGN_RULES.md) | Locked Overview reference, no-cramming and verification rules |
| [docs/FEATURE_CHECK_TREE.md](docs/FEATURE_CHECK_TREE.md) | Feature check tree by UI hub, with report IDs |
| [docs/FEATURE_PLAN_AISOC_TASKMANAGER.md](docs/FEATURE_PLAN_AISOC_TASKMANAGER.md) | AiSOC Phase 0/1 in source (CI/Windows-unverified) + Task Manager integration plan: grouping after integration, no-duplicate map, phases, task checklist with owner/status/evidence, locked areas, branch workflow (no merge without owner confirm) |
| [ui-demo/about-overview.html](ui-demo/about-overview.html) | Locked About Overview sample: Warm Paper / Forest Slate Dark, EN/VI/简体中文 |
| [CHANGELOG.md](CHANGELOG.md) | Version history |
| [FAQ.md](FAQ.md) | Frequently asked questions |
| [docs/AUTOMATION.md](docs/AUTOMATION.md) | Automation switches and schemas |
| [docs/CONFS.md](docs/CONFS.md) | Configuration reference |
| [docs/FEED.md](docs/FEED.md) | App catalog feed notes |
| [docs/YARA_BEST_PRACTICE.md](docs/YARA_BEST_PRACTICE.md) | YARA architecture, rules and smoke checks |

## 🔧 Maintenance rule

Every feature addition, removal or behavior change updates this README (highlights, feature groups/table, limitations, documentation index) in the same commit. A feature change without a README update is incomplete.

## 🙏 Attribution & License

AIO PC Doctor is an independent source tree with its own project identifiers,
application data and process mutex, developed from the AIO Tools IT Helpdesk line of
work. It is licensed under [GPL-3.0](LICENSE). Bundled components keep their own
licenses: [YARA notice](LICENSES/YARA-COPYING.txt) ·
[7-Zip notice](LICENSES/7ZIP-LGPL-NOTICE.txt) ·
[UniKey notice](LICENSES/UNIKEY-NOTICE.txt).

---

<div align="center">

🩺 **AIO PC Doctor** · Diagnose · Guide · Harden · Recover · Report

</div>

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.

---

**Developed by Peter Nguyen** — [github.com/peternguyenxnk/AIO_PC_Doctor](https://github.com/peternguyenxnk/AIO_PC_Doctor)

If this tool helps you, please consider giving it a ⭐ star on GitHub. Thank you! ^^

New in 1.0.0 wave: Suspicious Ports watchlist, LAN discovery, plain-language glossary, ticket summary, baseline profiles, fleet/CLI/YAML helpers, report history, opt-in update check, official app icons.


## For AI agents — read this first (single entry point)

Precedence when rules seem to overlap, highest first:
1. Owner's latest explicit instruction in the current task.
2. Locked areas (`Done` = locked hard) — never redesign/refactor them.
3. `docs/ISSUE_LOG.md` (past defects, do not repeat) + `docs/DESIGN_RULES.md` (design + complete-audit rule).
4. This README: feature inventory below + Complete Audit Checklist.
5. `docs/FEATURE_CHECK_TREE.md`, `docs/LANGUAGE_AUDIT.md`, other docs.

One rule, one home: audit waves live only in the checklist below; design tokens only in DESIGN_RULES; past defects only in ISSUE_LOG. Do not copy a rule into a second file — link to its home. If two statements conflict, follow the higher-precedence source and fix the lower one in the same commit.

## Complete Feature Inventory (for agents — do not miss)

Status key: Done = in source, Wiring = helper done UI pending,
Planned = recorded not built. Locked areas must not be redesigned.

| Area | Feature | Status |
|---|---|---|
| Home | Overview dashboard | Done, LOCKED |
| Home | Playbooks grouped (Network/Mail/Performance/System/Security/Onboarding) + group filter/search + state-aware toolbar + Quick troubleshooters; catalog EN/VI/zh full (15 playbooks/80 steps) | Done in source, Windows verification pending |
| System | General toggles, System Tweaks, Shell & Fonts | Done |
| System | Apps installer + official icons all catalog, glyph hidden, 32px checkbox image | Wiring, Windows screenshot pending |
| System | Recovery, restore points, history | Done |
| Security | CIS benchmark sort/groups/docs | Done |
| Security | CIS Defender extra batch (cloud, tamper read-only, ASR Office child, SmartScreen, removable BitLocker deny-write; 36-control subset) | Done in source, Windows verification pending |
| Security | Execution Control descriptions | Done |
| Security | YARA, Secure Erase, Suspicious Ports | Done/Wiring |
| Network | Toolbox, DNS presets/benchmark/backup | Done |
| Network | Monitor widgets + latency + Top Talkers (socket count) + Connection Map + adapter actions | Done in source, Windows verification pending |
| Network | URL filtering categories + online update | Done |
| Network | IP blacklist + custom sources | Done |
| Network | LAN discovery, ports, Wake-on-LAN, inventory, new-device alert | Wiring |
| Network | LAN user lookup (isolated WMI, authorized) | Done |
| Network | Wi-Fi, DNS/DoH, IPv6, MTU, loss/jitter, proxy/VPN, firewall audit, cert, time, LAN bandwidth | Wiring |
| Network | Hosts editor + search + enable/disable toggle + diff vs latest backup + backup/restore (backup-bar buttons/tooltips/dialogs EN/VI/zh, refreshed on language switch) | Done in source, Windows verification pending |
| Maintenance | Cleaner, browser cache/history, unlocker, utilities | Wiring |
| Reports | Quick Report v3 pie, full report, developer card, history trend | Wiring |
| Settings | Segmented theme/language EN/VI/zh | Done, LOCKED |
| Settings | Context menu verbs (large toggle cards, EN/VI/zh) + Explorer prefill routing (scan/erase/hash/unlock fill target, restore-point/open/copypath), error popup copy | Wiring, Windows verification pending |
| Settings | Developer footer (attribution, GitHub star, version/build; EN/VI/zh) below About & support | Wiring, Windows verification pending |
| Startup | Gradual heavy panels: YARA / Software License / Hardware shells in ctor, built one per tick after Shown while on Settings; About tab structure eager but AboutPanel deferred to first show of its page (one at a time), About content/CIS-reference and converted translation dictionaries cached per workspace/language, unchanged translation texts skipped, geometry audits defer while a tab is hidden (`state=hidden-deferred`, never counted as clipped), per-phase `ms=` + slowest phase + handles= in app.log | Wiring, Windows verification pending |
| Startup | Cross-thread checks ON (no `CheckForIllegalCrossThreadCalls = false`), UI updates marshalled via `PanelUi.Ui`, async-void guards logged, internal async helpers return Task with logged fire-and-forget, translation strings cached per language (`[Switch]` cache/ms in app.log), MoonList OwnerDrawFixed + bulk SetItems, app-icon loads throttled, main-strip tab selection guarded/logged (`PanelUi.TrySelectTab`, handles= in app.log), shortcut targets late-bound via WScript.Shell (no Shell32 COM reference), P/Invoke aliases carry explicit EntryPoint | Done in source, Windows verification pending |
| Advanced | Ticket summary, baseline profile, fleet, CLI JSON, YAML playbooks, plain-language, new-PC wizard | Wiring |
| Advanced | Opt-in update check | Wiring |
| Security | USB storage + install controls | Wiring |
| Hardware | Driver backup, SMART deep, battery, display/dock | Wiring |
| Maintenance | Startup impact, printer, audio/Bluetooth, energy, fonts | Wiring |
| System | Task Manager companion in Apps & Startup (Details PID/session/user/status/CPU/memory, Users by session, all Services status/start type/PID/log-on with confirmed start/stop/restart, App history since process start; critical targets refused, SRUM history not invented) | Done in source, Windows verification pending |
| Security | Account audit | Wiring |
| Recovery | Backup verification | Wiring |

Agent rule: check this table + docs/FEATURE_CHECK_TREE.md +
docs/ISSUE_LOG.md + docs/LANGUAGE_AUDIT.md before implementing;
update this table in the same commit as any feature change.

## Complete Audit Checklist (for AI agents — follow every wave)

Status: prepared 2026-12-22, awaiting owner go-ahead. No code changed by this section.
Positioning: the working checklist behind the complete-audit principle in `docs/DESIGN_RULES.md`. Nothing is marked fixed from this list alone — every item needs a before/after count, a build, and device evidence where it touches UI.

### How to use

1. Wave 0 first: recount everything on current `main`. External screenshot analysis was directionally right but severity-inflated, and one claim was wrong (CoreTests exists; it just has no test framework). Do not fix from screenshot numbers.
2. One wave per commit. README + `docs/ISSUE_LOG.md` updated in the same commit as any fix.
3. Locked areas stay locked (Overview, About presentation, segmented theme/language header, Quick Report, Disk Health pie). Audit fixes must prove locked areas unchanged.
4. No empty `catch`, no `Thread.Sleep` / `Application.DoEvents` as a freeze fix, no control-per-row in large catalogs, no partial push.

### Wave 0 — Baseline counts (no code change)

- Empty / swallowed `catch` blocks: count + file list
- `async void` methods: count, split event handlers vs non-handlers
- `CheckForIllegalCrossThreadCalls = false` and direct cross-thread UI access sites
- `Thread.Sleep` / `DoEvents` sites
- `Process` / `WebClient` / stream usage without `Dispose`/`using`
- TLS settings: `SecurityProtocol` value, any protocol downgrade
- Dead code: unused telemetry, unreachable branches, stale TODO/FIXME
- Manual JSON string building sites
- i18n: keys missing in VI / zh-Hans, frozen-at-construction strings, tooltips not resolved at display time
- MainForm size: lines, responsibilities, hub count
- Startup phases + handle/GDI count + theme/language switch ms from log

Report format per item: `count before -> target -> files touched -> evidence`.

### Wave 1 — Safety first

- TLS 1.2+ enforced for all outbound calls; no silent downgrade
- `async void` non-handlers converted to `async Task`; handlers wrapped with logged try/catch (2026-12-23: all 6 unguarded + 2 post-await-unguarded in audited UI files guarded/logged; Task A converted MainForm update/fonts/startup helpers, NetworkMonitor subnet scan and Wi-Fi scan to `async Task` with logged fire-and-forget call sites, download/UWP handlers are guarded shells over Task cores; remaining guarded async void in other panels convert only where call sites can observe the Task)
- Cross-thread checks re-enabled; UI updates marshalled via `Invoke`/`BeginInvoke` or synchronization context (2026-12-23: done in source - `= false` removed, `InvokeRequired`-only sites routed through `PanelUi.Ui`; Windows proof pending, see docs/ISSUE_LOG.md)
- Empty catches replaced with logged handling (admin log file only, never passwords)
- `Process`/network objects disposed deterministically

### Wave 2 — Reliability

- Remove `Sleep`/`DoEvents` freeze workarounds; fix the blocking call instead
- Handle budget: virtualize large catalogs, lazy-load heavy panels one at a time, never build all About/heavy panels at once
- Dead telemetry removed or wired honestly (no fake data)
- Manual JSON replaced with a serializer where output is parsed by others
- Registry/service changes keep backup + undo + admin gate

### Wave 3 — Architecture (incremental, last)

- Split MainForm by hub into panels/services, one hub per commit, behavior unchanged (2026-12-23 step 1, source-only: Startup tab UI region moved verbatim to `Forms/MainForm.StartupTab.cs` + csproj entry, MainForm.cs 9,436 -> 8,852 lines; CI + Windows Startup check pending, FEATURE_CHECK_TREE 2.3.3.1. Orphan SubForm/SplashForm/FileUnlockForm kept on disk, intentionally not in csproj - owner decision pending, see docs/ISSUE_LOG.md)
- Helpers hold no UI logic; UI holds no probe/apply logic
- New class names searched against source first (the AppInfo collision rule)
- Every new file registered in csproj in the same commit

### Wave 4 — UX matrix

- Contrast in Warm Paper and Forest Dark on every hub, not only bottom bars
- Scaling 100 / 125 / 150 / 200%, narrow width, longest language (zh/VI) — no crammed or clipped text
- EN -> VI -> zh-Hans -> EN switch per hub; other 17 languages fall back to EN clearly
- Keyboard path + tooltips in EN/VI/zh

### Wave 5 — Tests, CI, evidence

- CoreTests regression per fixed bug (populated-cold pattern for list/handle bugs)
- CI: build + CoreTests + packaging ZIP smoke green on the exact commit
- Device evidence before Done: screenshot + log + scaling % (CI green is not device pass)
- Destructive checks only in VM / with restore point, else marked Blocked

### Definition of done for an audit item

Count went down (or to zero) in a recount, CI green on that commit, locked areas proven unchanged, README/issue log updated same commit, and — for anything user-visible — Peter's Windows screenshot/log confirms it.

**Attribution requirement:** anyone who copies, modifies, or redistributes this software (with or without feature changes) must keep the reference to the original author visible: *Based on AIO_PC_Doctor by Peter Nguyen — https://github.com/peternguyenxnk/AIO_PC_Doctor*. See [NOTICE.md](NOTICE.md).

- Apps catalog: official vendor icons load into the 32px app-card icon slot (replacing the placeholder glyph), with letter fallback offline; checkbox carries no duplicate image.

- Explorer context-menu verbs are prefill-only: `--scan/--erase/--hash/--unlock "<path>"` open the owning page with the target filled in (nothing is scanned, erased, hashed or killed until you press the in-app action, with its existing confirmations); `--restorepoint` opens the restore-point tab without creating one; `--copypath` copies the path; `--open` just opens the app. CIS Defender extra batch (cloud protection, tamper protection read-only status, ASR Office child processes, SmartScreen warn-and-prevent-bypass, removable-drive BitLocker deny-write) is implemented in source as five Medium-risk, individual-confirmation controls in the 36-control CIS subset (descriptive DEF-*/BL-* app IDs, no invented CIS numbering; composite apply captures before-values and rolls back on failed verify; tamper protection is never written). Windows verification pending — see docs/CIS_AUDIT.md.
