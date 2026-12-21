# Change log

## Unreleased (local, not pushed): report redaction hardening

- Report redaction now also masks delivery-channel webhook URLs
  (Teams/Slack/Discord/Telegram bot), bearer tokens and labeled
  secret assignments, plus email addresses/UPNs and UNC paths,
  all on by default under the existing privacy toggles
  (`maskSecrets` is a new default-on setting; older settings files
  keep the safe default). Feature total unchanged: **152 entries
  in 12 groups** plus 3 shared Ctrl+K pages. Two CoreTests added;
  CI and Windows VM verification still pending. A MaskSecrets
  checkbox now sits beside the other redaction toggles in
  Privacy & Secrets (all five labels localized EN/VI/zh-Hans),
  and the About text describes the new masking in all three
  languages. Also in this local batch: Playbooks toolbar/banner
  overlap fix (shared PanelUi Header/Toolbar), Registry Fix
  screen rebuild on the shared design system with localized
  strings, and the Overview WebView2 background now follows the
  theme (no white flash in dark mode). Feature total unchanged:
  **152 entries in 12 groups** plus 3 shared Ctrl+K pages.


## Clean-room Batch E: MainForm, helpers and review — 2026-12-21

- Rewrote MainForm/Designer/resx, FirstRunForm, Program,
  Resources.Designer/resx, the remaining derivative helpers and
  models, ByteSize and project config files with unchanged API,
  layout, colours, fonts, text, event wiring and safety behaviour.
  Compared against the old baseline: **152 entries in 12 groups**
  plus 3 shared Ctrl+K pages (old 154; PDF Tools and the PDF
  editor were removed earlier). Dead Sub/Splash/FileUnlock forms
  and the embedded Newtonsoft.Json.dll still need deletion, and
  the project remains GPL-3.0 with upstream attribution pending
  CI, VM, screenshot and final audit.



## Clean-room Batch E: About/catalog/inventory review — 2026-12-21

- Reviewed the 10 `new173-rewrite-review` files (AboutContent,
  CopyQueueAboutContent, TroubleshootCatalog, ui-demo inventory and
  source-data) against the old baseline: project-original
  EN/VI/zh-Hans text, **152 entries in 12 groups** plus 3 shared
  Ctrl+K pages, About first-left and never auto-opened. Reclassified
  as reviewed-original pending CI/VM/screenshot and final audit.
- Raised three guidance-only troubleshoot entries to risk 3 so they
  can never run; fixed one ISO control reference in About text;
  named hellzerg in the README attribution.


## Clean-room Batch D: MainForm screen partials — 2026-12-21

- Rewrote the Apps, Startup, Cleaner, CleanerLogic, DiskActivity,
  Dns, Pinger, Hosts, FileHandles and Options MainForm partials
  screen by screen with unchanged partial-class API, layout metrics,
  colours, fonts, text, event wiring and safety behaviour. Feature
  total remains **152 entries in 12 groups**. The project remains
  GPL-3.0 with upstream attribution pending CI, VM and screenshot
  verification.


## Clean-room Batch C: cards, tabs and navigation — 2026-12-21

- Rewrote AppCard, ToggleCard, StartupCard, MoonTabs,
  ModernTabControls, MainForm.ModernTabs, SidebarNav, TipBubble,
  ColorPicker and ColorHelper with unchanged API, layout metrics,
  colours, fonts, events and navigation behaviour. Replaced the
  AppCard/ToggleCard exact-upstream `.resx` shells with minimal
  resource-free shells; the exact-upstream allowlist shrinks from
  6 to 4 paths. Feature total remains **152 entries in 12 groups**.
  The project remains GPL-3.0 with upstream attribution pending
  CI, VM and screenshot verification.


## Clean-room Batch A/B: text, dialogs and controls — 2026-12-21

- Reworded long EN/VI/zh-Hans labels and tooltips with 696-key and
  placeholder parity, synced designer literals, and routed remaining
  hardcoded panel status text through I18n. Feature total remains
  **152 entries in 12 groups**; UI/design and behaviour are unchanged.
- Rewrote the About, Helper, Info, StartupPreview, Update, HostsEditor
  and StartupRestore dialogs plus FluentMessageBox, ActivityList,
  LockerList and LayoutPanels with the same API, layout metrics and
  event wiring. Replaced nine exact-upstream `.resx` shells with
  minimal resource-free shells; the exact-upstream allowlist shrinks
  from 15 to 6 paths.
- Fixed the provenance baseline count: 166 exact-upstream paths carry
  159 unique blob SHAs because eight `.resx` shells shared one blob.
- Dead Sub/Splash/FileUnlock form code is not compiled or referenced;
  its removal is recorded for a deletion-capable integration step.
  The project remains GPL-3.0 with upstream attribution.


