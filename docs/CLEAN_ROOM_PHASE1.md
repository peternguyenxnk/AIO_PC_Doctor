# Clean-room phase 1: assets, translations, and text

This phase preserves the current user interface, design, layout, colours,
typography, navigation, and feature behaviour. It replaces provenance, not the
product experience.

## Frozen reference

- Backup branch: `backup/cleanroom-phase1-20261221`
- Reference commit: `8e60e678129d1166a124344032f174a1c9cb2a7b`
- Working branch: `cleanroom/phase1-assets-i18n`
- Pending compile fixes included: `Typography.Weight.Bold` and the CoreTests
  `System.IO.Compression.FileSystem` reference.

## Rules

1. Keep every existing feature and click path.
2. Keep the current UI/design exactly; screenshot approval is required before
   merge.
3. Replace upstream-derived assets, translations, and text from independent
   specifications and official sources. Do not rename or lightly paraphrase
   copied material and call it clean.
4. Keep GPL-3.0 attribution while any GPL-derived part remains.
5. Record provenance for every replacement: author, source, license, and
   verification.
6. Third-party trademarks and components keep their own notices.

## Phase 1 batches

1. Documentation and FAQ text, plus license/attribution clarity.
2. Feed catalog and application icons, preserving schema, tags, file names,
   dimensions, and layout.
3. Templates, preserving file names, JSON keys, and silent-configuration
   semantics.
4. Registry/batch/hosts payloads, preserving resource names and apply/undo
   behaviour, with VM verification for each pair.
5. Flags, logo, font provenance, and translation resources, preserving the
   language picker and fallback behaviour.

No batch may claim the project is clean or change the project license. That
decision belongs to the final provenance audit after the application shell,
core logic, translations, text, and assets have all been replaced.

## Progress note — 2026-12-21

Feature parity audit completed: code and UI totals reconciled at 152 entries
in 12 groups. PDF Tools entries and stale text were removed from inventory,
demo data, README and localization; Wi-Fi Optimizer entry 078 now describes
its current sub-tabs. About fallback mappings cover system history, network
monitor and alerts/audit. The after-every-edit parity rule, PR checklist and
CoreTests gate now guard against silently lost features. Assets, flags, fonts, feed catalog and the 28 translation files were the
next phase-1 batch (see below); the project is not yet clean and GPL-3.0
attribution remains required.

## Progress note — 2026-12-21 (assets, catalog, translations)

Replaced in one batch, preserving UI/layout and the 152-feature parity
total: 28 flag images and the logo redrawn programmatically at the same
display sizes; 103 feed icons replaced with original initial-letter tiles
(no third-party logos); `images/feed.zip` replaced by a text manifest and
the loader now fetches per-icon files with placeholder fallback; the
unused Poppins binary removed (UI typography already uses Segoe UI) with a
notice in `LICENSES/`; feed catalog rewritten against publisher download
locations (98 entries, schema unchanged) and portable-apps manifest
completed to match the UI catalog; 25 derivative translation files emptied
and removed from selection, EN/VI/zh-Hans kept with rewritten long strings,
key/placeholder parity restored (696 keys each) and EN fallback merging.
Registry/batch/hosts script payloads remain pending (batch 4, VM apply/undo
verification). CI and real-app screenshot approval are still required
before merge; GPL-3.0 attribution remains required.
