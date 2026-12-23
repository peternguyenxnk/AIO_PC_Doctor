# CIS Audit — 2026-12-22, Defender batch 2026-12-23

Positioning: panel claims vs CIS Windows 11 Enterprise v5.1.1, Stand-alone v5.0.1, Defender Antivirus 1.0.1.
Status: honest — panel covers 36 probed controls (Windows 11 profile counts 36, Windows 10 counts 35; Windows Copilot not counted on Windows 10), not the full benchmark; official docs link in panel. Windows verification pending for the Defender batch (unchecked in FEATURE_CHECK_TREE 3.1.1.x).
Highlights: priority sort FAIL/L1/low-risk, category groups, probe/apply unchanged for the original controls.
Architecture: panel -> helper probe -> preview -> restore point -> apply -> verify.

## Defender extra batch (implemented 2026-12-23, owner-approved, Windows proof pending)

No CIS numbering or Level is recorded for these five in the app data, so they carry descriptive app IDs (`DEF-*` / `BL-*`), show as Unclassified, and are Medium risk — which also keeps them out of bulk apply (`IsSafeForBulk` needs L1+Low). Each applies individually only, behind the panel confirmation + verified restore-point prompt; composite apply/restore captures every before-value (including absent + registry kind) and rolls back on a failed read-back verify. Undo per item = Restore Item (policy values removed = not configured). EN/VI/zh title, impact, meaning, break-risk and remediation recorded for all five; older controls still fall back to English detail in a zh UI (documented, not disguised). Theme: no new controls; rows/inspector use the existing palette paths (both themes), Windows screenshots still required.

| ID | Control | Probe (read-only) | Apply (confirm + restore point) | Undo |
|---|---|---|---|---|
| DEF-CLOUD | Cloud-delivered protection | `SpynetReporting` 1/2, `SubmitSamplesConsent` != 2, `DisableBlockAtFirstSeen` != 1 under `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Spynet`; absent MAPS policy = FAIL (state not proven by policy); Defender absent = N/A | Write 2 / 1 / 0, verify, rollback on failure | Remove 3 values |
| DEF-TAMPER | Tamper protection | WMI `MSFT_MpComputerStatus.IsTamperProtected`; no instance/error = N/A | **Read-only** — no supported local registry/GPO switch; guidance = Windows Security toggle / Intune / Defender portal | n/a |
| DEF-ASR-OFFICE | ASR block Office child processes | `...\Windows Defender Exploit Guard\ASR\Rules\d4f940ab-401b-4efc-aadc-ad5f3c50688a` = `1` Block (2 Audit / 6 Warn = FAIL); Defender absent = N/A | Write only this rule REG_SZ `"1"`, verify, rollback; other ASR rules untouched | Remove only this rule |
| DEF-SMARTSCREEN | SmartScreen apps/files, warn + prevent bypass | `EnableSmartScreen=1` + `ShellSmartScreenLevel="Block"` under `HKLM\SOFTWARE\Policies\Microsoft\Windows\System` (`Warn` = FAIL, bypassable) | Write both, verify, rollback | Remove both |
| BL-RDV-DENY | Removable BitLocker deny write | `RDVDenyWriteAccess=1` under `HKLM\SYSTEM\CurrentControlSet\Policies\Microsoft\FVE` | Write 1, verify (existing single-DWORD path) | Remove value |

Microsoft sources verified 2026-12-23 (official docs, not blogs):
- Defender Policy CSP (AllowCloudProtection/SpynetReporting 0/1/2, SubmitSamplesConsent, AttackSurfaceReductionRules modes 0/1/2/5/6, ASR registry key): https://learn.microsoft.com/tr-tr/windows/client-management/mdm/policy-csp-defender
- ASR rules reference (Office child-process GUID `d4f940ab-401b-4efc-aadc-ad5f3c50688a`, Program Files dependency): https://learn.microsoft.com/vi-vn/defender-endpoint/attack-surface-reduction-rules-reference
- Evaluate Defender Antivirus using Group Policy (ASR GUID table, Block=1): https://learn.microsoft.com/en-us/defender-endpoint/evaluate-mdav-using-gp
- ADMX_WindowsExplorer Policy CSP (EnableSmartScreen, Warn vs Warn and prevent bypass): https://learn.microsoft.com/fi-fi/windows/client-management/mdm/policy-csp-admx-windowsexplorer
- BitLocker CSP (RDVDenyWriteAccess registry mapping, read-only mount): https://learn.microsoft.com/windows/client-management/mdm/bitlocker-csp
- Tamper protection state via `Get-MpComputerStatus` / `IsTamperProtected`; troubleshooting-mode docs note the Windows Security toggle route: https://learn.microsoft.com/vi-vn/defender-endpoint/troubleshooting-mode-scenarios

Proof still needed (Windows, current build stamp): CI build; CIS tab screenshots both themes + EN/VI/zh (5 new rows, inspector, apply dialogs); probe evidence vs `Get-MpPreference`/`Get-MpComputerStatus`; apply+restore each writable item on a test machine/VM (incl. tamper-on/GPO-override failure + rollback message, ASR Audit->Block, SmartScreen Warn->Block, USB read-only mount, cloud values); bulk-apply exclusion proof; Restore All scope counts (36/35, 3 read-only untouched).
