<h1 align="center">🩺 AIO PC Doctor</h1>

<p align="center">
  <strong>One Windows support suite for diagnosis, repair guidance, hardening, recovery and reporting.</strong><br>
  A modern WebView2 health dashboard on top of proven native WinForms tools — real machine state,
  clear warnings, and honest <code>N/A</code> instead of invented values.
</p>

<p align="center">
  <a href="https://github.com/peternguyenxnk/AIO_PC_Doctor/actions"><img src="https://img.shields.io/badge/CI-GitHub%20Actions-blue?style=for-the-badge" alt="CI: GitHub Actions"></a>
  <img src="https://img.shields.io/badge/Version-1.0.2%20Pilot-orange?style=for-the-badge" alt="Version 1.0.2 Pilot">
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
  <a href="#-tóm-tắt-tiếng-việt">Tiếng Việt</a>
</p>

> [!WARNING]
> **AIO PC Doctor 1.0.2 is a dashboard pilot, not a release.** The revised WebView2
> overview and the single standard ZIP still need a fresh Windows verification run:
> startup, elevated WebView2 initialization, live data, navigation, native fallback,
> DPI scaling and screenshots. Read [CHECKPOINT.md](CHECKPOINT.md) before changing
> or testing anything. There is no approved public download yet.

---

## ✨ Highlights

| | Capability | What it gives you |
|---|---|---|
| 🩺 | **WebView2 health dashboard** | Live machine-health overview with score detail, CPU/RAM/disk/battery/driver cards and charts. C# collects real Windows data; the dashboard only renders it. Missing sensors stay `N/A`, never invented. |
| 🧭 | **154 entries · 12 groups** | A complete screen and workflow inventory, traced to source in [ui-demo/inventory.md](ui-demo/inventory.md), plus three shared Ctrl+K shortcuts. |
| 🛠️ | **18 guided IT playbooks** | Step-by-step help for lost internet, printer, Outlook, Teams, slow PC, full disk, Windows Update, Wi-Fi, domain, BSOD, suspected malware, VPN/RDP, high CPU/RAM and drivers — read-only checks first, confirmed changes after. |
| 🛡️ | **Hardening & policy** | Windows tweaks read from real state, CIS Benchmark scoring subset, execution control, browser/account posture, BitLocker status and certificate expiry. |
| 🔎 | **YARA & secure erase** | Bundled YARA triage with honest verdicts and manual quarantine; NIST SP 800-88 aligned secure-erase records. A match never auto-deletes a file. |
| 🌐 | **Network & hardware** | DNS, ping, traceroute, ports, Wake-on-LAN, LAN scan, read-only Wi-Fi Optimizer analysis, hosts editing, hardware inventory, SMART/disk health and interactive device tests. |
| ↩️ | **History & recovery** | Change history, tweak undo, restore points and recovery guidance with verification instead of fake success. |
| 📋 | **Reports & audit** | Offline HTML reporting, asset inventory, diagnostic bundle, snapshot diff, redaction and SHA-256 digest for ticket-ready evidence. |
| 🌍 | **Languages** | English, Vietnamese and Simplified Chinese UI work, with documented fallback where a panel is not yet fully localized. |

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
| 4 | 📦 Apps & License | 10 | Winget, installed apps, startup, Autoruns, license status, Portable Apps links |
| 5 | ↩️ Recovery & History | 5 | Undo, restore points, change history |
| 6 | 🛡️ CIS & Policy | 9 | CIS scoring, execution control, browser/account, BitLocker, certificates |
| 7 | 🔎 YARA & Secure Erase | 5 | Malware triage, quarantine, rule packs, secure-erase records |
| 8 | 🌐 Network & Connectivity | 21 | DNS, ping, traceroute, ports, Wake-on-LAN, LAN scan, read-only Wi-Fi Optimizer, hosts, traffic monitor |
| 9 | 💻 Hardware & Drives | 31 | Inventory, diagnostics, device tests, SMART, disk health, drivers |
| 10 | 🧹 Cleanup & Utilities | 21 | Cleanup, locked files, recovery, screenshot, file compression, hash, USB history, copy queue, ISO, hex |
| 11 | 📋 Reports & Audit | 17 | HTML report, asset inventory, alerts, diagnostic bundle, snapshots, local cloud readiness |
| 12 | ⚙️ Settings | 7 | Behavior, appearance, language, updates, settings backup, About |

