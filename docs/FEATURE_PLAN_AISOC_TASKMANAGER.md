# Feature Plan — AiSOC + Task Manager Integration · AIO_PC_Doctor

> **Positioning:** the single integration plan for (a) the Task Manager additions
> already in source on 2026-12-23 and (b) a proposed **AiSOC** layer, mapped
> against **every existing feature group** so nothing is duplicated, dropped, or
> silently re-scoped. It serves Peter (owner decisions + Windows evidence) and
> any agent picking up the next wave. It is a plan, not a feature: no AiSOC code
> exists yet, and nothing in this document is `Done`.
>
> **Honest status (2026-12-23, local only):** Task Manager panels are in source,
> **CI/Windows-unverified**. AiSOC Phase 0 (signal contract, CIS/YARA adapters,
> ledger, redacted export) and Phase 1 (14th workspace hub, triage queue,
> explainable score, indicative MITRE, deep links, human-approved
> acknowledge/suppress) are **in source, CI/Windows-unverified, not Done**;
> Phases 2-5 remain proposed. No auto-fix, cloud or duplicate scanner. The 12-group / 154-entry inventory in `README.md` predates the two
> Task Manager panels, so entry counts must be recounted before they are quoted
> again. Green CI, when it comes, proves build/tests/packaging only — never
> runtime behaviour.

## Highlights

| # | Decision / capability | What it means |
|---|---|---|
| 1 | **AiSOC = AI Security Operations Center, local-first** | A correlation + triage layer over signals the app already collects. It does **not** re-implement YARA, CIS, ports, hosts, or reports — it links to them. |
| 2 | **Rules first, AI second** | Deterministic, explainable scoring with evidence links ships first. Any LLM summary is optional, off by default, local-only, and never invents a verdict. |
| 3 | **Two Task Manager panels, one job each** | `ProcessPerformancePanel` (Hardware hub: grouped processes + live totals) and `TaskManagerPanel` (Apps & Startup: Details / Users / Services / App history). No third process list. |
| 4 | **No auto-remediation** | AiSOC recommends and deep-links; every destructive or policy action keeps its existing confirmation, undo, and owner gate. |
| 5 | **Branch workflow, no merge without Peter** | Work lands on a branch, Peter downloads/tests, merge only after his explicit confirm. This plan itself is not pushed. |

```mermaid
flowchart LR
    subgraph Existing["Existing signals — do not duplicate"]
        Y["YARA triage"]
        C["CIS subset · 36 controls"]
        N["Network: ports · hosts · URL/IP block"]
        P["Processes: ProcessPerformance + TaskManager"]
        H["Hardware · SMART · drivers"]
        R["Reports · snapshots · history"]
    end
    Existing --> S["AiSOC correlation<br/>score · timeline · evidence links"]
    S --> T["Triage queue<br/>severity · owner · next step"]
    T -->|"deep link, confirm in owning panel"| Existing
    T --> R
```

---

## 1 · Definitions and naming (owner decision required)

### 1.1 AiSOC

**Proposed definition:** *AiSOC (AI Security Operations Center)* is the
security-operations view of AIO_PC_Doctor: it collects the security-relevant
findings the app already produces, correlates them into incidents on one
timeline, ranks them with an explainable score, and guides the operator to the
owning panel to act. "AI" is earned in stages (Section 5): first deterministic
correlation, then — only if Peter approves — an optional local-model summary of
evidence the app already gathered.

What AiSOC is **not**:

- Not a SIEM, not a fleet/cloud console, not remote control. Cloud stays
  readiness-only (`README.md` Known Limitations) until Peter decides otherwise.
- Not a second scanner. No new YARA engine, port scanner, CIS probe, or process
  list inside AiSOC.
- Not an auto-fixer. No kill, quarantine, registry, service, or firewall action
  executes from AiSOC without the owning panel's existing confirmation flow.
- Not a verdict machine. "No findings" is never rendered as "this PC is safe",
  matching the existing YARA honesty rule.

**Open naming/scope questions for Peter** (block Phase 1 UI, not Phase 0):

1. Name: `AiSOC` vs `AI SOC` vs a plain-language label (e.g. "Security Center")
   with AiSOC as the subtitle? EN/VI/zh labels needed for whichever wins.
