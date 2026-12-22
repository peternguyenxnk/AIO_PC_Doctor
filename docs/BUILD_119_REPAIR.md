# Build 119 repair plan · System Tweaks and language consistency

**2026-12-22 · Test branch ready · Device verification pending**
Baseline [Windows build 119](https://github.com/peternguyenxnk/AIO_PC_Doctor/actions/runs/51027825700) on main at `41d698f`. The 45 passing tests included a small WinForms fixture. They did not exercise the production Shell & Fonts page tree. Owner retest failed. Changes are on the test branch. Check the final checkpoint below for verification status.

## Resume here

Use [the Windows run](https://github.com/peternguyenxnk/AIO_PC_Doctor/actions/runs/51033258019) for code revision 96de7cb on codex/p06-p09-tweaks-language. Keep main unchanged until owner review. First retest at 200% scaling in a fresh extraction. Exercise rapid Shell clicks and the two Info shortcuts after changing themes and languages. Record ShellTabs requests, completions and any cancellation alongside the screenshot. Do not upload machine logs to the public repository.

Check the latest checkpoint before claiming a row. Read [issue history](ISSUE_LOG.md), [feature IDs](FEATURE_CHECK_TREE.md) and [language audit](LANGUAGE_AUDIT.md). Check the current revision and local changes. Preserve any intervening work. Use the AIO_PC_Doctor repository only. Never commit machine logs, screenshots with host details or settings.

| Work | State | Owner | Next action | Exit evidence |
|---|---|---|---|---|
| P06 · reproduce | Trace active | Free | Inspect ShellTabs on the affected device | Window handle failure was not reproduced on the hosted runner |
| P07 · restore navigation | Navigation CI passed | Free | Verify physical keyboard, DPI, dialogs and real execution with recovery | See matrix below |
| P08 · language | Automated checks passed | Free | Review all visible and previously hidden screens | Legacy choices use EN, including TW |
| P09 · integration | Build 122 passed | Free | Owner retest and recovery-safe action validation | 47 core tests, dashboard fixtures and packaging |

Claim a row and record your branch, revision and files before editing. If another agent owns it, take an independent row. P06/P07 own ModernTabControls and Integrator. P08 owns localization resources and helpers. Coordinate edits to MainForm.cs and CoreTests/Program.cs through one writer at a time. Update the row and append a checkpoint after each test or before interruption. Record the last successful step and exact next failing case. Do not mark an untested route OK.

## P06 · Reproduce the reported failure first

- Owner screenshot at 192 DPI shows **Add/Modify** highlighted while the Info heading and its two shortcuts remain visible. In app.log lines 546–579, integratorTab opened in 45 ms. The next click led through PivotStrip.OnMouseDown → SelectedIndex → UpdateTabSelection → TabPage visibility → CreateControl → CreateHandle. Line 565 reports [Win32 1400, invalid window handle](https://learn.microsoft.com/en-us/windows/win32/debug/system-error-codes--1300-1699-). Two error records overlap. The exact child and whether any handle leaked remain unknown. The startup trace ends before the incident.
- Reproduce at 200% on Windows 11, first on fresh launch and again after switching themes, languages and visiting General, Apps, Registry Fixes and Shell & Fonts. Compare strip click with Info shortcuts and keyboard navigation. The log does not identify the clicked label.
- Trace page names, selected and visible page, parent chain, disposal, existing handle state, UI thread and lifecycle events around the first exception. Avoid reading Handle to force creation. Break on the first Win32Exception. Check [WinForms child creation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.createcontrol?view=netframework-4.8).
- Inspect [PivotStrip](../AIO_PC_Doctor/Controls/ModernTabControls.cs) and [Integrator](../AIO_PC_Doctor/Forms/MainForm.Integrator.cs) including InitIntegratorAdd, HostChoices, Reparent, HookPage and pending appearance changes. Compare direct selection of tabPage8 and tabPage11 with the strip. Treat reparenting and deferred layout as hypotheses.

## P07 · Restore working System Tweaks routes

Fix the first proven failure at its source. Preserve handlers, input and safety checks. Ensure a failed selection leaves the last usable page and matching indicator, with a diagnostic. Avoid swallowing the exception or eagerly opening every tab. Exercise actual nested controls, including first visit, return visit, rapid clicks, keyboard, live theme/language updates and reopening. Assert selected page, visible content, editable fields, focus and retained values together.

| ID | Required checks | Status |
|---|---|---|
| 2.2.1 | Registry Fixes loads, selection and cancellation work | Eight selection checks passed. Apply and Explorer restart untested |
| 2.2.2 | About, Info, Add/Modify. Both Info shortcuts, all five item types, browse, icon, position, Shift and validation | Two shortcuts, five types and retained input passed. File pickers and writes pending |
| 2.2.3 | Delete list, selection and cancellation | List visible. Deletion untested |
| 2.2.4 | Ready Menus, state readback and cancel paths | Page and PMB visible. OS toggles untested |
| 2.2.5 | Run Dialog, keyword list, editor and validation | Keyword editor visible. Registration untested |
| 2.2.6 | System Variables, list and editor | Input visible. Writes untested |
| 2.2.7 | Fonts, list, duplicates and default state | List visible. Installation and default change untested |
| Shared | All seven context-menu checkboxes, state and callbacks through test doubles | Seven simulated register/remove pairs passed. No OS writes |

Separate navigation from execution. Use fakes for writes. Block real registry, environment, shell and font changes until an authorized disposable Windows environment has verified recovery. Record blocked cases individually.

## P08 · One effective display language

Build 119 exposes 20 options in Settings and three in the toolbar. [OptionsHelper](../AIO_PC_Doctor/OptionsHelper.cs) can load 28 resource packs. [I18n](../AIO_PC_Doctor/I18n.cs) uses English outside VN/CN for code-built text. [MainForm](../AIO_PC_Doctor/Forms/MainForm.cs) maps other selections to EN in the header. This permits mixed screens by design. The prior audit describes that older behavior. EN/VN/CN JSON have 696/696/698 top-level keys. Both translations contain every EN key. Coverage alone cannot prove live refresh or translation quality.

- Keep English as default, Vietnamese (VN) and Simplified Chinese (CN). Resolve all other values, including TW, unknown, absent and legacy saved values, to English throughout the UI. Preserve resource files and stored preference separately. Show effective English explicitly in Settings when a legacy preference is retained. Do not silently overwrite unrelated settings.
- Use one resolver before startup resource loading and for both selectors, direct language checks, search, dialogs, menus, tooltips, About, dashboard messages and hidden tabs. Resolve missing or blank strings from the English baseline. Eliminate stale text and duplicate selection events. Retain user input, paths, system data and language names.
- Test all 20 Settings choices, all 28 persisted pack codes and invalid settings. Exercise EN → VN → CN → other → EN, reverse order, restart and hidden-tab activation across 12 groups. Assert actual labels and selector state. Test unrecognized keys and blank translations. Track which strings remain English in VN/CN for review.
- Compare the six recorded language operations (924–1817 ms including startup) separately from first paint. Measure repeated switches on the same machine with equivalent workloads.

## P09 · Acceptance and handoff

Run dashboard checks, Windows Release, existing core tests and new nested navigation and language tests. Test at 100%, 125%, 150% and 200% with both themes. Record at least 60 nested switches at 200%, errors, USER/GDI trends and timing. No mismatched pages, lost input, unexpected writes or error 1400 allowed. Record untested combinations and obtain owner confirmation before closure. Keep unrelated observations separate (YARA wrapping, skipped file search, dashboard web surface unavailable). No release authorization implied.

## Checkpoint log

| Date | Agent / revision | Completed and evidence | Open / next |
|---|---|---|---|
| 2026-12-22 | Codex · 41d698f | Owner logs, screenshot, source paths and resource keys checked locally | P06 capture first failing child. P08 can start with fallback tests. No Windows reproduction yet. |
| 2026-12-22 | Codex · P06 | Matched 1400 to native selection. Added request and completion logging without reading input values. | First failing child unconfirmed. Capture ShellTabs events on Windows. |\n| 2026-12-22 | Codex · P07 | Cancellable Shell selection prepares the requested visible subtree parent first. Added production page fixture, Info shortcuts and 64 selections. | Windows execution pending. No registry or shell writes exercised. |\n| 2026-12-22 | Codex · P08 | Unified settings, startup and toolbar. Kept legacy preference separately. EN baseline with VN/CN overlays. | Verify saved language round trip, hidden pages and live dashboard. |
| 2026-12-22 | Codex · P09 | Dashboard follows the native language even while paused. New C# tests cover saved preferences and Shell controls. | Verify branch workflow and record result. |
| 2026-12-22 | Codex · 944f730 | Windows run 51032449812 passed 47 tests and packaging. Expanded coverage to pivot clicks, eight Registry options and seven simulated Explorer actions. | Check follow-up workflow before acceptance. |
| 2026-12-22 | Codex · a436941 | Run 51032976239 failed the new footer overlap assertion during a language change. | Measure the footer and editor in the same layout pass and rerun the unchanged assertion. |\n| 2026-12-22 | Codex · 96de7cb | Run 51033258019 passed 47 core tests, including 64 nested pivot clicks across two widths. ZIP verified. | Capture physical Windows results. No merge or release. |