Plus three shared **Ctrl+K** pages: quick IT tools, machine profile export/import
with dry-run preview, and baseline drift comparison. Full traceability:
[ui-demo/inventory.md](ui-demo/inventory.md).

## 📋 Feature Table

| Area | Feature | Description | Status / Safety |
|---|---|---|---|
| Overview | WebView2 health dashboard | Live score, cards and charts from real Windows data; native fallback; F8 reopens | 🟡 Pilot — Windows verification pending |
| Playbooks | 18 guided incident workflows | Network, printer, Outlook, Teams, performance, update, Wi-Fi, domain, BSOD, malware suspicion, VPN/RDP, drivers | Available in source; guidance, not silent auto-fix |
| Tweaks | Real-state Windows toggles | Privacy, performance, Explorer/UI, security and update switches read from Windows | Available; undo recorded where the platform allows |
| Apps | Winget & software management | Search, upgrade list, confirmed install/upgrade, installed apps, startup, Autoruns | Available; exact package IDs, never silent |
| Recovery | Undo & restore points | Change history, tweak undo, restore-point creation with verification | Available; success only when verified |
| CIS & Policy | CIS subset & execution control | Expected-vs-actual scoring, script/LOLBin blocking, browser/account posture, BitLocker, certificates | Partial by design; not the complete CIS Benchmark |
| YARA | Malware triage | File/folder/Downloads/Temp/Startup/process scans, rule packs, manual quarantine | Available; “No match” is never a safety guarantee |
| Secure Erase | NIST SP 800-88 records | Overwrite with verification options and hash-chained records; guided purge/destroy flows | Destructive paths are gated and confirmed |
| Network | Toolbox, monitor, hosts | Adapters, DNS, Wi-Fi, LAN scan, traceroute, ports, Wake-on-LAN, HOSTS backup/edit | Available; resets and edits confirm first |
| Hardware | Inventory, diagnostics, tests | Spec cards, SMART/disk health, keyboard/display/speaker/mic/webcam/mouse tests | Available; unavailable sensors stay `N/A` |
| Utilities | Files & documents | Cleanup, file compression, hash/duplicates, copy queue, ISO, hex, USB history | Available; originals are never overwritten silently |
| Reports | Audit evidence | Offline HTML report, asset inventory, diagnostic bundle, snapshot diff, redaction, SHA-256 | Available; mapping aid, not ISO certification |
| Cloud | Local readiness only | Readiness checks and payload schemas | ⚪ Not deployed — no server, fleet control or remote push |
| Settings | App configuration | Language, theme, behavior, settings export/import without secrets | Available |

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
contains `1.0.2`.

> [!NOTE]
> There is no approved release download yet. A green CI run proves compilation,
> core tests and packaging — it does **not** prove the dashboard renders correctly
> on a real Windows machine. That evidence gate is tracked in
> [CHECKPOINT.md](CHECKPOINT.md).

### Start here for contributors

1. Read [CHECKPOINT.md](CHECKPOINT.md) and record the unit you own.
2. Open [AIO_PC_Doctor.sln](AIO_PC_Doctor.sln), or the offline
   [ui-demo/index.html](ui-demo/index.html) for a visual reference.
3. Trace any screen to source with [ui-demo/inventory.md](ui-demo/inventory.md).
4. Follow the [dashboard guide](docs/DASHBOARD.md) and
   [design system](docs/DESIGN_SYSTEM.md) — no clipped or overlapped text at
   DPI 100/125/150%, in any supported language.
5. At handoff, update [CHECKPOINT.md](CHECKPOINT.md) and
   [CHANGELOG.md](CHANGELOG.md), preserving failures and unrun checks.

### Work ownership

