# Issue Log — lessons learned, do not repeat

[Open build 119 investigation](BUILD_119_REPAIR.md) · Win32 1400 during nested tab selection and inconsistent language fallback. Root cause of handle failure still under investigation.

> Positioning: every defect found in review/CI/owner testing, its root cause, and the rule that prevents recurrence. Read before touching UI, i18n, packaging, or CI.
> Status: pilot, Windows verification pending. Owner: Peter. Updated 2026-12-22.

## System Tweaks regression · 2026-12-22

The label bar overlapped the editor in the Windows fixture when its wrapped height changed. Keep the footer and editor in one measured layout pass. Exercise actual pivot hit testing and visible children after resizing. Registry cards now follow their current parent after About injection. The original invalid handle remains a device verification item. See [CI scope](BUILD_119_REPAIR.md).

## App icons glyph · 2026-12-22

Apps catalog showed 4-square glyph because DomainFor missing most apps; expanded all screenshot apps, hide glyph sibling, checkbox ImageBeforeText 32px, no PictureBox/handle. External-image HTML demo cannot prove icons (preview blocks them); Windows screenshot after online fetch is evidence.

## Late workspace pages

Registry Fixes, Settings and App Installer showed the Windows default background around themed controls on dark startup. MainForm adds the About and Main pages after its first theme pass. Initialize those pages from the active palette when creating them. Keep the existing theme walk for later changes. The Windows regression test uses the production wrapper with sample content and checks an exposed pixel, retained input and both palette directions. Real-device verification at 200% scaling remains pending.

## Build #144 follow-up

App Installer, Cleaner and File Handles calculated layout using the outer workspace after About injection moved their controls to Main. Layout now follows the parent of the content. File Search now reports an empty selection for Copy path, cancels its scan on disposal, and restores its controls on search failure. The Windows fixture clicks Copy path and Search and checks missing-folder feedback and a filtered temporary-folder result.

## Rules distilled (checklist before every change)

1. **Three languages or it is not done.** Every new label needs EN (default) + VI + zh-Hans at the same time. EN/VI-only fields silently fall back to English in Chinese mode (sidebar hubs, hero subtabs, Ctrl+K). Search for `IsVietnameseUi()` / `vn ?` ternaries when adding UI text.
2. **Row height derives from the current font, at runtime.** Designer `ItemHeight` is never final; theming/DPI font growth must re-measure (`MoonList.RefreshItemHeights`, `NormalizeListBoxItemHeights`). Owner-drawn lists only re-measure when items are added.
3. **No cramming.** Controls/text wrap, scroll, or paginate; never overlap, clip, or ellipsize silently. Counts shown once. Toolbars use measured buttons with one consistent style.
4. **Custom paint respects text rectangles.** Dividers/decorations are positioned from measured text bounds, never fixed offsets that can strike through text.
5. **About pages follow the locked template.** Headings in text color (never link blue), 960px reading column, paragraph spacing, muted PASS/WARN/CRIT. Content strings: real `\n\n` paragraph breaks; renderer normalizes double-escaped `\\n`.
6. **Locked areas stay locked.** `<feature path>: Done` = no redesign/refactor/drive-by. `<feature path>: please fix ...` = scoped fix only, prove other areas unchanged. Locked: Overview, About Overview 1.1.5, segmented theme/language header, About all groups.
7. **Verify identifiers against source before sending code.** Enum members, references, paths, button names — checked in the actual files, never from memory (`Typography.Weight.Bold` did not exist; `Display` does).
8. **Packaging/CI must mirror reality.** If a dependency is not bundled, no pin guard, license entry, or ZIP-smoke expectation may reference it. Adding one means package + license + staging + smoke entries in the same change (PDFsharp lesson).
9. **Assembly references are explicit.** Using a type means its assembly is referenced (`ZipFile` needs `System.IO.Compression.FileSystem`, not just `System.IO.Compression`).
10. **Git order: commit first, rebase only on a clean tree.** `git pull --rebase` with unstaged changes fails. Push commands always start with `cd` to the project and explicit `git add` paths — never partial sets that split a feature across commits (MainForm without its new control breaks CI).
11. **Source edited ≠ app updated.** The Windows exe only changes after push → CI green → download new artifact → run it. Always check the build stamp in screenshots before debugging "no change".
12. **Discoverability is a feature.** A working feature buried as a subtab pill is effectively missing (General toggle catalog). Primary feature groups get left-sidebar entries.
13. **Honest status, always.** No feature is "working" without Pass + evidence (screenshot/log) at a recorded Windows scaling %. Pilot warnings stay until owner verification.
14. **Wrapped toolbars reserve full height.** AutoSize toolbar in AutoSize row; fixed-height wrapping rows forbidden — next control covers row 2. Verify narrow width + longest language.
15. **Tooltips resolve language at display time.** Never freeze tooltip text at construction; language switch must retranslate hover text too.
16. **README moves with features.** Every feature add/remove/change updates README in the same commit; every generated `.md` follows `docs/DOCUMENTATION_STANDARD.md`.

