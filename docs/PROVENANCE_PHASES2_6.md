# Clean-room provenance: status at Phase 1 head and Phases 2–6 plan

> Batch E update (2026-12-21, head `13c9e832`): the 10 remaining
> `new173-rewrite-review` files (six `AboutContent*`, 
> `CopyQueueAboutContent.cs`, `TroubleshootCatalog.cs`,
> `ui-demo/inventory.md`, `ui-demo/source-data.js`) were reviewed
> against the old baseline `backup/cleanroom-phase1-20261221`
> (`8e60e678`). The About/catalog text is project-original
> EN/VI/zh-Hans material (the only "Optimizer" mentions are the
> Wi-Fi Optimizer feature and the TCP Optimizer catalog entry);
> inventory/source-data now trace **152 entries in 12 groups** plus
> the 3 shared Ctrl+K pages. They are reclassified
> `new173-reviewed-original-pending-verification` — reviewed, not
> proven clean: CI, VM, screenshot and the final similarity audit
> still apply. Three guidance-only troubleshoot entries were raised
> to risk 3 so they can never run. GPL-3.0 with Optimizer/hellzerg
> attribution remains; the proprietary target license does **not**
> apply.
>
> Manifest at `13c9e832` (525 files): phase1-replaced/audited 205,
> rewritten-pending-ci-vm-screenshot 85, new173-keep-after-decoupling
> 97, new173-keep 53, derivative-remaining 51 plus 3 Phase-1-edit-only
> (`MainForm.cs`, `FirstRunForm.cs`, `OptionsHelper.cs`),
> exact-upstream-remaining 4 (`LICENSE`, embedded
> `Newtonsoft.Json.dll`, `App.config`, `Settings.settings`),
> the 5 former unknown files reviewed-original pending
> verification, added-after-baseline 11,
> added-cleanroom-pending-ci 1, and the 10 Batch E reviewed files.
> Remaining blockers to 100%: rewrite the 54 derivative files
> (incl. `MainForm.Designer.cs`/`MainForm.resx`/`Program.cs` and
> ByteSize), delete/replace the 3 non-LICENSE exact files, decouple the 97 keep-after-decoupling files
> from derivative types, add the missing NuGet MIT/Microsoft notice
> texts, record UniKey GPL source availability, then CI + VM +
> screenshot proof, an independent similarity audit, legal review,
> and a fresh-history clean release. The sections below are the
> historical Phase 1 audit (`ad26023`) and phase plan; counts there
> are superseded by this update and by
> `docs/provenance/PROVENANCE_MANIFEST.csv`.

> Batch C update (2026-12-21): cards, MoonTabs/ModernTabControls,
> MainForm.ModernTabs, SidebarNav, TipBubble, ColorPicker and
> ColorHelper were rewritten with unchanged API/layout/navigation;
> AppCard/ToggleCard `.resx` shells were replaced, shrinking the
> exact-upstream allowlist from 6 to 4 paths. Feature parity remains
> 152 entries in 12 groups. GPL-3.0 and upstream attribution remain
> pending CI, VM and screenshot verification.
>
> Batch A/B update (2026-12-21): long EN/VI/zh-Hans text was reworded
> with 696-key parity; seven dialogs and four control leaves were
> rewritten with unchanged API/layout; nine exact-upstream `.resx`
> shells were replaced, shrinking the exact-upstream allowlist from
> 15 to 6 paths. The baseline list has 166 paths but 159 unique blob
> SHAs (eight shells shared one blob), and CoreTests now pins 159.
> Feature parity remains 152 entries in 12 groups. Dead
> Sub/Splash/FileUnlock form code remains recorded for deletion in a
> deletion-capable step. GPL-3.0 and upstream attribution remain.

Audit date: 2026-12-21. Tree audited: `cleanroom/phase1-assets-i18n`
head `ad26023`. Method: full tree listing (518 files, 11,445,437 bytes)
compared by git blob SHA against the 2026-12-21 baseline inventory
(`docs/provenance/baseline-inventory-20261221.csv`, 512 files) and the
Phase 1 table (`docs/PROVENANCE_PHASE1.csv`, 210 rows). The per-file
result is `docs/provenance/PROVENANCE_MANIFEST.csv`; regenerate it with
`scripts/generate_provenance_manifest.py` after every batch. The
CoreTests gate fails while manifest and tree disagree, if a new
byte-identical upstream file appears, if a NuGet package lacks a notice
in `docs/THIRD_PARTY_NOTICES.md`, or if the 152-feature / 12-group
parity totals move.

This is an engineering audit, not legal advice. **The project remains
GPL-3.0 with Optimizer/hellzerg attribution** (see `LICENSE` and
`docs/LICENSE_AND_ATTRIBUTION.md`) until Phase 6 proves the tree clean.
The proprietary target license must not be applied to the current
mixed tree.