2. Placement: new top-level group (Section 3, recommended) vs a page inside
   CIS & Policy.
3. AI scope: rules-only forever, optional local LLM (e.g. LM Studio endpoint),
   or optional cloud model? Default in this plan: **rules-only, local LLM
   optional and off by default, no cloud, no secrets/PII in any prompt**.

### 1.2 Task Manager additions (already in source, 2026-12-23)

| Panel | Home | Covers | Explicitly stays elsewhere |
|---|---|---|---|
| `Controls/ProcessPerformancePanel.cs` + `ProcessPerformanceHelper.cs` | Diagnostics → Hardware & Disk (`processPerformanceTab`) | Grouped Apps/Background/Windows processes (CPU %, memory, total I/O rate, threads, handles; search/sort/group/pause/copy/open location); live CPU/RAM/Disk/Network/GPU/Power totals reusing the Overview sampler | Per-process GPU/power/network bandwidth = honest `N/A` (ETW); sockets in Network Monitor; startup impact in Startup Apps |
| `Controls/TaskManagerPanel.cs` | Apps & Startup, beside Installed Apps / Startup Apps / Autoruns-lite | Details (PID, session, token user, status, CPU %, memory, threads), Users (by session), Services (all services: status/start type/PID/log-on), App history (per-app CPU/memory **since process start**) | Windows SRUM App History is not exposed and never invented; service start-type editing stays in Autoruns-lite; no sign-out/disconnect, no priority/affinity |

Shared safety contract (both panels, already implemented in source): End task
and service start/stop/restart confirm first; critical processes/services and
the app's own PID are refused; PID identity (name + start time) is re-verified
before kill; failures are reported, never faked. Detail and proof list:
`docs/ISSUE_LOG.md` 2026-12-23 entries; check-tree item `4.2.5`.

**Owner decision still open** (from the ISSUE_LOG overlap note): keep both
panels (recommended — mirrors Task Manager Processes/Performance vs
Details/Users/Services) or merge. Do not add a third process list either way.

---

## 2 · Inventory of current hubs (before integration)

Three different counts exist in the docs; they measure different things and
must not be conflated:

| Layer | Source | Count |
|---|---|---|
| Sidebar workspaces | `docs/WORKSPACE_THEME_AUDIT.md` | 13 workspaces |
| Feature groups / entries | `README.md`, `ui-demo/inventory.md` | 12 groups · 154 entries + 3 Ctrl+K pages (**recount owed** after Task Manager panels) |
| Owner check tree | `docs/FEATURE_CHECK_TREE.md` | 6 hubs (Home, System & Apps, Security & Compliance, Diagnostics, Maintenance & Reports, App Settings) |

Current feature groups (README inventory, status honest as of 2026-12-23):

| # | Group | Entries* | Covers | Status |
|---:|---|---:|---|---|
| 1 | Overview | 1 | WebView2 health dashboard, score, quick actions | Pilot, **LOCKED**, Windows verification pending |
| 2 | IT Playbooks | 18 | 15 guided playbooks + 3 quick troubleshooters, manual checklist, EN/VI/zh catalog | In source, Windows verification pending |
| 3 | Windows Tweaks | 9 | General/Advanced toggles, Registry Fixes, Integrator, context menu, environment, Shell & Fonts | Available; Shell & Fonts handle/DPI retest open |
| 4 | Apps & License | 10 | Winget, installed apps + official icons, startup, Autoruns-lite, license, Portable Apps | Available; icon glyph-gone screenshot pending |
| 5 | Recovery & History | 5 | Undo, restore points, change/scan history, backup verification | Available |
| 6 | CIS & Policy | 9 | CIS subset (36 controls incl. Defender batch), Execution Control, browser/account, BitLocker, certificates | Partial by design; Defender batch Windows verification pending |
| 7 | YARA & Secure Erase | 5 | YARA triage + manual quarantine, rule packs, NIST SP 800-88 secure-erase records | Available; destructive paths VM-only |
| 8 | Network & Connectivity | 21 | DNS, ping/traceroute, ports + Suspicious Ports, Wake-on-LAN, LAN scan/discovery, Wi-Fi Optimizer (read-only), hosts, URL filter, IP blacklist, Network Monitor (Top Talkers by socket count, Connection Map) | In source; per-process bandwidth not exposed, never invented |
| 9 | Hardware & Drives | 31 | Inventory, SMART/disk health (free-% donut, honest `N/A`), drivers, device tests, diagnostics commands | In source, Windows verification pending |
| 10 | Cleanup & Utilities | 21 | Cleaner, browser cleanup, file unlocker/recovery, hash/duplicates, copy queue, ISO, hex, USB history, screenshot | Available/wiring |
| 11 | Reports & Audit | 17 | Offline HTML report, Quick Report, asset inventory, diagnostic bundle, snapshot diff, baseline profile, ticket summary, redaction, SHA-256, local cloud readiness | Available; cloud not deployed |
| 12 | Settings | 7 | Theme/language (segmented header), behavior, updates (opt-in check), settings backup, Explorer context-menu verbs, About, developer footer | Available; header **LOCKED** |

