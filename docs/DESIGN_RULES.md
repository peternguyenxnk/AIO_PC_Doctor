# Design rules · AIO_PC_Doctor

Owner decision 2026-12-22: the Dashboard **Overview is the reference standard and is locked** — do not redesign it; improve only with certainty and evidence. Every other panel must match Overview's spacing discipline instead of cramming controls until text is lost.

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

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](../docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
