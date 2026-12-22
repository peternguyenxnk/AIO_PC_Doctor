# Change log

## 2026-12-22 · P01–P05 responsiveness review

- P01 guards catalog construction, releases the hover timer and records selection time, USER/GDI objects, handles and private memory. Native failures include their error code.
- P02 indexes controls once per translation and defers hidden workspace appearance updates until selection. Theme and language have separate timing labels.
- P03 retains all tab objects and delays help text formatting and Overview performance counters until needed.
- P04 uses the owning tab strip for nested captions. Settings columns use their layout manager and the YARA process card reserves its measured minimum.
- P05 reads existing shortcut targets via Windows Script Host and queries the documented partition properties. Destructive actions are outside the test scope.
- Windows validation pending on the affected machine at 200% scaling. Exercise Settings, Integrator, YARA, General and nested tabs. Compare resource trends and timings across repeated switches, and check input, language and scan state. The CI fixture exercises a small WinForms surface, not the full application.
- References [GUI resources](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getguiresources), [MSFT_Partition](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-partition), [shortcut automation](https://learn.microsoft.com/en-us/troubleshoot/windows-client/admin-development/create-desktop-shortcut-with-wsh).

## Display fixes + design rules (2026-12-22, Windows verification pending)

- Fixed vertically overlapping list items in Shell & Fonts (desktop entries, Run keywords, system variables, fonts): designer `ItemHeight=21` no longer overrides the themed font; `MainForm.NormalizeListBoxItemHeights` derives row height from `Font.Height + 8` after theming and on DPI change.
- Fixed HeroBannerBar divider striking through the description text (moved below the description rect).
- Fixed MoonList stale row heights (Hosts entries and all 12 MoonLists): `RefreshItemHeights` re-runs MeasureItem on font change, handle creation, theming and DPI change; designer `ItemHeight=21` on 6 lists is superseded at runtime.
- Added `docs/DESIGN_RULES.md`: Dashboard Overview locked as the reference standard; no-cramming, measured-height, toolbar-wrap and 100/125/150% verification rules.
- Still open: Playbooks toolbar mixed button styles/clipped borders, Fonts duplicate count label, full feature verification on Windows.
- General toggle catalog now has its own left-sidebar hub (SYSTEM & APPS → General/Chung, Windows glyph) instead of being buried as a subtab pill under System Tweaks; Advanced remains UNSAFE_MODE-gated inside it. Hero subtab labels for General/Advanced added (EN/VI).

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

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