\* Entry counts are the pre-Task-Manager README figures. Cross-cutting, already
in source: Ctrl+K palette (EN/VI/zh), hero pills, Warm Paper / Forest Dark,
EN/VI/Simplified Chinese full UI (17 further languages fall back to English),
admin log (file only), gradual heavy-panel loading, translation cache,
cross-thread checks on, Explorer verbs prefill-only, fleet/CLI/YAML helpers
(wiring), plain-language glossary, new-PC wizard (wiring).

---

## 3 · Grouping after integration (all features, old + new)

**Recommendation:** keep the existing 12 groups untouched in name and order,
slot the two Task Manager panels into their existing homes (already done in
source), and add AiSOC as **group 13, Security Operations (AiSOC)**, placed
after CIS & Policy in navigation order. Rationale: AiSOC correlates across
groups 6/7/8/9/11, so burying it inside one of them misstates its scope; a new
group also keeps locked Overview/About/header untouched. If Peter prefers no
new group, fallback is a page inside group 6 renamed "CIS, Policy & AiSOC" —
same features, worse discoverability.

| # | Group after integration | Change |
|---:|---|---|
| 1 | Overview | None. **LOCKED.** AiSOC may add a deep-link card only if Peter unlocks that scope in writing; default: no change. |
| 2 | IT Playbooks | Add AiSOC-linked playbook entry points (suspected malware, high CPU/RAM already exist — link, don't copy). Manual checklist rule unchanged. |
| 3 | Windows Tweaks | None. AiSOC reads posture results; it never toggles. |
| 4 | Apps & License → **Apps, Startup & Task Manager** (label decision for Peter) | + `TaskManagerPanel` (Details/Users/Services/App history). Startup impact stays on Startup Apps. |
| 5 | Recovery & History | AiSOC incidents reference restore points/history; no new recovery mechanism. |
| 6 | CIS & Policy | None to probes/apply. AiSOC consumes CIS results as signals. |
| 7 | YARA & Secure Erase | None to scanning/quarantine. AiSOC consumes verdicts; quarantine stays manual here. |
| 8 | Network & Connectivity | None. Suspicious Ports / IP blacklist / hosts / URL filter feed AiSOC signals. |
| 9 | Hardware & Drives | + `ProcessPerformancePanel` (Processes & Performance). Totals reuse Overview sampler. |
| 10 | Cleanup & Utilities | None. |
| 11 | Reports & Audit | + AiSOC incident export into existing HTML report/bundle (redacted, SHA-256). No second report engine. |
| 12 | Settings | + AiSOC settings only when a phase needs them (retention, optional local-LLM endpoint off by default). Header theme/language **LOCKED**. |
| 13 | **Security Operations (AiSOC)** — new | Incident timeline, triage queue, correlation score with evidence links, signal health (which sources ran / stale / `N/A`), deep links to owning panels. No scanner, no auto-fix. |

Navigation consequences to implement with the group: sidebar entry, hero pill,
Ctrl+K entries + keywords EN/VI/zh, About section (locked About *presentation*
reused, new content only), feature-check-tree hub/IDs, `ui-demo/inventory.md`
recount, README groups/table/highlights in the same commit.

### 3.1 No-duplicate map (AiSOC consumes, never re-implements)

| Signal | Owning feature (single home) | AiSOC use |
|---|---|---|
| Malware verdicts | YARA & Secure Erase | Incident evidence; link to quarantine |
| Hardening gaps | CIS & Policy (36-control subset) | Posture findings; link to CIS apply/restore |
| Script/LOLBin posture | Execution Control | Finding; link to policy page |
| Listening/suspicious ports | Network → Suspicious Ports / Monitor | Finding; link to process/socket view |
| Hosts / URL / IP blocking state | Network → Hosts, URL filter, IP blacklist | Finding; link to editor/source page |
| Process anomalies | ProcessPerformance + TaskManagerPanel | Evidence (PID/session/user); link, kill stays there |
| Startup/Autoruns changes | Apps & Startup | Persistence finding; link to Startup/Autoruns |
| Account/browser posture | CIS & Policy → Browser/Account | Finding; link to posture page |
| Disk/SMART/driver health | Hardware & Drives | Reliability finding (labelled non-security) |
| Change history / snapshots | Recovery & History, Reports | Timeline context; baseline drift |
| Guided response | IT Playbooks | "Open playbook" next step; manual checklist |

Rule: if a proposed AiSOC feature needs data no existing panel produces, the
probe is built in the owning panel first (or as a shared helper), then AiSOC
consumes it. AiSOC code holds correlation/presentation only.

---

## 4 · Task Manager integration tasks

Status key: `source` = in source, unverified · `todo` · `blocked` (needs
owner/evidence) · `done` only with CI + Windows evidence. Owner key:
**Peter** = decision/Windows evidence · **Agent** = code/docs · **CI** = pipeline.

| ID | Task | Owner | Status | Evidence required |
|---|---|---|---|---|
| TM-1 | Keep-both vs merge decision for the two panels | Peter | blocked | Owner reply recorded in ISSUE_LOG |
| TM-2 | CI green on superset commit containing both panels + csproj + README + ISSUE_LOG | CI | todo | Actions run link on exact commit |
| TM-3 | Windows check 4.2.5: grouped processes, CPU % on 2nd sample, totals strip, End task decline/critical-refused/disposable-ends, pause/search/sort, sampling stops when hidden | Peter | todo | Screenshots both themes, EN/VI/zh, narrow + 200% DPI; build stamp visible |
| TM-4 | Windows check TaskManagerPanel: Details vs real Task Manager spot-check, Users totals, Services vs services.msc, service start/stop/restart incl. decline/dependent/non-admin paths, App history totals, Ctrl+K EN/VI/zh | Peter | todo | Screenshots + app.log; feature-check-tree IDs added first (TM-5) |
| TM-5 | Add TaskManagerPanel IDs to `docs/FEATURE_CHECK_TREE.md` (Apps & Startup section) + recount README entries/groups + `ui-demo/inventory.md` | Agent | todo | Diff in same commit as TM-2 push |
| TM-6 | Handle/perf proof: panels load on first open only, no control-per-row, handles stable across open/close/switch | Agent + Peter | todo | `[Switch]`/handles log lines from Windows run |
| TM-7 | AiSOC signal contract: expose process/service findings read-only for correlation (no new probe) | Agent | todo | CoreTests for contract shape; no UI change |
| TM-8 | Mark panels `Done`/locked only after TM-2…TM-4 pass | Peter | blocked | Owner `<path>: Done` |

---

## 5 · AiSOC phases

Each phase is independently shippable on a branch and independently verifiable.
No phase starts UI work without a full HTML sample approved by Peter
(EN/VI/zh, both themes, narrow + 200% DPI), per standing rule.

### Phase 0 — Signal contract & decisions (no UI)

- Owner decisions: name, placement, AI scope (Section 1.1).
- Define `Finding` contract: id, source panel, severity, title EN/VI/zh keys,
  evidence (values + timestamp + how obtained), deep-link target, staleness.
- Inventory which existing panels can emit findings today vs need a read-only
  accessor; probes stay in owning panels (Section 3.1).
- Privacy: findings are local; redaction rules reuse Reports redaction; no
  secrets, passwords, or file contents in findings.
- Exit: contract + CoreTests for scoring inputs; README/ISSUE_LOG updated.

### Phase 1 — Correlation & triage queue (rules only)

- AiSOC hub page: incident list grouped by correlation rule (e.g. suspicious
  port + unknown process + recent Autoruns change), explainable score showing
  every contributing finding, signal-health strip (ran / stale / `N/A` —
  never fake green).
- Timeline view merging findings with change history/snapshots.
- Deep links to owning panels; AiSOC itself performs no action.
- EN/VI/zh complete, both themes, About section, Ctrl+K, hero pill,
  check-tree IDs, inventory recount.
- Exit: CI green + Peter Windows screenshots; sample-approved UI only.

### Phase 2 — Guided response

- Per-incident next steps: open linked Playbook, open owning panel prefilled
  (same prefill-only pattern as Explorer verbs), create restore point prompt
  before risky steps (existing flow), record outcome into history/report.
- Suppression/acknowledge with reason + expiry; suppressed findings stay
  visible in an audit list, never deleted silently.
- Exit: destructive-path checks in VM/restore-point conditions or `BLOCKED`.

### Phase 3 — Baseline & drift

- Reuse baseline profile + snapshot diff: "what changed since baseline"
  security view (new services, startup items, listening ports, CIS regressions).
- Scheduled local re-check (opt-in, off by default) with admin-log entries;
  no network calls added.
- Exit: drift report matches manual panel-by-panel check on a test machine.

### Phase 4 — Optional local AI summary (only if Peter approves)

- Off by default; local endpoint only (e.g. LM Studio), configured in Settings,
  no cloud, no telemetry. Input = redacted findings already on screen; output
  labelled "AI summary — verify against evidence", with evidence links intact.
- Hard rules: model cannot change severity, cannot trigger actions, cannot
  see secrets/file contents; timeout/failure degrades to rules-only view.
- Exit: prompt/response redaction tests + Peter review of sample summaries in
  EN/VI; zh quality explicitly judged, fallback to EN stated honestly.

### Phase 5 — Hardening & release readiness

- Performance/handle audit of AiSOC page (lazy load, no control-per-row,
  sampling only while visible), language/theme/DPI matrix, CoreTests per rule.
- Report/bundle export of incidents; documentation standard pass; version bump
  (`version.txt` + `AssemblyInfo.cs` + README together) only on Peter's word.
- Exit: feature-check-tree AiSOC section fully evidenced or honestly `BLOCKED`.

Explicitly out of scope until Peter re-opens them: cloud/fleet SOC, remote
agents, auto-remediation, ETW per-process network/GPU attribution, SRUM App
History, service start-type editing in TaskManagerPanel, sign-out/disconnect.

---

## 6 · Master task checklist

| ID | Task | Owner | Status | Evidence |
|---|---|---|---|---|
| INT-1 | This plan reviewed; name/placement/AI-scope decisions recorded | Peter | blocked | Owner reply; ISSUE_LOG entry |
| INT-2 | Recount groups/entries after Task Manager panels; fix README + inventory + check tree in one commit | Agent | todo | Recount numbers traced to source |
| INT-3 | HTML sample for AiSOC hub (full, real labels/data shape, EN/VI/zh, both themes) | Agent | todo | Sample file; Peter approval before build |
| SOC-0 | Phase 0 signal contract + CoreTests | Agent | source | `AiSocCore.cs` + 5 CoreTests; tests green in CI still owed |
| SOC-1 | Phase 1 correlation + triage queue | Agent | source | `Controls/AiSocPanel.cs` 14th workspace; CI + Windows screenshots (check-tree 3.3.x) still owed |
| SOC-2 | Phase 2 guided response + suppression audit | Agent | todo | VM/restore-point evidence or BLOCKED |
| SOC-3 | Phase 3 baseline/drift + opt-in re-check | Agent | todo | Drift vs manual check |
| SOC-4 | Phase 4 local AI summary (conditional) | Agent + Peter | blocked | Redaction tests + owner approval |
| SOC-5 | Phase 5 hardening, export, docs | Agent | todo | Check-tree AiSOC section evidenced |
| VER-1 | Every wave: static audit sweep (empty catch, async void, cross-thread, dispose, TODO), locked areas proven unchanged | Agent | todo | Before/after counts in ISSUE_LOG |
| VER-2 | Every wave: README + ISSUE_LOG + check tree updated in same commit as code | Agent | todo | Single-commit diff |
| VER-3 | Windows evidence before any `Done`: both themes, EN/VI/zh, narrow + 200% DPI, build stamp checked | Peter | todo | Screenshots named by check-tree ID |

---

## 7 · Locked areas and standing rules (unchanged by this plan)

Locked hard — no redesign/refactor/drive-by; scoped fix only on Peter's
`<path>: please fix ...`:

- Overview dashboard/tab (design reference) and About Overview sample (1.1.5).
- About presentation for all groups (new About *content* sections are allowed;
  presentation/template is not).
- Always-visible segmented header theme/language (Warm Paper / Forest Dark +
  EN/VI/简体中文), theme/language plan (check-tree 6.1.1).
- Quick Report sample, Network Monitor widgets sample, Disk Health pie layout,
  developer info/attribution.
- Anything Peter later marks `Done`, including the Task Manager panels if/when
  TM-8 happens.

Standing rules that bind every phase: EN/VI/zh together or it is not done; no
cramming/clipping (wrap/scroll, measured toolbars, narrow + longest language);
no control-per-row in large lists; honest `N/A`, no fake success; confirm
destructive work with undo/rollback where the platform allows; verify
identifiers against source/official docs before writing code; search before
creating a class; every new file in csproj in the same commit; issues logged in
`docs/ISSUE_LOG.md`; orphan `SubForm`/`SplashForm`/`FileUnlockForm` stay on
disk, excluded from build, not re-added as-is.

---

## 8 · Branch workflow (no merge without Peter)

Per Peter's 2026-12-23 workflow:

1. Work on a branch (suggested: `feature/aisoc-phase-<n>` /
   `feature/taskmanager-verify`), never directly on `main` for this programme.
2. One wave = one coherent commit set; README + ISSUE_LOG + check tree in the
   same commit as code; explicit `git add` paths; commit before any
   `pull --rebase`; commands given to Peter start with `cd` to the project and
   are idempotent true supersets of anything unconfirmed.
3. Push the **branch**, give Peter the branch link to download/test. CI runs on
   the branch; Windows evidence comes from Peter's screenshots/log.
4. **Merge to `main` only after Peter's explicit confirm.** No agent merges,
   and no `Done`/locked claim, from source inspection or CI alone.
5. This plan document is local only until Peter asks for a push; the push
   command, when requested, must include `docs/FEATURE_PLAN_AISOC_TASKMANAGER.md`
   plus the README/ISSUE_LOG pointers in the same commit.

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.

---

## 9 · Inventory completeness checklist (2026-12-23 audit, offline)

Menu HTML 84 rows was a summary, not inventory. Corrected counts:
13 real sidebar hubs (incl. **General** own hub, universalTab+advancedTab),
12 README groups / 154 entries + 3 Ctrl+K, +2 Task Manager panels = 159,
AiSOC proposed = 14th group. Full list: FEATURE_TOPOLOGY_MERMAID.md §9,
ui-demo/inventory.md 001-154.

| ID | Task | Owner | Status | Evidence |
|---|---|---|---|---|
| INV-1 | General hub listed everywhere (menu/topology/plan/check-tree), Advanced UNSAFE_MODE noted | Agent | todo | Search "General" in each doc/menu |
| INV-2 | Recount 154+3+2, About-per-workspace, URL/IP tabs newer than inventory | Agent | todo | Recount traced to source |
| INV-3 | TaskManagerPanel in Apps, ProcessPerformancePanel in Hardware, no duplicate | Agent | todo | Menu + About placement check |
| INV-4 | AiSOC rows aligned Phase 0-5 local-first, no OCSF/SOAR/cloud scope creep | Peter+Agent | blocked | Owner scope confirm |
| INV-5 | No old feature dropped in any regrouping; locked areas unchanged | Agent | todo | Diff vs inventory 001-154 |