## Issue history

| Date | Issue | Root cause | Fix / rule |
|---|---|---|---|
| 2026-12-22 | List rows overlap (Shell & Fonts, Hosts) | Designer ItemHeight 21 < font height; owner-drawn lists never re-measured after theming | Rule 2 |
| 2026-12-22 | Hero divider strikes through description | Fixed paint offset inside text rect | Rule 4 |
| 2026-12-22 | General toggle group invisible | Buried subtab pill under System Tweaks | Own sidebar hub; Rule 12 |
| 2026-12-22 | CI: `Typography.Weight.Bold` missing | Enum is Regular/Semibold/Display; code sent unverified | Rule 7 |
| 2026-12-22 | CI: `ZipFile` not found in CoreTests | Missing `System.IO.Compression.FileSystem` reference | Rule 9 |
| 2026-12-22 | Packaging fails on PDFsharp pin guard | Guard assumed package exists; StrictMode on absent property | Rule 8 |
| 2026-12-22 | ZIP smoke demands PDFsharp DLLs/license | Smoke list stale vs staged contents | Rule 8 |
| 2026-12-22 | `git pull --rebase` fails, unstaged changes | Wrong command order | Rule 10 |
| 2026-12-22 | Playbooks toolbar crammed, mixed styles, clipped | 11 buttons, no measured wrap | Rule 3 (restyle open) |
| 2026-12-22 | Fonts count shown twice | Duplicate count labels | Rule 3 (open) |
| 2026-12-22 | About headings link-blue, text clipped right | Accent color + full-width column | Locked template; Rule 5 |
| 2026-12-22 | Literal `\n\n` visible in About text | Double-escaped newlines in content | Renderer normalization; Rule 5 |
| 2026-12-22 | Bright light theme too glaring | Pure-white surfaces | Warm Paper soft-light tokens |
| 2026-12-22 | Chinese UI, English main menu | Sidebar/hero labels EN/VI-only | Rule 1 |
| 2026-12-22 | "No change" after fix | Old exe still running; push/CI/download skipped | Rule 11 |
| 2026-12-22 | Playbooks toolbar row 2 covered by list | FlowLayoutPanel Dock=Fill measured one row | AutoSize toolbar; Rule 14 |
| 2026-12-22 | VI UI, English hover tooltip | Tooltip frozen at construction language | Resolve at Popup; Rule 15 |
| 2026-12-22 | CI CS1519 PlaybooksPanel | Event wiring inserted after field initializer, not in ctor | Verify insertion point is inside a method body |
| 2026-12-22 | CI CS1503 method group to Action | Translate has optional parameter; method-group conversion ambiguous | Wrap in lambda `() => Translate()` |
| 2026-12-22 | Partial push risk | Overlapping push commands, unconfirmed runs | Superset idempotent command; Rule 10 |

---

> Documentation standard: see `docs/DOCUMENTATION_STANDARD.md`. Positioning, honest status, highlights, and architecture notes are required in every generated Markdown file.

