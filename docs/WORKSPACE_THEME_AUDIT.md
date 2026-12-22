# Workspace theme and feature audit

Resume on codex/dark-workspace-backgrounds. Baseline 8017c15. Read docs/FEATURE_CHECK_TREE.md for individual checks. The dashboard catalog has 12 entries. The native sidebar also exposes General.

| Workspace | Source routes reviewed | Windows device actions |
|---|---|---|
| Overview | overviewTab | Pending |
| Playbooks | playbooksTab | Pending |
| General | universalTab, advancedTab | Pending |
| System Tweaks | registryFixerTab, integratorTab | Pending |
| Apps & Software | _appsHostTab, appsTab, portableAppsTab, modernAppsTab, softwareLicenseTab | Pending |
| Recovery & History | restoreUndoTab, dashboardTab | Pending |
| Compliance & Policy | cisBenchmarkTab, executionControlTab, browserAccountTab | Pending |
| Threat & Privacy | yaraScannerTab, secureEraseTab | Pending |
| Network | pingerTab, networkMonitorTab, _urlFilterTab, _ipBlockTab | Pending |
| Hardware & Disk | indiciumTab, diagnosticsTab, deviceDriverTab, diskActivityTab | Pending |
| Maintenance & Tools | _cleanupFilesHostTab, cleanerTab, fileHandlesTab, utilitiesTab, _fileSearchPage | Pending |
| Reports & Audit | applicationConfigTab, alertsAuditTab, cloudTab | Pending |
| Settings | optionsTab | Pending |

## Checkpoint

1. Source audit complete for the sidebar registrations above. Shared native controls now reject a stale opposite-theme parent surface. The live dashboard follows the native palette on every payload, including while paused.
2. File Search formerly depended on the optional combined Cleanup host. It now registers with Maintenance and the command palette in the standalone layout. Dashboard Apps and Maintenance now try the corresponding available native pages.
3. Run Windows CI for this revision. Record run ID, build and check counts. A successful build covers its fixtures.
4. On Windows open every route listed above, switch dark/light while visible and hidden, revisit after resizing at 100% and 200%, and record visible content, focus, enabled state, background and scroll position. Start with File Search using a temporary folder and both Dashboard shortcuts. Verify General and Settings separately.
5. For each failing action record the feature tree ID, input preconditions, build, expected result, actual result and sanitized log time. Reproduce with a fixture, fix the first failing callback, rerun and update the row. Use test doubles or a recoverable test VM for system changes. Whole-device acceptance pending.
