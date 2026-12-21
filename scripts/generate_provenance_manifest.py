#!/usr/bin/env python3
"""Regenerate docs/provenance/PROVENANCE_MANIFEST.csv for AIO_PC_Doctor.

Reads only file bytes (git blob SHA-1) plus two recorded baselines:
  docs/provenance/baseline-inventory-20261221.csv  (512-file audit)
  docs/PROVENANCE_PHASE1.csv                       (Phase 1 replacements)
and, when present, docs/provenance/NEW173_DEPENDENCY_AUDIT.csv.

It never executes repository code. Run from the repository root after any
batch that adds, removes, or replaces files; the CoreTests provenance gate
fails while the manifest and the tree disagree.

Usage: python3 scripts/generate_provenance_manifest.py [repo_root]
"""
import csv
import hashlib
import os
import sys

# Files Phase 1 only edited. PROVENANCE_PHASE1.csv lists them as
# "Phase 1 replacement/support file", but they are derivative-path files
# that still have to be rewritten in Phase 2/3; do not count them cleared.
PHASE1_EDITED_NOT_REPLACED = {
    "AIO_PC_Doctor/Forms/MainForm.cs",
    "AIO_PC_Doctor/Forms/MainForm.Startup.cs",
    "AIO_PC_Doctor/Forms/FirstRunForm.cs",
    "AIO_PC_Doctor/OptionsHelper.cs",
}

SKIP_DIRS = {".git", "bin", "obj", "packages", ".vs", "TestResults"}


def blob_sha(path):
    data = open(path, "rb").read()
    return hashlib.sha1(b"blob %d\0" % len(data) + data).hexdigest(), len(data)


def phase_for(path, classification):
    if path == "LICENSE":
        return "6 (keep GPL-3.0 until final audit)"
    if path == "AIO_PC_Doctor/Newtonsoft.Json.dll":
        return "1 blocker (delete; NuGet reference already used)"
    if classification.startswith("phase1"):
        return "1 done, pending CI/VM/screenshot"
    if classification.startswith("new173"):
        return "5 (dependency audit)"
    if classification.startswith("added"):
        return "audit on arrival"
    if any(s in path for s in ("/Forms/", "/Controls/", "/Theme/",
                               "/Properties/")) or path.endswith(
            (".resx", "Program.cs", "App.config", ".settings")):
        return "2 (shell/navigation rewrite)"
    if path.endswith((".md", ".json", ".txt")) and "/" not in path.strip("/"):
        return "4 (text rewrite)"
    return "3 (core rewrite)"


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    prov = os.path.join(root, "docs", "provenance")
    baseline = {}
    with open(os.path.join(prov, "baseline-inventory-20261221.csv"),
              newline="", encoding="utf-8") as fh:
        for row in csv.DictReader(fh):
            baseline[row["path"]] = row
    exact_shas = {r["blob_sha"] for r in baseline.values()
                  if r["classification"].startswith("Upstream exact")}
    phase1 = {}
    p1_path = os.path.join(root, "docs", "PROVENANCE_PHASE1.csv")
    if os.path.exists(p1_path):
        with open(p1_path, newline="", encoding="utf-8") as fh:
            phase1 = {r["path"]: r for r in csv.DictReader(fh)}
    verdicts = {}
    dep_path = os.path.join(prov, "NEW173_DEPENDENCY_AUDIT.csv")
    if os.path.exists(dep_path):
        with open(dep_path, newline="", encoding="utf-8") as fh:
            verdicts = {r["path"]: r["verdict"] for r in csv.DictReader(fh)}

    rows = []
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames if d not in SKIP_DIRS]
        for name in filenames:
            full = os.path.join(dirpath, name)
            rel = os.path.relpath(full, root).replace(os.sep, "/")
            sha, size = blob_sha(full)
            if sha in exact_shas:
                cls = "exact-upstream-remaining"
            elif rel in PHASE1_EDITED_NOT_REPLACED:
                cls = "derivative-remaining (Phase 1 edit only)"
            elif rel in phase1:
                cls = "phase1-replaced/audited"
            elif rel not in baseline:
                cls = "added-after-baseline"
            elif baseline[rel]["classification"].startswith("Derivative"):
                cls = "derivative-remaining"
            elif baseline[rel]["classification"].startswith("Unknown"):
                cls = "unknown-remaining"
            elif baseline[rel]["classification"].startswith("New"):
                cls = "new173-" + verdicts.get(rel, "pending-phase5")
            else:
                cls = "was-exact-changed-not-in-phase1-table"
            rows.append({"path": rel, "size_bytes": size,
                         "classification": cls,
                         "phase": phase_for(rel, cls),
                         "blob_sha": sha})
    rows.sort(key=lambda r: r["path"])
    out = os.path.join(prov, "PROVENANCE_MANIFEST.csv")
    with open(out, "w", newline="", encoding="utf-8") as fh:
        writer = csv.DictWriter(
            fh, fieldnames=["path", "size_bytes", "classification",
                            "phase", "blob_sha"])
        writer.writeheader()
        writer.writerows(rows)
    print("wrote %s (%d files)" % (out, len(rows)))


if __name__ == "__main__":
    main()