## Where the tree stands

| Classification | Files | % files | Bytes | % bytes |
|---|---:|---:|---:|---:|
| Phase 1 replaced/audited, pending CI + VM + screenshot | 206 | 39.8% | 1,661,685 | 14.5% |
| Derivative-path, still to rewrite (Phases 2–4) | 124 | 23.9% | 2,484,309 | 21.7% |
| Still byte-identical to upstream | 15 | 2.9% | 820,294 | 7.2% |
| New-vs-upstream, dependency audit (Phase 5) | 164 | 31.7% | 6,362,647 | 55.6% |
| Same-basename unknown, still to check | 5 | 1.0% | 72,871 | 0.6% |
| Added after baseline (docs/notices/scripts) | 4 | 0.8% | 43,631 | 0.4% |
| **Total** | **518** | **100%** | **11,445,437** | **100%** |

Phase 1 genuinely cleared the asset layer: of 166 byte-identical
upstream files, 151 were replaced in place (flags, feed icons, logo,
scripts, templates, catalog, 25 translation stubs). Only 15 exact
files remain, and 11 of them are small `.resx` shells.

**Correction to the Phase 1 table:** `docs/PROVENANCE_PHASE1.csv` lists
`Forms/MainForm.cs` (372,784 bytes), `Forms/MainForm.Startup.cs`,
`Forms/FirstRunForm.cs`, and `OptionsHelper.cs` as "Phase 1
replacement/support file / replaced". They were only edited during
Phase 1 (header/footer, selectors, payload refresh); they are
derivative-path files and are counted above as still to rewrite in
Phase 2/3. The manifest generator hard-codes this correction so the
overstatement cannot return.

### The 15 still-exact files

`LICENSE` (GPL-3.0, kept deliberately until Phase 6),
`AIO_PC_Doctor/Newtonsoft.Json.dll` (721,320 bytes; the project
already references Newtonsoft.Json 13.0.4 from NuGet, but the DLL is
still an `EmbeddedResource` in the csproj — removal needs the csproj
entry and the runtime extraction path checked together),
`AIO_PC_Doctor/App.config`, `AIO_PC_Doctor/Properties/Settings.settings`,
and 11 `.resx` files (`Controls/AppCard.resx`, `Controls/ToggleCard.resx`,
`Forms/AboutForm.resx`, `Forms/FileUnlockForm.resx`,
`Forms/HelperForm.resx`, `Forms/HostsEditorForm.resx`,
`Forms/InfoForm.resx`, `Forms/StartupPreviewForm.resx`,
`Forms/StartupRestoreForm.resx`, `Forms/SubForm.resx`,
`Forms/UpdateForm.resx`). The CoreTests allowlist contains exactly
these 15 paths and may only shrink.

## Phase 2 — application shell and navigation (not started)

Derivative-path files that form the shell: `Forms/MainForm.cs`,
`Forms/MainForm.Designer.cs` (495,720 bytes, the single largest
derivative file), `Forms/MainForm.resx`, `Forms/MainForm.Startup.cs`,
`Forms/MainForm.Apps.cs`, `Forms/MainForm.Cleaner.cs`,
`Forms/MainForm.DiskActivity.cs`, `Forms/MainForm.FileHandles.cs`,
`Forms/MainForm.ModernTabs.cs`, `Forms/MainForm.Registry.cs`,
`Forms/FirstRunForm.cs` + Designer, `Controls/SidebarNav.cs`,
`Controls/StartupCard.cs`, `Controls/ToggleCard.cs`,
`Controls/AppCard.*`, `Controls/ModernTabControls.cs`,
`Controls/MoonTabs.cs`, `Controls/TipBubble.cs`,
`Controls/ActivityList.cs`, `Controls/ColorPicker.cs` (third-party
origin, see notices doc), `Theme/ThemeManager.cs`, `Program.cs`,
`Properties/Resources.Designer.cs`, `Properties/Resources.resx`, plus
the 11 exact `.resx` shells and `App.config`/`Settings.settings`.

Rules: rebuild from the approved design system, keep the 152-feature
menu tree and click paths, keep About first-left per group without
auto-open, screenshot proof per screen at EN/VI/zh-Hans and DPI
100/125/150% before merge. New Peter-side panels (Overview, YARA,
CIS, SecureErase, CopyQueue, …) are kept and re-hosted on a new
service layer instead of derivative helpers — see Phase 5 verdicts
for which panels are coupled to which derivative types.

## Phase 3 — core logic and automation (not started)

