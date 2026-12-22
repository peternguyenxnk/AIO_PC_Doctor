# Dashboard reference

Start at the [project hub](../README.md). Open [index.html](index.html) locally to inspect the Vietnamese fixture view. No browser-only action collects machine data. Online release checks are gated. The main application embeds the body shell, [shared template](dashboard.js), [styles](styles.css) and [live adapter](live.js). The preview uses [sample behavior](overview.js), [navigation](app.js) and the generated catalog instead.

[Inventory](inventory.md) contains the screen-level count and source references. [Extractor](extract.py) rebuilds both generated files from explicitly named source paths. Review its source ranges and dynamic labels after C# changes. Keep the preview keys and native allowlist aligned and rerun the [fixture test](../scripts/dashboard-test.cjs). The Windows comparison protocol is in the [dashboard guide](../docs/DASHBOARD.md).

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](../docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
