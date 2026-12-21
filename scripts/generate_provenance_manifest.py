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


# Batches A-E rewrote these files with unchanged API/UI; they are not
# proven clean until CI + VM + screenshot verification, so they keep
# their own classification instead of falling back to the baseline
# derivative/new173 verdict on regeneration.
REWRITTEN_PENDING = {
    "AIO_PC_Doctor/ColorHelper.cs",
    "AIO_PC_Doctor/Controls/ActivityList.cs",
    "AIO_PC_Doctor/Controls/AppCard.Designer.cs",
    "AIO_PC_Doctor/Controls/AppCard.cs",
    "AIO_PC_Doctor/Controls/AppCard.resx",
    "AIO_PC_Doctor/Controls/ChoicePainter.cs",
    "AIO_PC_Doctor/Controls/ColorOverrider.cs",
    "AIO_PC_Doctor/Controls/ColorPicker.cs",
    "AIO_PC_Doctor/Controls/FluentButton.cs",
    "AIO_PC_Doctor/Controls/FluentMessageBox.cs",
    "AIO_PC_Doctor/Controls/LayoutPanels.cs",
    "AIO_PC_Doctor/Controls/ListViewColumnSorter.cs",
    "AIO_PC_Doctor/Controls/LockerList.cs",
    "AIO_PC_Doctor/Controls/ModernTabControls.cs",
    "AIO_PC_Doctor/Controls/MoonCheck.cs",
    "AIO_PC_Doctor/Controls/MoonCheckList.cs",
    "AIO_PC_Doctor/Controls/MoonList.cs",
    "AIO_PC_Doctor/Controls/MoonMenuRenderer.cs",
    "AIO_PC_Doctor/Controls/MoonProgress.cs",
    "AIO_PC_Doctor/Controls/MoonRadio.cs",
    "AIO_PC_Doctor/Controls/MoonSelect.cs",
    "AIO_PC_Doctor/Controls/MoonTabs.cs",
    "AIO_PC_Doctor/Controls/MoonToggle.cs",
    "AIO_PC_Doctor/Controls/MoonTree.cs",
    "AIO_PC_Doctor/Controls/SidebarNav.cs",
    "AIO_PC_Doctor/Controls/StartupCard.cs",
    "AIO_PC_Doctor/Controls/TipBubble.cs",
    "AIO_PC_Doctor/Controls/ToggleCard.Designer.cs",
    "AIO_PC_Doctor/Controls/ToggleCard.cs",
    "AIO_PC_Doctor/Controls/ToggleCard.resx",
    "AIO_PC_Doctor/CoreHelper.cs",
    "AIO_PC_Doctor/FeatureDescriptions.cs",
    "AIO_PC_Doctor/Forms/AboutForm.Designer.cs",
    "AIO_PC_Doctor/Forms/AboutForm.cs",
    "AIO_PC_Doctor/Forms/AboutForm.resx",
    "AIO_PC_Doctor/Forms/FileUnlockForm.resx",
    "AIO_PC_Doctor/Forms/HelperForm.Designer.cs",
    "AIO_PC_Doctor/Forms/HelperForm.cs",
    "AIO_PC_Doctor/Forms/HelperForm.resx",
    "AIO_PC_Doctor/Forms/HostsEditorForm.Designer.cs",
    "AIO_PC_Doctor/Forms/HostsEditorForm.cs",
    "AIO_PC_Doctor/Forms/HostsEditorForm.resx",
    "AIO_PC_Doctor/Forms/InfoForm.Designer.cs",
    "AIO_PC_Doctor/Forms/InfoForm.cs",
    "AIO_PC_Doctor/Forms/InfoForm.resx",
    "AIO_PC_Doctor/Forms/MainForm.Apps.cs",
    "AIO_PC_Doctor/Forms/MainForm.Cleaner.cs",
    "AIO_PC_Doctor/Forms/MainForm.CleanerLogic.cs",
    "AIO_PC_Doctor/Forms/MainForm.DiskActivity.cs",
    "AIO_PC_Doctor/Forms/MainForm.Dns.cs",
    "AIO_PC_Doctor/Forms/MainForm.FileHandles.cs",
    "AIO_PC_Doctor/Forms/MainForm.Hosts.cs",
    "AIO_PC_Doctor/Forms/MainForm.Integrator.cs",
    "AIO_PC_Doctor/Forms/MainForm.ModernTabs.cs",
    "AIO_PC_Doctor/Forms/MainForm.Options.cs",
    "AIO_PC_Doctor/Forms/MainForm.Pinger.cs",
    "AIO_PC_Doctor/Forms/MainForm.Registry.cs",
    "AIO_PC_Doctor/Forms/MainForm.Startup.cs",
    "AIO_PC_Doctor/Forms/StartupPreviewForm.Designer.cs",
    "AIO_PC_Doctor/Forms/StartupPreviewForm.cs",
    "AIO_PC_Doctor/Forms/StartupPreviewForm.resx",
    "AIO_PC_Doctor/Forms/StartupRestoreForm.Designer.cs",
    "AIO_PC_Doctor/Forms/StartupRestoreForm.cs",
    "AIO_PC_Doctor/Forms/StartupRestoreForm.resx",
    "AIO_PC_Doctor/Forms/SubForm.resx",
    "AIO_PC_Doctor/Forms/UpdateForm.Designer.cs",
    "AIO_PC_Doctor/Forms/UpdateForm.cs",
    "AIO_PC_Doctor/Forms/UpdateForm.resx",
    "AIO_PC_Doctor/I18n.cs",
    "AIO_PC_Doctor/IntegratorHelper.cs",
    "AIO_PC_Doctor/Models/SilentConfig.cs",
    "AIO_PC_Doctor/SilentOps.cs",
    "AIO_PC_Doctor/SystemTuningHelper.cs",
    "AIO_PC_Doctor/Theme/GlyphTint.cs",
    "AIO_PC_Doctor/Theme/LogoArt.cs",
    "AIO_PC_Doctor/Theme/Palette.cs",
    "AIO_PC_Doctor/Theme/TextBoxChrome.cs",
    "AIO_PC_Doctor/Theme/ThemeManager.cs",
    "AIO_PC_Doctor/Theme/Typography.cs",
    "AIO_PC_Doctor/Theme/WindowChrome.cs",
    "AIO_PC_Doctor/TweakDescriptions.cs",
    "AIO_PC_Doctor/Utilities.cs",
    "CHANGELOG.md",
    "README.md",
    "SECURITY.md",
    ".gitignore",
    "AIO_PC_Doctor/App.config",
    "AIO_PC_Doctor/ByteSize/BinaryByteSize.cs",
    "AIO_PC_Doctor/ByteSize/ByteSize.cs",
    "AIO_PC_Doctor/ByteSize/DecimalByteSize.cs",
    "AIO_PC_Doctor/CleanHelper.cs",
    "AIO_PC_Doctor/Constants.cs",
    "AIO_PC_Doctor/DebugHelper.cs",
    "AIO_PC_Doctor/DiskActivityMonitor.cs",
    "AIO_PC_Doctor/EmbeddedAssembly.cs",
    "AIO_PC_Doctor/ErrorLogger.cs",
    "AIO_PC_Doctor/FileHandleHelper.cs",
    "AIO_PC_Doctor/FolderPicker.cs",
    "AIO_PC_Doctor/FontHelper.cs",
    "AIO_PC_Doctor/Forms/FirstRunForm.Designer.cs",
    "AIO_PC_Doctor/Forms/FirstRunForm.resx",
    "AIO_PC_Doctor/Forms/MainForm.Designer.cs",
    "AIO_PC_Doctor/Forms/MainForm.resx",
    "AIO_PC_Doctor/HostsHelper.cs",
    "AIO_PC_Doctor/IndiciumHelper.cs",
    "AIO_PC_Doctor/Models/AppInfo.cs",
    "AIO_PC_Doctor/Models/Enums.cs",
    "AIO_PC_Doctor/Models/Hardware.cs",
    "AIO_PC_Doctor/Models/Options.cs",
    "AIO_PC_Doctor/Models/StartupBackupItem.cs",
    "AIO_PC_Doctor/Models/StartupItem.cs",
    "AIO_PC_Doctor/Models/TelemetryData.cs",
    "AIO_PC_Doctor/Models/UwpApp.cs",
    "AIO_PC_Doctor/Models/WorkEvent.cs",
    "AIO_PC_Doctor/Models/WorkEventArgs.cs",
    "AIO_PC_Doctor/NetworkAdapter.cs",
    "AIO_PC_Doctor/NetworkMonitor.cs",
    "AIO_PC_Doctor/PingerHelper.cs",
    "AIO_PC_Doctor/Program.cs",
    "AIO_PC_Doctor/Properties/Resources.Designer.cs",
    "AIO_PC_Doctor/Properties/Resources.resx",
    "AIO_PC_Doctor/Properties/Settings.Designer.cs",
    "AIO_PC_Doctor/Properties/Settings.settings",
    "AIO_PC_Doctor/StartupApproval.cs",
    "AIO_PC_Doctor/StartupHelper.cs",
    "AIO_PC_Doctor/TelemetryHelper.cs",
    "AIO_PC_Doctor/TokenPrivilegeHelper.cs",
    "AIO_PC_Doctor/UWPHelper.cs",
    "AIO_PC_Doctor/app.manifest",
    "AIO_PC_Doctor/packages.config",
}

