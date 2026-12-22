# Documentation standard · AIO_PC_Doctor

Owner rule (2026-12-22): every Markdown document in this project follows the README standard — **clear positioning, honest status warning, highlights, Mermaid architecture where a flow exists**. A document that cannot state these does not ship.

## The four pillars

1. **Clear positioning** — first paragraph says what this is, who it serves, and what it is not. No vague claims.
2. **Honest status** — pilot/partial/unverified work is labelled as such, with the missing evidence named. Green CI never implies verified runtime behavior. No fake success, no invented values (`N/A` stays `N/A`).
3. **Highlights** — the few capabilities that matter, in a table or short list, each traceable to source or evidence.
4. **Mermaid architecture** — any document describing a flow, pipeline or component relationship includes a Mermaid diagram; text-only flow descriptions are incomplete.

## Maintenance rules

- Every feature addition, removal or behavior change updates `README.md` in the same commit (see README Maintenance rule).
- English is the canonical documentation language; Vietnamese lives in `README.vi.md` and owner chat, not duplicated across docs.
- Generated files (for example `ui-demo/inventory.md`) are exempt from the footer but must state they are generated and name their generator.
- Run `python3 tools/apply_doc_standard.py` after adding a Markdown file; it appends the standard footer idempotently.

```mermaid
flowchart LR
    F["Feature change"] --> R["Update README same commit"]
    R --> D["Docs: positioning · honest status · highlights · Mermaid"]
    D --> C["CI + Windows evidence"]
```

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
