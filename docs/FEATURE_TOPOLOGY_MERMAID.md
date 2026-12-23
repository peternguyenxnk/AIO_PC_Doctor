# Feature Topology — Full Tree (Mermaid) · AIO_PC_Doctor

> **Positioning:** the visual map of **every** feature group after the Task
> Manager supplement and the proposed AiSOC integration — old features, new
> Task Manager panels, and AiSOC phases 0–5 in one tree. Companion to
> [FEATURE_PLAN_AISOC_TASKMANAGER.md](FEATURE_PLAN_AISOC_TASKMANAGER.md)
> (decisions, tasks, evidence) and
> [FEATURE_CHECK_TREE.md](FEATURE_CHECK_TREE.md) (Pass/Fail/Blocked proof).
> This file is a map, not a status claim.
>
> **Honest status (2026-12-23):** groups 1–12 are in source (several
> Windows-verification-pending, see table in §5); the two Task Manager panels
> are in source on branch `feat/task-manager`, **CI/Windows-unverified**;
> AiSOC (group 13) is **proposed, not built, scope not yet approved**.
> Nothing here is `Done` without CI + Windows evidence and Peter's confirm.
> Entry counts (12 groups · 154 entries) predate the Task Manager panels and
> must be recounted before being quoted again.

## Highlights

| # | Point | Meaning |
|---|---|---|
| 1 | **13 groups after integration** | Existing 12 keep name/order; Task Manager panels slot into groups 4 and 9; AiSOC is new group 13, after CIS & Policy in navigation. |
| 2 | **One home per feature** | Every signal has a single owning panel. AiSOC consumes and deep-links; it never re-implements a scanner, probe, or process list. |
| 3 | **Rules first, AI second** | AiSOC correlation is deterministic and explainable; any local-LLM summary is Phase 4, optional, off by default, no cloud. |
| 4 | **No auto-remediation** | Kill / quarantine / registry / service / firewall actions stay in their owning panel with existing confirmation + undo. |
| 5 | **Locked stays locked** | Overview, About presentation, segmented header theme/language, and anything Peter marks `Done` are untouched by this topology. |
| 6 | **Branch workflow** | Edits push to a branch, Peter downloads/tests from the branch link, merge to `main` only after his explicit confirm. |

---

## 1 · Full feature tree (mindmap)

Legend: 🔒 locked · 🆕 Task Manager addition (in source, unverified) ·
🔮 AiSOC proposed (not built) · everything else = existing feature.

```mermaid
mindmap
  root((AIO_PC_Doctor))
    1 Overview 🔒
      WebView2 health dashboard
      Health score
      Quick actions
    2 IT Playbooks
      15 guided playbooks EN VI zh
        Network
        Mail
        Performance
        System
        Security
        Onboarding
      3 quick troubleshooters
      Manual checklist no auto-fix
      Search and filter
      AiSOC entry points 🔮 link only
    3 Windows Tweaks
      General toggles
      Advanced toggles
      Registry Fixes
      Integrator
      Context menu
      Environment variables
      Shell and Fonts
    4 Apps Startup and Task Manager
      Winget install and upgrade
      Installed apps official icons
      Startup Apps with impact
      Autoruns-lite
      License
      Portable Apps
      TaskManagerPanel 🆕
        Details PID session user status
        Users by session
        Services status start PID account
        App history since process start
    5 Recovery and History
      Undo
      Restore points
      Change history
      Scan history
      Backup verification
    6 CIS and Policy
      CIS subset 36 controls
        Defender batch
        ASR and SmartScreen
        Tamper read-only guidance
      Execution Control
      Browser and account posture
      BitLocker
      Certificates
    7 YARA and Secure Erase
      YARA triage
      Manual quarantine
      Rule packs
      NIST SP 800-88 secure erase records
    8 Network and Connectivity
      DNS tools
      Ping and traceroute
      Ports and Suspicious Ports
      Wake-on-LAN
      LAN scan and discovery
      Wi-Fi Optimizer read-only
      Hosts editor
      URL filter
      IP blacklist
      Network Monitor
        Top Talkers by socket count
        Connection Map
    9 Hardware and Drives
      Inventory
      SMART and disk health donut
      Drivers
      Device tests
      Diagnostics commands
      ProcessPerformancePanel 🆕
        Grouped Apps Background Windows
        CPU RAM I/O threads handles
        Totals CPU RAM Disk Network GPU Power
        End task with confirm and refusal rules
    10 Cleanup and Utilities
      Cleaner
      Browser cleanup
      File unlocker and recovery
      Hash and duplicates
      Copy queue
      ISO tools
      Hex viewer
      USB history
      Screenshot
    11 Reports and Audit
      Offline HTML report
      Quick Report 🔒 sample
      Asset inventory
      Diagnostic bundle
      Snapshot diff
      Baseline profile
      Ticket summary
      Redaction and SHA-256
      Local cloud readiness only
      AiSOC incident export 🔮
    12 Settings
      Theme and language header 🔒
      Behavior
      Updates opt-in check
      Settings backup
      Explorer context-menu verbs prefill-only
      About 🔒 presentation
      Developer footer and attribution
      AiSOC settings 🔮 retention and local LLM off by default
    13 Security Operations AiSOC 🔮
      Phase 0 signal contract
      Phase 1 correlation and triage queue
      Phase 2 guided response
      Phase 3 baseline and drift
      Phase 4 optional local AI summary
      Phase 5 hardening and release readiness
    Cross-cutting
      Ctrl+K palette EN VI zh
      Hero pills
      Warm Paper and Forest Dark themes
      EN VI Simplified Chinese full UI
      17 languages fall back to English
      Admin log file only
      Gradual heavy-panel loading
      Translation cache
      Fleet CLI YAML helpers wiring
      Plain-language glossary
      New-PC wizard wiring
```