## Clean-room provenance audit: Phases 2–6 plan — 2026-12-21

- Audited the full tree at Phase 1 head against the baseline
  inventory: 518 files, 15 still byte-identical to upstream (11 small
  `.resx` shells, `App.config`, `Settings.settings`, the embedded
  Newtonsoft.Json.dll, and `LICENSE`), 124 derivative-path files still
  to rewrite in Phases 2–4, and all 173 new-vs-upstream files checked
  for coupling to derivative types.
- Corrected the Phase 1 provenance table: `MainForm.cs`,
  `MainForm.Startup.cs`, `FirstRunForm.cs`, and `OptionsHelper.cs`
  were edited in Phase 1, not replaced, and remain Phase 2/3 work.
- Added `docs/PROVENANCE_PHASES2_6.md`, a per-file provenance manifest
  with a regeneration script, the 173-file dependency audit, and
  `docs/THIRD_PARTY_NOTICES.md` covering every NuGet package and
  bundled component.
- CoreTests now gates provenance and licensing: exact-upstream files
  may only shrink from the recorded 15, every package needs a notice,
  derivative translations stay empty stubs, the manifest must cover
  the whole tree, and feature parity is pinned at 152 entries in
  12 groups.
- No feature, UI, or behaviour change. The project remains GPL-3.0
  with upstream attribution until the final clean-room audit.

## Clean-room phase 1: scripts, header/footer — 2026-12-21

- Replaced the remaining registry/batch/hosts payloads independently,
  preserving filenames, menu contracts and apply/undo pairs; provenance
  table now has 0 pending rows.
- OneDrive uninstall preserves user folders; deployed scripts refresh on
  upgrade; telemetry undo mirrors all 33 tasks.
- Version/build stay top-left; full GitHub and WhatsApp paths are
  clickable at the bottom-right beside ADMIN. Light/Dark and
  English/Tiếng Việt/中文 selectors are larger with a clear selected
  state. Feature total remains 152.

## Clean-room phase 1: assets, catalog, translations — 2026-12-21

- Redrew flag and logo artwork and replaced feed icons with original
  initial-letter tiles; removed the unused bundled font binary.
- Rewrote the application feed catalog against publisher locations and
  completed the portable-apps manifest to match the UI catalog.
- Kept English, Vietnamese and Simplified Chinese translations with
  restored key/placeholder parity; removed derivative translations from
  selection. Feature total remains 152; UI/design unchanged.

## Feature inventory parity — 2026-12-21

- Reconciled code and UI feature totals at **152 entries in 12 groups**
  (Cleanup & Utilities: 19) after PDF Tools removal; renumbered the
  inventory and demo source data and updated Wi-Fi Optimizer entry 078.
- Mapped About content for system history, network monitor and alerts/audit
  fallback workspaces; removed stale PDF Tools text.
- Added the required after-every-edit feature-parity rule, PR checklist and
  CoreTests CI gate. Current UI/design and feature behaviour are unchanged.

## Wi-Fi Optimizer (read-only) in Wi-Fi Analyzer

- Added `WifiOptimizerHelper` and upgraded `WifiAnalyzerPanel` (`Controls/WifiOptimizerPanel.cs`) with 4 KPI summary cards and 6 tabs (`About` first on the left, `Overview` default, `Metrics`, `Environment`, `Channels`, `Coverage`).
- Added real read-only Windows parsing (`netsh wlan show interfaces`, per-BSSID `netsh wlan show networks mode=bssid`, gateway Ping latency) with honest `N/A` reasons for unavailable fields and controller-only metrics.
- Added custom GDI+ charts using existing app fonts/palette for signal history (weak/disconnect markers), 2.4/5/6 GHz channel overlap & recommendations, and signal distribution / local coverage estimate.
- Added HTML/CSV export respecting `ReportRedactionOptions`, `IWifiControllerProvider` stub prepared for future read-only UniFi Controller integration (no credentials/API calls), `Ctrl+K` deep links for all sub-tabs, EN/VI/zh-Hans About documentation, and unit tests in `AIO_PC_Doctor.CoreTests`.

## Dashboard and packaging revision

Expanded the live readings, highlighted the largest deduction, added group filtering and quick navigation, and removed the second archive from CI. Retained the native tools and the optional packaging script switch.

## 2026-12-21 · 1.0.2 dashboard pilot

- Established an independent source tree, product identity, icon assets, project identifiers and data paths. Preserved the existing version and license materials.
- Added a WebView2 dashboard with native navigation and fallback. Shared the browser reference template and styles. Added renderer fixtures and package requirements.
- Corrected catalog image paths and escaped literal control characters in localized JSON while checking decoded value equality.
- Organized reference guides under docs. Preserved FAQ at the root for application links.