## 2026-12-22 later issues
- Partial push csproj without helper files (CS2001 x7): always superset add every registered file + csproj together; check git status staged list.
- AppInfo name collision (CS0117): search existing class names before creating new helper; renamed AppHoverInfo.
- AppHoverInfo partial push (CS0103): same superset rule.
- Theme/language switch crash: guard every panel RefreshLanguage try/catch; copy error stack decides root.
- Double zip artifact: upload extracted contents, not ZIP.
- Icon/name misalignment Portable: 32x32 centered icon, 12px gaps, no overlap 100/125/150%.
- Hover missing: tooltip description + official site, language at display time.
- AssemblyInfo vs version.txt mismatch: bump together.
- SendMessage P/Invoke EntryPoint required.
- CIS/About frozen language: RefreshLanguage on switch.
- Empty hero band: reserved height must match painted content.
- MoonList Win32 1400 build 122: never toggle DrawMode inside OnHandleCreated; uniform OwnerDrawFixed height from font/DPI, RefreshItemHeights sets ItemHeight only. Device verification pending.
- Complete audit Wave 0 (2026-12-22, staging recount, local only): 39 C# files / 21,268 lines, MainForm 8,933 lines; empty one-line catch 43, async void 7, CheckForIllegalCrossThreadCalls=false 1, Thread.Sleep 3 (1 commented, 2 reboot paths), WebClient 5 (all in using), Process.Start 24, TODO/FIXME 0. Wave 1 local: TLS 1.2 set first (Tls13 optional, logged), btnRestoreUwp_Click async void gained logged catch. Cross-thread re-enable, empty-catch sweep, MainForm split: blocked pending Windows evidence / one-hub-at-a-time, never blind. Locked areas untouched; no push without owner say-so.
- AIO right-click menu toggles too small/plain (2026-12-22): 7 checkboxes replaced by large owner-drawn ShellToggleCard (348x80 logical, per-verb accent, switch 66x36, ON/OFF/BẬT/TẮT/开/关, Warm Paper/Forest Dark palette, wrap 2-3 per row). One handle per verb (CheckBox subclass, no child controls); same HKCU verbs/default off, Tag/Text contract for RefreshShellCaptions kept. Cached Typography fonts never disposed. Windows verification pending.

- 2026-12-22 Apps icon glyph remained: root cause was AppCard.appImage placeholder (4-square) + duplicate small checkbox Image; sibling-label hiding never matched. Fix: official icon loaded into appImage slot at 32px in PopulateFeed, checkbox Image cleared, Video & Sound domains added. Rule: verify actual control tree (AppCard) before icon fixes; icon replaces placeholder in its own slot, never beside checkbox.
- Theme mixed light page + dark cards + white headings (2026-12-22, Settings screenshot build 08:47 UTC): root cause ThemeManager.Apply(TabPage/lazy subtree) inherited surface from unthemed default-light TabControl/stale parent, while IThemeable cards/headings used dark palette. Fix: SurfaceOrWindow luminance guard (stale surface -> WindowBg), TabControl/ToolStrip/DataGridView themed in walk, badge label bg follows surface, FluentLabel/ScrollHost/CardPanel/ToggleCard/ToggleCatalog parent-clear guarded, DNS/Hosts bars palette tokens not hardcoded Forest. Whole-project sweep (35 files): NetworkToolsPanel + WingetPanel now IThemeable (Winget ThemeChanged leak removed), SuppCPanelBase.ApplyTheme virtual + Wifi override (was `new`, canvases never rethemed via interface), CIS/Execution/NetworkMonitor/DiskHealth/Hardware semantic text -> palette Success/Warning/Danger (light contrast), UrlFilter BLOCKING re-asserted after walk, MoonSelect default border palette Stroke, MoonCheckList OwnerDrawFixed in ctor. Rule: never inherit Parent.BackColor without mode check; every panel IThemeable; semantic text colors from palette tokens, never theme-blind literals; verify build stamp before judging screenshot. Windows verification pending.

The [workspace audit](WORKSPACE_THEME_AUDIT.md) tracks stale parent surfaces, WebView2 theme synchronization and routes that depended on optional combined tabs.
- Language gaps wave A (2026-12-23, local only): code-created tabs without a JSON key or Translate(key) fallback show the raw key (ipBlockTab/urlFilterTab) in hero pills and Ctrl+K; hero pill labels must cover every hub page and pill rects must recompute on language switch (Invalidate keeps stale widths); RefreshLanguage that only invalidates is a defect (IpBlockPanel); VI ternaries in Ctrl+K/menu/tooltips silently make zh = EN. Rule: every new tab gets JSON key or Translate fallback + hero case + Ctrl+K keywords + About section in the same change; check EN -> VI -> zh -> EN screenshots before Done. Windows verification pending.

## Context-menu prefill + gradual heavy panels + Settings developer footer (2026-12-23, local only, Windows verification pending)