---

## 2 · Signal topology — who produces, who consumes

AiSOC sits **above** the owning panels: findings flow up, deep links flow
back down, actions execute only in the owning panel after confirmation.

```mermaid
flowchart LR
    subgraph Owners["Owning panels — single home per signal"]
        Y["7 · YARA verdicts"]
        C["6 · CIS 36 controls"]
        E["6 · Execution Control"]
        N["8 · Ports · hosts · URL/IP block"]
        P["4+9 · Processes · services · startup"]
        H["9 · SMART · drivers · hardware"]
        R["5+11 · History · snapshots · baseline"]
    end
    Y --> F["Finding contract 🔮 Phase 0<br/>severity · evidence · timestamp · deep link"]
    C --> F
    E --> F
    N --> F
    P --> F
    H --> F
    R --> F
    F --> S["13 · AiSOC correlation 🔮 Phase 1<br/>explainable score · timeline · signal health"]
    S --> T["Triage queue<br/>severity · owner · next step"]
    T -->|"deep link, confirm in owning panel"| Owners
    T -->|"open manual checklist"| PB["2 · IT Playbooks"]
    T -->|"redacted export, SHA-256"| REP["11 · Reports and Audit"]
    S -.->|"Phase 4, optional, off by default"| LLM["Local LLM summary<br/>no cloud · no secrets · cannot act"]
```

### No-duplicate map

| Signal | Owning feature (single home) | AiSOC use |
|---|---|---|
| Malware verdicts | 7 · YARA & Secure Erase | Incident evidence; link to manual quarantine |
| Hardening gaps | 6 · CIS & Policy (36 controls) | Posture findings; link to CIS apply/restore |
| Script/LOLBin posture | 6 · Execution Control | Finding; link to policy page |
| Listening/suspicious ports | 8 · Suspicious Ports / Network Monitor | Finding; link to process/socket view |
| Hosts / URL / IP blocking | 8 · Hosts, URL filter, IP blacklist | Finding; link to editor/source page |
| Process anomalies | 9 · ProcessPerformance + 4 · TaskManagerPanel | Evidence (PID/session/user); kill stays there |
| Startup/Autoruns changes | 4 · Startup Apps / Autoruns-lite | Persistence finding; link there |
| Account/browser posture | 6 · Browser/Account | Finding; link to posture page |
| Disk/SMART/driver health | 9 · Hardware & Drives | Reliability finding, labelled non-security |
| Change history / snapshots | 5 · Recovery & History, 11 · Reports | Timeline context; baseline drift |
| Guided response | 2 · IT Playbooks | "Open playbook" next step; manual checklist |