# Batch E reviewed these text/data files against the old baseline and
# found project-original EN/VI/zh-Hans material; reviewed is not
# proven clean (CI/VM/screenshot + final similarity audit still apply).
REVIEWED_ORIGINAL_PENDING = {
    "AIO_PC_Doctor/AboutContent.Hardening.cs",
    "AIO_PC_Doctor/AboutContent.Maintenance.cs",
    "AIO_PC_Doctor/AboutContent.Monitoring.cs",
    "AIO_PC_Doctor/AboutContent.SuppC.cs",
    "AIO_PC_Doctor/AboutContent.Troubleshoot.cs",
    "AIO_PC_Doctor/AboutContent.cs",
    "AIO_PC_Doctor/CopyQueueAboutContent.cs",
    "AIO_PC_Doctor/TroubleshootCatalog.cs",
    "ui-demo/inventory.md",
    "ui-demo/source-data.js",
}


# Batch E also reviewed the five same-basename-unknown files: the
# CoreTests harness/README and the rules/tools/ui-demo READMEs are
# project-original text/code (stale PdfEngine mention removed).
REVIEWED_UNKNOWN_PENDING = {
    "AIO_PC_Doctor.CoreTests/Program.cs",
    "AIO_PC_Doctor.CoreTests/README.md",
    "rules/README.md",
    "tools/README.md",
    "ui-demo/README.md",
}

# Files added by the clean-room programme itself.
ADDED_CLEANROOM_PENDING = {
    "AIO_PC_Doctor/TweakEngine.cs",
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
    if classification.startswith("rewritten") and path in (
            "AIO_PC_Doctor/FeatureDescriptions.cs", "AIO_PC_Doctor/I18n.cs",
            "AIO_PC_Doctor/SystemTuningHelper.cs",
            "AIO_PC_Doctor/TweakDescriptions.cs"):
        return "5 (dependency audit)"
    if classification == "added-cleanroom-pending-ci":
        return "2-6 integration"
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
            elif rel in REWRITTEN_PENDING:
                cls = "rewritten-pending-ci-vm-screenshot"
            elif rel in REVIEWED_ORIGINAL_PENDING:
                cls = "new173-reviewed-original-pending-verification"
            elif rel in REVIEWED_UNKNOWN_PENDING:
                cls = "reviewed-original-pending-verification"
            elif rel in ADDED_CLEANROOM_PENDING:
                cls = "added-cleanroom-pending-ci"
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