- Explorer verbs never reached the app: `Program.Main` parsed `--verb "<path>"` into PendingVerb/PendingPath, but `MainInner` then refused any launch with more than one argument, and a lone `--open`/`--restorepoint` fell into unknown-switch. Fix: exact verb whitelist in `Program` (path required except open/restorepoint), verb pair bypasses the one-switch gate, elevation relaunch uses CommandLineToArgvW quoting (trailing-backslash safe). Rule: a registered shell verb is not done until its exact command line survives every argument gate in Program.
- Verb handling ran mid-constructor and only selected a page + showed the path in a MessageBox; navigation/About/Settings-landing selection later undid it, Utilities was not built yet, and `--hash`/`--restorepoint`/`--open` had no routing. Fix: apply after Shown via BeginInvoke (behind OnShown landing), prefill target boxes (YARA `_targetPathBox`, Secure Erase `_targetPathBox` with preview/ack/typed cleared, File Handles `_fhPath`, Hash `_fileBox` with stale results cleared), restore-point tab shown without creating, copypath copies. Prefill never auto-runs scan/erase/hash/kill/restore; existing confirmation gates intact.
- Heavy panels (YARA / Software License / Hardware) were built eagerly in the MainForm ctor. Fix, carefully: tabs + one-label placeholder in ctor (navigation/About/Ctrl+K unchanged), panels built one per 450 ms tick after Shown while the user is on Settings, `Ensure*` idempotent (`--scan` force-builds YARA), placeholder removed/disposed on placement, `ThemeManager.Apply` on the placed panel, failure leaves an honest placeholder message with no retry loop, build + `handles=` logged per panel. Locked areas (Overview, About, header theme/language, Quick Report, Disk Health pie) untouched; CIS Defender extra batch remains approval-only, not implemented.
- Settings developer footer added as its own section below About & support (About locked, untouched): attribution + GitHub star chip + version/build, EN/VI/zh via AboutContent.Pick, refreshed in RefreshOptionsStrings.
- Whole-class static sweep (theme/icons/handles, files touched this wave): remaining raw `Parent.BackColor` paint clears in ShellToggleCard, AccentSwatches and LinkChip now go through `ThemeManager.SurfaceOrWindow` like AppCard/LayoutPanels; no `using (Typography.Get...)` cached-font dispose found; app icons still load into `AppCard.appImage` 32px slot with checkbox image cleared (no change, Windows screenshot still the evidence); new controls this wave are bounded (3 placeholders disposed after build, footer card + 2 labels + 1 chip, 1 timer disposed when the queue drains) - no control-per-row added.

## 2026-12-23 Piece B (Playbooks / Hosts / Monitor / DiskPie)

- Playbooks had no grouping and `RefreshLanguage()` was Invalidate-only (captions froze in the old language); same frozen-language defect in NetworkMonitor (widgets only) and DiskHealth (no RefreshLanguage). Rule: every panel's RefreshLanguage re-texts its own toolbar/tabs/columns and re-renders data rows; Invalidate alone is not localization. Catalog titles/steps are EN/VN data, so zh falls back to EN for that data only - panel-owned strings are EN/VI/zh.
- Hosts search already existed; toggle/diff were the gap. Disabled entries are `# AIO-DISABLED: ip domain` comments (Windows ignores them), shown as `[off] ip : domain`, still searchable; backup-first + atomic write; legacy remove is blocked for `[off]` selections because its plain-text match would silently no-op. Diff compares entry sets vs the latest `hosts.aio-backup-*`/`hosts.backup-*`.
- Monitor top-talker/map honesty: Windows does not expose per-process bytes to this app, so ranking/map use socket/connection counts and say so in the UI; never label counts as bandwidth. Connection map is one owner-drawn control, no control-per-node. Adapter actions are read-only except confirmed DHCP renew; no disable/enable (remote-session risk).
- DiskPiePanel was never hosted and painted white caption text (invisible on Warm Paper) with a hardcoded 57%. Now hosted in each Disk Health drive card (detail left, pie right, locked layout), palette colors, honest N/A ring when no partition free data. Card re-render now disposes old cards instead of Clear-only (handle leak per refresh/theme switch).
- All Piece B changes are source-only until CI + Windows screenshots (both themes, EN/VI/zh, narrow + 200% DPI) prove them. Locked Overview/About/header untouched.
- Piece B follow-up (2026-12-23, local only): DiskHealthPanel.RefreshLanguage() existed but the MainForm language walk (RefreshAboutLanguages, also used for deferred pending-language pages) never called it, so Disk Health froze in the old language - same class as CIS/About/Playbooks. Rule: adding RefreshLanguage to a panel is not done until the walk calls it; grep the walk for every panel type that defines one.
- Hosts backup bar init order (2026-12-23, local only): InitHostsUi runs early (InitModernTabs) and reparents listHostEntries into _hostsListCard, hiding designer panelList/panel4; InitHostsBackupBar runs later in the ctor, so its Dock=Bottom bar landed inside the manually laid-out card and overlaid the toggle/diff/remove footer (LayoutHostsList reserved no height for it). Reordering the bar before InitHostsUi would hide it in panelList instead. Fix: bar is a reserved wrapped row under the footer in LayoutHostsList (height from button rows at current width), docked fallback only if the card UI never built. Rule: never Dock into a manually placed card; reserve the row in its layout, and check the actual parent at call time, not the designer parent.