Rule: if an AiSOC feature needs data no panel produces, the probe is built in
the owning panel (or a shared helper) first; AiSOC holds
correlation/presentation only.

---

## 3 · Task Manager placement (what was added, where, honest limits)

```mermaid
flowchart TB
    TM["Windows Task Manager parity goal"]
    TM --> PP["ProcessPerformancePanel 🆕<br/>Group 9 · Hardware and Disk"]
    TM --> TMP["TaskManagerPanel 🆕<br/>Group 4 · Apps and Startup"]
    PP --> PP1["Processes grouped Apps / Background / Windows<br/>CPU % · RAM · total I/O · threads · handles"]
    PP --> PP2["Live totals CPU · RAM · Disk · Network · GPU · Power<br/>reuses Overview sampler"]
    PP --> PP3["Search · sort · group · pause · copy · open location"]
    PP --> PP4["End task: confirm first<br/>critical / own PID / PID-reuse refused"]
    PP -.-> PP5["Per-process GPU / power / network = honest N/A (ETW)"]
    TMP --> T1["Details: PID · session · user · status · CPU · memory · threads"]
    TMP --> T2["Users by session"]
    TMP --> T3["Services: status · start type · PID · log-on<br/>start/stop/restart with confirm and refusal rules"]
    TMP --> T4["App history since process start<br/>Windows SRUM not exposed, never invented"]
    TMP -.-> T5["Stays elsewhere: startup impact in Startup Apps<br/>start-type editing in Autoruns-lite<br/>no sign-out/disconnect, no priority/affinity"]
```

Open owner decision: keep both panels (recommended — mirrors Task Manager
Processes/Performance vs Details/Users/Services) or merge. No third process
list either way.

---

## 4 · AiSOC phase roadmap (each phase independently shippable)

```mermaid
flowchart LR
    D["Owner decisions<br/>name · placement · AI scope"] --> P0["Phase 0<br/>Signal contract<br/>no UI"]
    P0 --> P1["Phase 1<br/>Correlation + triage queue<br/>rules only"]
    P1 --> P2["Phase 2<br/>Guided response<br/>suppression audit"]
    P2 --> P3["Phase 3<br/>Baseline and drift<br/>opt-in re-check"]
    P3 --> P4["Phase 4 🔮 conditional<br/>Optional local AI summary<br/>off by default"]
    P4 --> P5["Phase 5<br/>Hardening + export<br/>release readiness"]
    P1 -.-> G["Gate every phase:<br/>HTML sample approved · CI green<br/>Windows screenshots · no Done without evidence"]
    P2 -.-> G
    P3 -.-> G
    P5 -.-> G
```

| Phase | Delivers | Exit evidence |
|---|---|---|
| 0 | `Finding` contract (id, source, severity, EN/VI/zh keys, evidence, deep link, staleness); emit-capability inventory; redaction reuse | Contract + CoreTests green in CI |
| 1 | Incident list by correlation rule, explainable score, signal-health strip (ran/stale/`N/A`, never fake green), timeline | Sample-approved UI, CI green, Windows screenshots |
| 2 | Next steps: open Playbook, prefill owning panel, restore-point prompt, outcome recorded; suppression with reason + expiry, audit-visible | VM/restore-point evidence or honestly `BLOCKED` |
| 3 | "What changed since baseline" security view; opt-in scheduled local re-check, no network calls | Drift report matches manual panel check |
| 4 | Optional local-LLM summary of redacted on-screen findings; cannot change severity or trigger actions | Redaction tests + Peter review EN/VI, zh judged honestly |
| 5 | Perf/handle audit, language/theme/DPI matrix, incident export, docs pass | Check-tree AiSOC section evidenced or `BLOCKED` |

Explicitly out of scope until Peter re-opens: cloud/fleet SOC, remote agents,
auto-remediation, ETW per-process network/GPU attribution, SRUM App History,
service start-type editing in TaskManagerPanel, sign-out/disconnect. The full
upstream AiSOC stack (microservices, Kafka, polyglot databases, vendor
connectors) is **not** embedded; only the local-first ideas above are adopted.

---

