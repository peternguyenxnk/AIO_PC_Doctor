# Language Audit — EN / VI / zh-Hans priority

> Owner rule (2026-12-22): audit the whole app proactively; do not wait
> for owner screenshots per area. Priority languages: English (default),
> Vietnamese, Simplified Chinese. Other UI languages fall back to English
> across the application. Keep the legacy preference in settings.

## P08 · Test branch evidence

All 20 selector mappings were checked against their labels. The Windows test round-trips all 28 saved codes and checks the English fallback resources. Blank or missing VN/CN entries use English. Dashboard fixtures cover live switching, unsupported inputs, paused samples and search. Simplified Chinese uses the English health explanations where only English and Vietnamese data exist. The standalone demo remains Vietnamese. Real-time language switching across every native dialog and every DPI is still pending. See [checkpoint](BUILD_119_REPAIR.md).

## Mechanism checklist (root causes, fix once)

- [x] Sidebar main menu: EN/VI/zh (SidebarNav GroupZh/TitleZh/DescZh)
- [x] Hero subtab pills: EN/VI/zh (HeroBannerBar.GetSubTabLabel)
- [x] About panels: re-render on language switch (RefreshLanguage in Translate)
- [x] About search row: placeholder/count/Clear/Find next EN/VI/zh
- [x] Shell & Fonts designer tabs: I18n entries VI/zh
- [x] Playbooks tooltips: resolve at display time (Rule 15)
- [x] Context-menu verbs: labels re-register on switch, EN/VI/zh
- [ ] Ctrl+K entries: verify EN/VI/zh + refresh on switch
- [ ] Other panels' tooltips: same display-time pattern as Playbooks
- [ ] List/table columns built at construction (Execution Control etc.):
      repopulate or relabel on language switch
- [ ] About sections with empty VI/zh body: translate (fallback is EN)
- [ ] Status-bar / toast / MessageBox strings: EN/VI/zh audit
- [ ] Overview dashboard (locked): verify language follows header toggle

## Verification

For each sidebar hub: switch EN -> VI -> zh -> EN without restart;
screenshot header, sidebar, hero pills, About tab, one tooltip.
Any frozen English in VI/zh is a defect; log in ISSUE_LOG.md.

---
Documentation standard: clear positioning, honest status, highlights,
Mermaid architecture — see docs/DOCUMENTATION_STANDARD.md.

## Full audit 2026-12-22 12:17 (owner request: all tabs, banners, descriptions)
Checked staged sources for hardcoded Text, vn ternaries, frozen rows.
- Sidebar: EN/VI/zh done. Hero pills: EN/VI/zh done. About: re-render done.
- CIS rows: RefreshLanguage added. Toggle catalog: 24 entries added.
- Hardcoded status fixed: startup EmptyText, network scan status (EN/VI,
  zh via I18n table fallback until entries added).
- Remaining: ExecutionControl descriptions zh + repopulate, Playbooks
  detail text EN, Ctrl+K entries, other panels RefreshLanguage wiring,
  MessageBox/toast strings, empty VI/zh About bodies.
Verification: every hub EN -> VI -> zh -> EN, no restart, screenshot.

## 2026-12-22 fix pass (code-confirmed, screenshot pending)
- Root cause: RefreshAboutLanguages existed but was never called in Translate(); now called at end.
- Fixed by hub: Compliance CIS rows, About pages all hubs, Network Monitor/URL/IP, Playbooks, Execution Control (Invalidate).
- Locked header untouched.
- Screenshot sequence needed: each hub EN -> VI -> zh -> EN without restart, build stamp newer than fix.

## 20 languages fallback (2026-12-22)

**Historical behavior in build 119.** See [P08](BUILD_119_REPAIR.md) for current fallback behavior.
EN/VI/zh full. Other 17: legacy designer strings translated, code-built panels fallback EN clearly (I18n.Pick returns en). No mixed VI/zh leak.
