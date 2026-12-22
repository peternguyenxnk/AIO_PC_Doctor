# Design rules · AIO_PC_Doctor

> Read `docs/ISSUE_LOG.md` first: every past defect, root cause, and the rule preventing recurrence.

Owner decision 2026-12-22: the Dashboard **Overview is the reference standard and is locked** — do not redesign it; improve only with certainty and evidence. Every other panel must match Overview's spacing discipline instead of cramming controls until text is lost.

## Complete audit rule (owner 2026-12-22)

Every feature wave, audit all, miss nothing: static (empty catch, async void, cross-thread check false, Sleep/DoEvents, Process/WebClient dispose+TLS1.2+, dead code, secrets, TODO), architecture (MainForm god object split by hub, services layer), tests (regression per bug, populated cold, language/theme/DPI matrix), performance (startup phases, handle/GDI, switch ms, memory), security (TLS, checksum, registry backup/undo, admin gates), UX (contrast both themes, 100/125/150/200%, narrow, keyboard, tooltips EN/VI/zh), docs/README/issue log/checkpoint, CI build/tests/ZIP smoke/artifact, device evidence before Done. Report counts, severity, root cause; never claim 100% without evidence.

## Non-negotiable rules

1. **No cramming.** If content does not fit, wrap, scroll or paginate — never shrink row height, font or padding below the tokens below to force a fit.
2. **Row height derives from font.** Any list/table row is at least `Font.Height + 8` device px, computed at runtime after theming and on DPI change (see `MainForm.NormalizeListBoxItemHeights`). Designer-fixed `ItemHeight` values are forbidden as the final word.
3. **Measured, not assumed.** Labels/buttons allocate measured wrapped height (`PanelUi.PreferredTextHeight`); AutoSize labels get `MaximumSize`; the measured bottom of one element drives the next element's top.
4. **Toolbars wrap.** Buttons keep measured size (`PanelUi.MeasuredButtonSize`, min height 34 logical px) and wrap to the next row; primary action first, destructive actions visually distinct, no borderless look-alikes mixed into a bordered row without intent.
5. **Custom paint respects text rects.** Dividers, pills and decorations are positioned from measured text rectangles, never at fixed offsets that can cross glyphs (HeroBannerBar divider sits between description bottom and pill top).
6. **Ellipsis only with escape.** Truncated text needs a tooltip or detail view; counts are shown once, not duplicated ("261 shown" + "261" is a defect).
7. **Tokens.** Page padding 20, section gap 20, row 52, row gap 8, header 12pt (General standard, owner 2026-12-19). Logical px are scaled once by form AutoScale (Dpi); do not double-scale with `Draw.SI` in ctor-set values.
8. **Verify at 100% / 125% / 150% scaling** and narrow window width before calling a panel done; record screenshots as evidence in CHECKPOINT.md. `PanelUi.AuditGeometry` log lines are defects to fix, not noise.

## Known display defects fixed 2026-12-22

- Shell & Fonts lists (desktop entries, Run keywords, system variables, fonts): items overlapped vertically — designer `ItemHeight=21` vs themed font. Fixed by runtime normalization (rule 2).
- Hero banner: divider line struck through the description text. Fixed by moving the divider below the description rect (rule 5).

## Still open (needs Windows evidence)

- Playbooks toolbar: mixed bordered/borderless buttons and clipped top borders in the wrapped row — align to rule 4 after a Windows screenshot at known scaling.
- Fonts tab duplicate count label (rule 6).
- Full 12-group feature verification per the Windows checklist; no feature is "working" without a marked Pass + evidence.

## Owner lock / fix protocol (2026-12-22)

- Owner comment `<feature path>: Done` locks that feature's UI and behavior hard: no redesign, no refactor, no drive-by changes. Locked so far: Overview dashboard.
- Owner comment `<feature path>: please fix ...` means fix exactly the stated issue, scoped to that feature, without affecting other parts. Shared-mechanism fixes must prove other locked/unaffected areas are unchanged.

