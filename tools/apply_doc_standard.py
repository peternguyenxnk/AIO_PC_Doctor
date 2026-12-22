#!/usr/bin/env python3
"""Append the documentation-standard footer to every project .md file.

Idempotent: files already carrying the marker are skipped. Generated
inventory and license texts are exempt. Run from anywhere; the project
root is derived from this script's location.
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MARKER = "Documentation standard: clear positioning"
EXCLUDE = {"ui-demo/inventory.md"}


def footer(md: Path) -> str:
    rel = Path("docs/DOCUMENTATION_STANDARD.md")
    try:
        target = Path("../" * len(md.relative_to(ROOT).parts[:-1])) / rel
    except ValueError:
        target = rel
    link = target.as_posix() if md.parent != ROOT else "docs/DOCUMENTATION_STANDARD.md"
    return (
        "\n---\n\n> Documentation standard: clear positioning · honest status · "
        f"highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md]({link}). "
        "Feature changes update README in the same commit.\n"
    )


def main() -> int:
    changed = []
    for md in sorted(ROOT.rglob("*.md")):
        rel = md.relative_to(ROOT).as_posix()
        if rel in EXCLUDE or rel.startswith(".git/"):
            continue
        text = md.read_text(encoding="utf-8", errors="strict")
        if MARKER in text:
            continue
        md.write_text(text.rstrip() + "\n" + footer(md), encoding="utf-8")
        changed.append(rel)
    print(f"doc standard footer: {len(changed)} file(s) updated")
    for rel in changed:
        print(f"  {rel}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