`Utilities.cs`, `SilentOps.cs`, `Forms/MainForm.Integrator.cs`,
`Forms/MainForm.Options.cs`, `OptionsHelper.cs`, `CleanHelper.cs`,
`UWPHelper.cs`, `IndiciumHelper.cs`, `NetworkMonitor.cs`,
`CoreHelper.cs`, the remaining derivative helpers, and
`ByteSize/*.cs` (third-party origin; replace or restore verified
attribution). Each tweak is rewritten from Microsoft documentation or
observed Windows behaviour with backup, undo, and read-back
verification; the upstream tweak table, grouping, internal names, and
descriptions are not copied. Registry/batch/hosts payloads were
already replaced in Phase 1 and stay, subject to VM apply/undo proof.

## Phase 4 — text and translations (partly done)

Done in Phase 1: 25 derivative translations emptied and removed from
selection; EN/VI/zh-Hans kept with rewritten long strings and
696-key parity; FAQ, feed catalog, templates rewritten. Remaining:
short UI strings in EN/VI/zh-Hans that still track upstream wording,
`I18n.cs` (387 KB, new file but the string table needs a line-by-line
provenance pass), `AboutContent*.cs`, `TweakDescriptions.cs`,
`FeatureDescriptions.cs`, `TroubleshootCatalog.cs`, README (which
also still lacks an explicit Optimizer/hellzerg attribution line —
add one while GPL parts remain), and the 5 same-basename-unknown
docs. About content must keep covering every workspace in
EN/VI/zh-Hans in the same change as any feature work.

## Phase 5 — the 173 new-vs-upstream files (audit in this change)

All 173 baseline-new files are still present; 9 were already audited
in Phase 1, leaving 164. `docs/provenance/NEW173_DEPENDENCY_AUDIT.csv`
records, per file, which derivative-path types it references and a
verdict: `keep` (no derivative coupling found), `keep-after-decoupling`
(new logic coupled to derivative shell/core types; keep the logic,
replace the dependency in Phase 2/3), or `rewrite-review` (text/data
that may track upstream wording or structure). Verdicts: **98 keep-after-decoupling** (3.69 MB — new panels/helpers calling derivative shell/core types; most-referenced: `Typography` in 52 files, `ThemeManager` 50, `FluentButton` 42, `Palette` 42, `OptionsHelper` 41, `Hardware` 35, `MoonTabs` 33, `Utilities` 30, `Options` 28, `MainForm` 21), **53 keep** (0.86 MB, no derivative reference found), **13 rewrite-review** (1.83 MB of text/data: `I18n.cs`, six `AboutContent*` files, `TweakDescriptions.cs`, `FeatureDescriptions.cs`, `TroubleshootCatalog.cs`, `CopyQueueAboutContent.cs`, `ui-demo/inventory.md`, `ui-demo/source-data.js`), and 9 already audited in Phase 1. The deepest single coupling is `SystemTuningHelper.cs` with 324 calls into derivative `Utilities` — Phase 3 must give it a new core API or rewrite those calls. No new file mentions hellzerg or PDFsharp; every "Optimizer" mention in the 173 is the Wi-Fi Optimizer feature name.

A reference scan proves coupling, not cleanliness: a `keep` verdict
means no derivative type reference and no upstream-identical blob was
found; copied text or renamed code inside a new file is only ruled
out by the Phase 4/6 text review.

## Phase 6 — verification and license change (blocked)

Blockers to the proprietary target license, in order:

1. Phases 2 and 3 rewrites (124 derivative files, 2.48 MB) — the
   shell and core are untouched so far; this is the bulk of the work
   and the regression risk.
2. The 15 exact files, including the embedded Newtonsoft.Json.dll
   and the `.resx` shells (`LICENSE` itself is replaced last).
3. Phase 4 text pass over `I18n.cs`, About/descriptions, README
   attribution.
4. Phase 5 decoupling of coupled new files; no new file may keep
   calling derivative helpers in the clean tree.
5. Third-party closure: MIT/Microsoft notices for the 11 NuGet
   packages, ByteSize/ColorPicker resolution, UniKey GPL source
   availability (see `docs/THIRD_PARTY_NOTICES.md`).
6. Independent final audit: blob/string/asset similarity scan
   against upstream, complete per-file provenance manifest, and a
   legal review. Only then may `LICENSE` change.
7. Git history: the current history contains GPL material; the clean
   release needs a new repository or a fresh history, not just file
   deletions on this branch.
8. Product proof at every phase: CI green, 152/12 parity gate,
   VM apply/undo for payloads, and real-app screenshot approval.
   CI green alone never proves the UI.

## Honest progress estimate

Phase 1 is about 90% done (replacements landed; CI, VM apply/undo,
and screenshot approval still pending, plus the Newtonsoft DLL
cleanup). By files, 39.8% of the tree is
provenance-cleared pending that verification, but only 14.5% by
bytes, and the hardest work — shell and core rewrite — has not
started. Overall clean-room programme: **about 35%**. Anyone quoting
a higher number is counting the 173 unaudited new files as clean,
which this audit does not.