## Planned: theme + language segmented select (owner approved 2026-12-22)

- Segmented pill toggles, 48px tall, labelled groups, 30px separation, wrap on narrow width.
- Theme: Soft Light (warm off-white `#F4F1EA`, card `#FBF9F4`, muted slate accent `#5B7A99`) / Dark. No pure-white light theme (glare).
- Language: EN (default) / VI / 简体中文 as the three main languages.
- Scope: Settings/sidebar only; Overview remains locked.

## Locked: About Overview page revision (owner Done 2026-12-22)

Sample implemented at `ui-demo/about-overview.html` and locked hard per owner lock protocol: no redesign or drive-by changes. Port into the app must preserve this spec exactly.

Content constraints (mandatory, from original image):
- Keep structure and technical figures unchanged: About Overview; Machine summary cards (8 cards, cores/threads, GiB = 2^30 bytes, 512 GB -> ~476 GiB, Not exposed); Health score and health cards (start 100, PASS/WARN/CRIT, <15% warn, <10% critical, battery <80%, driver errors, SMART); Shortcut widgets (Benchmark/Diagnostics, YARA, Restore/Undo, Network, Security Posture).
- Never alter figures, warning thresholds, or invent specs.
- "Not exposed" explanation becomes its own note block at the end of Machine summary cards, not a sub-point of GiB.

Theme tokens via `data-theme`:
- `soft-light` (Warm Paper, default): --bg #F4F1EA, --surface #FCFBF7, --text #1C211F, --muted #5C6460, --border #DDD6C7, --accent #3F627E.
- `forest-dark` (Forest Slate Dark): --bg #141A18, --surface #1D2623, --text #E6ECE9, --muted #9AA7A1, --border #2C3A35, --accent #6B9AC4.
- PASS/WARN/CRIT badges: muted high-contrast backgrounds on both themes, no neon in Dark.

Layout/technical:
- Typography "Inter","Segoe UI",system-ui,-apple-system,sans-serif; no default link-blue H2; `font-variant-numeric: tabular-nums` for all figures/units.
- Anti-overflow: container max-width 960px, margin 0 auto, box-sizing border-box, overflow-wrap anywhere; no right-edge clipping at 1366x768 and 1920x1080.
- Each main section in a 12px-radius card, 1px solid var(--border); "How to read them" in callout with left --accent border; 6 shortcut widgets in a tidy grid.
- Compact toggle at top switching Warm Paper / Forest Slate Dark, persisted in localStorage.

Deliverables when built: complete HTML+CSS+light JS (no heavy libraries; state clearly if React/Tailwind), short change list vs original image, responsive + contrast checklist for both themes at 1366x768 and 1920x1080.

## Locked: About pages, all groups (owner Done 2026-12-22)

Final sample `ui-demo/about-final.html` is the presentation template for every group's About page: search row, section cards, 960px anti-overflow column, headings in text color (never link blue), muted PASS/WARN/CRIT badges, "How to read them" callout, shortcut grid, Warm Paper / Forest Slate Dark, EN (default) / VI / zh-Hans. Native renderer `Controls/AboutPanel.cs` mirrors it within RichTextBox limits (heading color, 960px column, paragraph spacing, bold lead-ins, badge tokens). Locked hard: no redesign or drive-by changes; content figures/thresholds unchanged.

## Wrapped toolbars reserve their full height (owner 2026-12-22)

A wrapping toolbar must report its true multi-row height to layout (`PanelUi.Toolbar` is AutoSize/GrowAndShrink inside an AutoSize table row). Fixed-height rows for wrapping content are forbidden: the next control covers row 2. Verify every toolbar at narrow width with the longest language (VI/zh labels) — if it wraps, all rows stay fully visible, nothing covered, nothing clipped.

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](../docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