## 5 · Status by group (honest, 2026-12-23)

Status key: `in source` ≠ verified. `Done` requires CI + Windows evidence +
Peter's `<path>: Done`.

| # | Group | Change in this programme | Status |
|---:|---|---|---|
| 1 | Overview 🔒 | None (deep-link card only if Peter unlocks) | Pilot, locked, Windows verification pending |
| 2 | IT Playbooks | AiSOC entry points later, link don't copy | In source, Windows verification pending |
| 3 | Windows Tweaks | None; AiSOC reads posture, never toggles | Available; Shell & Fonts handle/DPI retest open |
| 4 | Apps, Startup & Task Manager | + `TaskManagerPanel` 🆕 (label decision for Peter) | In source on `feat/task-manager`, CI/Windows-unverified |
| 5 | Recovery & History | AiSOC references restore points/history | Available |
| 6 | CIS & Policy | None to probes/apply; feeds AiSOC signals | Partial by design; Defender batch verification pending |
| 7 | YARA & Secure Erase | None to scan/quarantine; feeds verdicts | Available; destructive paths VM-only |
| 8 | Network & Connectivity | None; ports/hosts/URL/IP feed AiSOC | In source; per-process bandwidth never invented |
| 9 | Hardware & Drives | + `ProcessPerformancePanel` 🆕 | In source on `feat/task-manager`, CI/Windows-unverified |
| 10 | Cleanup & Utilities | None | Available/wiring |
| 11 | Reports & Audit | + AiSOC incident export later, same engine | Available; cloud readiness only, not deployed |
| 12 | Settings 🔒 header | + AiSOC settings only when a phase needs them | Available; header locked |
| 13 | Security Operations (AiSOC) 🔮 | New group after CIS & Policy (fallback: page inside group 6) | Proposed, not built, decisions open |

Navigation work that must land with group 13: sidebar entry, hero pill,
Ctrl+K entries + keywords EN/VI/zh, About content section (locked
presentation reused), check-tree IDs, inventory recount, README update in the
same commit.

---

## 6 · Verification gates (every wave)

```mermaid
flowchart LR
    A["Edit on branch"] --> B["Static audit sweep<br/>empty catch · async void · cross-thread<br/>dispose · TODO · locked unchanged"]
    B --> C["README + ISSUE_LOG + check tree<br/>same commit as code"]
    C --> D["Push branch<br/>give Peter branch link"]
    D --> E["CI green on exact commit<br/>build/tests/packaging only"]
    E --> F["Peter Windows test<br/>both themes · EN/VI/zh<br/>narrow + 200% DPI · build stamp"]
    F -->|"Pass + Peter confirm"| G["Merge to main"]
    F -->|"Fail / Blocked"| A
    G --> H["Done / locked<br/>only on Peter's word"]
```

---

## 7 · Locked areas (unchanged by this topology)

- Overview dashboard/tab (design reference) and About Overview sample (1.1.5).
- About presentation for all groups (new About *content* allowed; template not).
- Segmented header theme/language (Warm Paper / Forest Dark + EN/VI/简体中文),
  theme/language plan (check-tree 6.1.1).
- Quick Report sample, Network Monitor widgets sample, Disk Health pie layout,
  developer info/attribution.
- Anything Peter marks `Done`, including the Task Manager panels if/when
  they pass verification.

Standing rules binding every phase: EN/VI/zh together or not done; no
cramming/clipping (wrap/scroll, measured toolbars, narrow + longest
language); no control-per-row in large lists; honest `N/A`, no fake success;
confirm destructive work with undo/rollback where the platform allows; verify
identifiers against source/official docs; every new file in csproj in the
same commit; issues logged in `docs/ISSUE_LOG.md`; orphan
`SubForm`/`SplashForm`/`FileUnlockForm` stay on disk, excluded from build,
not re-added as-is.

---

> Documentation standard: clear positioning · honest status · highlights ·
> Mermaid architecture — see
> [docs/DOCUMENTATION_STANDARD.md](DOCUMENTATION_STANDARD.md). Plan and tasks:
> [FEATURE_PLAN_AISOC_TASKMANAGER.md](FEATURE_PLAN_AISOC_TASKMANAGER.md).
