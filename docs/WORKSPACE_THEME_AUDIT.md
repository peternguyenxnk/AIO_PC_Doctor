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

## Continue from Windows build #144 (f3f8182)

The change after #144 addresses the measured client area in App Installer, Cleaner and File Handles, and feedback and scan lifetime in File Search. CoreTests now exercises the real File Search panel with a missing folder and two temporary files. Run the Build and Package workflow on the test branch. The earlier 13-page paint fixture checks wrapper margins and retained input, not every child or every action.

| Priority | Next device check | Evidence to record |
|---|---|---|
| Apps | Switch Downloader/Winget, search, select and clear, category select-all, resize then scroll to the bottom action bar. Repeat after About → Main. | Selected count, footer reachability, and the installed/missing Winget response |
| Maintenance | Select cleaner categories and analyze a disposable fixture, inspect details. Browse to a disposable file in File Handles and find its lockers. | Visible rows, final status, reachable footer, and scroll behavior |
| File Search | Browse or cancel the folder picker, search by name and extension, cancel mid-scan, select a result, copy its path and open its location. Close during a scan and reopen. | Clipboard path, Explorer selection, cancel status and ability to search again |
| Remaining groups | Walk each subpage in the 13-row table and FEATURE_CHECK_TREE; include dialogs, overflow menus, and empty/selected states. | One row per action with group, route, caption, enabled precondition, actual result, build, theme, DPI and log time |

Repeat with dark at startup, switch to light on the active page, visit another page and return, then switch back to dark. Test at 100% and 200% DPI. Record the first failing action and reproduction steps before continuing. Use disposable inputs and a recoverable Windows test environment for installs, remediation, termination, deletion, restore, network and policy writes. No device action is signed off by this change alone.
