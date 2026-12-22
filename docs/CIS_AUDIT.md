# CIS Audit — 2026-12-22

Positioning: panel claims vs CIS Windows 11 Enterprise v5.1.1, Stand-alone v5.0.1, Defender Antivirus 1.0.1.
Status: honest — panel covers 31 probed controls, not full benchmark; official docs link in panel.
Highlights: priority sort FAIL/L1/low-risk, category groups, probe/apply unchanged.
Architecture: panel -> helper probe -> preview -> restore point -> apply -> verify.

## Missing Defender Controls Batch (approval only, not implemented)
- Cloud protection (Defender Antivirus 1.0.1)
- Tamper protection
- ASR: block Office child processes
- SmartScreen
- Removable BitLocker deny write