## 2026-12-23 CIS Defender extra batch (local only, Windows verification pending)

- Implemented the formerly approval-only batch (cloud protection, tamper protection, ASR Office child processes, SmartScreen, removable BitLocker deny-write) as 5 of now 36 probed CIS-subset controls (Win11 profile 36, Win10 35). No CIS number/Level is recorded for them, so they use descriptive DEF-*/BL-* app IDs and show Unclassified; inventing CIS numbering would be a false compliance claim. Rule: a control without recorded benchmark numbering gets an app ID, never a plausible-looking CIS number.
- Tamper protection has no supported local registry/Group Policy switch (Microsoft docs: Windows Security toggle / Intune / Defender portal; state via Get-MpComputerStatus IsTamperProtected), so DEF-TAMPER is a read-only WMI status check like Guest/Credential Guard; Apply/Restore show guidance and change nothing, and Restore All leaves it untouched. Rule: never write an undocumented registry value to fake a security toggle.
- Composite controls (cloud 3 values, SmartScreen 2 values, ASR single REG_SZ rule) capture every before-value + kind before writing, verify read-back (tamper/GPO can silently revert Defender policy), and roll back to the captured state on failure with the error shown. All five are Medium risk with no Level, so bulk apply can never include them; each needs individual confirmation + the restore-point prompt, undo = Restore Item (policy values removed). Audit/Warn ASR and Warn SmartScreen are FAIL (they do not block); absent cloud policy is FAIL (state not proven by policy); Defender-absent cloud/ASR is N/A, never PASS.
- EN/VI/zh recorded for all five (title/impact/meaning/break-risk/remediation/expected); older controls still fall back to English detail in zh UI. No new controls, so theme behavior is the existing palette row/inspector path. Locked Overview/About/header, Playbooks/Hosts/MainForm untouched. Proof needed: CI + Windows screenshots both themes EN/VI/zh + apply/restore/rollback evidence per FEATURE_CHECK_TREE 3.1.1.1-3.1.1.6; do not mark Done from source inspection.

## 2026-12-23 Playbook catalog zh + Hosts backup-bar language (local only, Windows verification pending)

- Playbook catalog was EN/VN data (Piece B note above): in zh UI every title/symptom/step/detail fell back to EN, and undo + linked-tool labels were EN in VI too. Fix: `TitleZh`/`SymptomZh` on Playbook, `TitleZh`/`DetailZh`/`NavigateLabelVn`/`NavigateLabelZh`/`UndoVn`/`UndoZh` on PlaybookStep, filled for all 15 playbooks / 80 steps (65 Step + 15 evidence) in PlaybookHelper; panel renders catalog, kind labels, dialogs, status, verify/rollback/finish text via L3 EN/VI/zh and search matches zh title/symptom. Toolbar buttons/columns were already EN/VI/zh via I18n table (verified keys). Rule: catalog data is UI text - a new playbook/step is not done until title/symptom/detail/undo/linked-tool label exist in EN/VI/zh; grep the catalog for empty Zh fields before push.
- Hosts backup-bar buttons (Backup hosts now / Restore latest backup / Open hosts folder) were locals in InitHostsBackupBar set once via I18n.Pick, which has no zh entry for them, and RefreshHostsStrings never re-texted them - frozen at construction language. Fix: fields `_hostsBackupB`/`_hostsRestoreB`/`_hostsOpenFolderB`, HostsL3 EN/VI/zh at construction, re-text + tooltips in RefreshHostsStrings (already called on language switch; LayoutHostsTab re-reserves wrapped bar height from new PreferredSize), dialogs HostsL3 at click time. Rule: a button created as a local cannot be language-refreshed; every code-created caption needs a field or a display-time resolver.
- Source-only evidence: brace/paren balance zero on the 4 touched code files, catalog counts 15/80, no new file (csproj unchanged), locked Overview/About/header untouched. No compiler on the paired Mac; CI + Windows EN -> VI -> zh -> EN screenshots (Playbooks list/steps/detail/dialogs, Hosts backup bar narrow + 200% DPI) still required - FEATURE_CHECK_TREE 6.3.6/6.3.7 stay unchecked.