| Area | Entry points | Coordination |
|---|---|---|
| Host & data | [Bridge](AIO_PC_Doctor/Forms/DoctorDashboard.cs), [Overview](AIO_PC_Doctor/Controls/OverviewPanel.cs), [score](AIO_PC_Doctor/OverviewHealthHelper.cs), [live sampler](AIO_PC_Doctor/SystemDashboardHelper.cs) | Collection stays in C#. Agree units, nulls and field names before editing the renderer. |
| UI | [Preview notes](ui-demo/README.md), [shared template](ui-demo/dashboard.js), [live adapter](ui-demo/live.js), [styles](ui-demo/styles.css), [native theme](docs/DESIGN_SYSTEM.md) | Fixture code stays outside the embedded document. One editor per shared file. |
| Navigation | [Main window](AIO_PC_Doctor/Forms/MainForm.cs), [workspace routing](AIO_PC_Doctor/Forms/MainForm.ModernTabs.cs) | Reuse native feature gates and handlers. Check every changed route on Windows. |
| Build & test | [Project](AIO_PC_Doctor/AIO_PC_Doctor.csproj), [core tests](AIO_PC_Doctor.CoreTests/README.md), [fixture tests](scripts/dashboard-test.cjs), [workflow](.github/workflows/build.yml), [packaging](scripts/package-release.ps1) | One integration owner for project files, version and artifacts. Never publish from a review task. |
| Operations | [FAQ](FAQ.md), [configuration](docs/CONFS.md), [automation](docs/AUTOMATION.md), [app catalog](docs/FEED.md), [bundled tools](tools/README.md), [rules](rules/README.md), [YARA guidance](docs/YARA_BEST_PRACTICE.md) | Inherited references need compatibility checks before operational use. |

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
| Code signing | Pilot builds are unsigned; verify SHA-256 before running any test package |

## 📚 Documentation

| Document | Purpose |
|---|---|
| [CHECKPOINT.md](CHECKPOINT.md) | Pilot status, evidence gaps and handoff rules — read first |
| [ui-demo/inventory.md](ui-demo/inventory.md) | 154 entries in 12 groups, traced to source |
| [docs/DASHBOARD.md](docs/DASHBOARD.md) | Dashboard design and validation guide |
| [docs/DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) | UI tokens, typography, cards and layout rules |
| [CHANGELOG.md](CHANGELOG.md) | Version history |
| [FAQ.md](FAQ.md) | Frequently asked questions |
| [docs/AUTOMATION.md](docs/AUTOMATION.md) | Automation switches and schemas |
| [docs/CONFS.md](docs/CONFS.md) | Configuration reference |
| [docs/FEED.md](docs/FEED.md) | App catalog feed notes |
| [docs/YARA_BEST_PRACTICE.md](docs/YARA_BEST_PRACTICE.md) | YARA architecture, rules and smoke checks |

## 🙏 Attribution & License

AIO PC Doctor is an independent source tree with its own project identifiers,
application data and process mutex, developed from the AIO Tools IT Helpdesk line of
work. It is licensed under [GPL-3.0](LICENSE). Bundled components keep their own
licenses: [YARA notice](LICENSES/YARA-COPYING.txt) ·
[7-Zip notice](LICENSES/7ZIP-LGPL-NOTICE.txt) ·
[UniKey notice](LICENSES/UNIKEY-NOTICE.txt).

---

## 🇻🇳 Tóm tắt tiếng Việt

**AIO PC Doctor 1.0.2** là bộ công cụ hỗ trợ Windows với **bảng tổng quan WebView2**
hiện đại nằm trên các công cụ WinForms gốc: chẩn đoán sức khỏe máy, 18 kịch bản xử lý
sự cố, tinh chỉnh Windows, quản lý phần mềm, CIS, YARA, mạng, phần cứng, dọn dẹp,
khôi phục và báo cáo kiểm toán.

- **154 mục nghiệp vụ trong 12 nhóm**, cộng 3 trang Ctrl+K, truy vết tới mã nguồn
  trong [ui-demo/inventory.md](ui-demo/inventory.md).
- Dữ liệu do C# đọc thật từ Windows; thiếu cảm biến thì ghi `N/A`, không bịa số.
  Điểm sức khỏe và phần trừ điểm minh bạch.
- Thao tác nguy hiểm có cảnh báo, xác nhận và đường hoàn tác khi nền tảng cho phép.
- **Trạng thái hiện tại: bản thử dashboard, chờ kiểm chứng trên Windows, chưa phát
  hành.** CI xanh chỉ chứng minh biên dịch, kiểm tra lõi và đóng gói một ZIP; chưa
  chứng minh giao diện thật. Đọc [CHECKPOINT.md](CHECKPOINT.md) trước khi làm việc.

<div align="center">

🩺 **AIO PC Doctor** · Diagnose · Guide · Harden · Recover · Report

</div>
