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
- [x] Ctrl+K entries: EN/VI/zh (2026-12-23 code pass; entries built
      at open time, so switch-then-open is the refresh path)
- [ ] Other panels' tooltips: same display-time pattern as Playbooks
      (menu-bar, app-hover, startup-sort, Playbooks hover, IpBlock
      done 2026-12-23; remaining panels still to sweep)
- [ ] List/table columns built at construction (Execution Control etc.):
      repopulate or relabel on language switch
- [x] About sections with empty VI/zh body: none found in
      AboutContent.* (2026-12-23 scan); ipBlockTab had no About
      section at all, now added EN/VI/zh. Other workspaces
      without About content still to audit.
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

## 2026-12-23 fix pass A (code-confirmed, screenshot pending)

- Root causes: (1) code-created tabs ipBlockTab/urlFilterTab had no
  JSON key and no Translate(key) fallback, so tab Text was the raw
  key, leaking into hero pills and Ctrl+K; (2) hero pill switch
  covered only 12 pages, the rest fell back to frozen tab Text, and
  pill rects were never recomputed on language switch; (3) Ctrl+K
  IT-Tools/theme/language entries used VI ternaries (zh = EN);
  (4) IpBlockPanel RefreshLanguage was Invalidate-only and its
  strings were EN/VI-only; (5) menu-bar/app-hover/startup tooltips
  froze at construction or lacked zh.
- Fixed: hero cases for every hub page (35) + RefreshLanguage
  recompute called from Translate; ip/url tab Text re-set on switch;
  Ctrl+K entries EN/VI/zh + keywords for ipBlock/urlFilter/
  networkMonitor/dashboard/alerts; IpBlockPanel EN/VI/zh labels,
  status and tooltips re-set in RefreshLanguage; menu-bar zh via
  I18n table (43 entries added incl. Playbooks hover); AppHoverInfo
  zh descriptions + re-walk on switch; ipBlockTab About section
  EN/VI/zh added (none existed). Locked Overview/About
  presentation/header untouched.
- Verification: structural only (brace/paren delta zero, I18n keys
  1907 no duplicates, hero cases 35, no empty About bodies in
  AboutContent.*). No compiler on the paired Mac; CI + Windows
  EN -> VI -> zh -> EN screenshots still required. Remaining:
  other panels' tooltips, list/table columns, status/toast/
  MessageBox audit, Overview language check (locked, verify only).

## 2026-12-23 fix pass B (Playbooks catalog + Hosts backup bar, code-confirmed, screenshot pending)

- [x] Playbook catalog EN/VI/zh full: 15 playbooks, 80 steps
      (65 Step + 15 evidence); title/symptom/step title/detail/
      undo/linked-tool label in all three languages
      (PlaybookHelper TitleZh/SymptomZh/DetailZh/UndoVn/UndoZh/
      NavigateLabelVn/NavigateLabelZh). Panel search matches zh
      title/symptom; kind labels, change-gate/restore/finish
      dialogs, status, verify/rollback text via L3. Toolbar
      buttons + columns already EN/VI/zh via I18n table (keys
      verified in source); RefreshLanguage re-texts and reloads.
- [x] Hosts backup-bar buttons EN/VI/zh: fields
      _hostsBackupB/_hostsRestoreB/_hostsOpenFolderB re-texted +
      tooltips in RefreshHostsStrings on switch (was: locals set
      once via I18n.Pick, no zh entry, frozen). Backup/restore
      dialogs HostsL3 at click time.
- [ ] Windows evidence: EN -> VI -> zh -> EN screenshots of
      Playbooks (list, steps, detail, dialogs) and Hosts backup
      bar (narrow width + 200% DPI, wrapped height reserved).
      Structural checks only so far; no compiler on paired Mac.