## 2026-12-23 Cross-thread checks re-enabled + async-void guards + handle budget (Task B, local only, Windows verification pending)

- `CheckForIllegalCrossThreadCalls = false` (MainForm ctor, the only site) removed; checks stay ON. Whole-class audit of 68 UI source files (Forms/Controls incl. every MainForm partial; 112 `Task.Run`, all `ContinueWith`/`InvokeRequired`/`BeginInvoke`/timer/process/ping callbacks): most already marshalled via `PanelUi.Ui`, `UI()`, `OnUi()` (SynchronizationContext), `TaskScheduler.FromCurrentSynchronizationContext`, Progress<T>, or await-resume on the UI context; all timers are WinForms timers. Rule: never re-add the `= false`; a background completion touches controls only through a marshal helper.
- The recurring defect class was `InvokeRequired` alone: it is **false before the handle exists**, so the update ran on the worker thread (or raw `BeginInvoke` threw and the update was lost). Fixed by routing through `PanelUi.Ui` (queues on HandleCreated, marshals, no-ops disposed): MainForm `UI()` (was dropping updates pre-handle), app-icon completion, download-progress, ApplicationConfigPanel report progress, HelpdeskQuickToolsForm.AppendLog, SuppC SetStatus, and both NetworkMonitor PingCompleted callbacks (latency Ping also leaked undisposed every refresh; now disposed). Rule: `InvokeRequired` is not a marshal; use `PanelUi.Ui`.
- async void: 46 in the audited UI files, 6 with no try at all (CopyQueue Register/Delete/SetEnabled/RunNow, DeviceDriver Wi-Fi backup/restore) plus 2 whose post-await UI section sat outside the try (MainForm CheckForUpdate, LoadAvailableFontsAsync) - all 8 now guarded + `Logger.LogError` + status/message where the panel has one. The other 38 already had try/catch covering the await. Rule: async void = whole body guarded, including after the await; an exception there crashes the shell.
- Handles: MoonList stays OwnerDrawFixed (one handle, painted rows, no control-per-row; Win32 1400 rule unchanged), dead MeasureItem subscription/handler removed (OwnerDrawFixed never raises it), DrawItem index guarded, ApplyTheme via `ThemeManager.SurfaceOrWindow` (raw Parent.BackColor was the stale-surface defect), new `MoonList.SetItems` bulk BeginUpdate/AddRange (used by Disk Activity exclusions). App-catalog favicon loads were one unbounded Task.Run per card; now gated to 4 concurrent (`SemaphoreSlim`) and disposed if the card died first. No ListView VirtualMode conversion: selection/groups/checkbox semantics make that a redesign, not a safe sweep - large lists already BeginUpdate/AddRange or owner-draw. Locked Overview/About/header untouched; Playbooks/Hosts/CIS not edited by this task.
- Proof needed (source-only so far, no compiler on the paired Mac): CI green, then Windows run with cross-thread checks on - exercise update check, fonts load, app download progress, Apps icons online, Copy Queue schedule register/delete/enable/run, Wi-Fi profile backup/restore, Network Monitor latency + gateway ping, Helpdesk bundle log, report export progress, Cleaner analyze/clean, Pinger; any InvalidOperationException cross-thread popup/log line is a remaining site to fix, not a reason to re-disable checks. Record handles=/user=/gdi= from app.log before/after Apps + heavy panels.
