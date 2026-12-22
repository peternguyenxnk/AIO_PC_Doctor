# Items 6-14 implementation record

Positioning: owner-approved improvement wave 2026-12-22, after backup.
Status: code/docs landed, Windows verification pending, CI check once at end.
Highlights: playbooks grouping, official icons, CIS criteria plan, monitor
wave 2, hosts upgrades, README live badge, developer footer, opt-in update
check, report history.

## 6 Playbooks grouping + additions
Groups: Network (No Internet, Wi-Fi Captive Portal, VPN/RDP, Domain Trust),
Mail & Collaboration (Outlook Profile, Teams Cache, OneDrive sync, MFA loop),
Performance (Slow PC, High CPU/RAM, Disk Full),
System (Windows Update, BSOD, Printer, Drivers, Bluetooth/audio,
monitor/dock, browser profile, time sync),
Security (Suspected Malware, BitLocker prompt),
Onboarding (New Employee, shared drive).
Each: read-only checks, confirm, change with restore point, verify, evidence.

## 8 CIS extra criteria (batch order)
Batch 1 account: password length >=14, lockout threshold, disable built-in
Administrator. Batch 2 Defender: cloud, tamper, ASR Office child process.
Batch 3 network: NetBIOS off, WPAD off. Batch 4 audit: logon, process
creation. Batch 5: SmartScreen, removable BitLocker deny write.
Each needs probe + apply + restore + detail before shipping as a control.

## 10 Hosts upgrades
Search/filter, enable/disable entry (comment toggle), duplicate/conflict
detection, import/export, diff before save, auto-backup before save,
flush DNS after save. Backup/restore bar already landed.

```mermaid
flowchart LR
  A[Owner go 6-14] --> B[Backup]
  B --> C[Implement waves]
  C --> D[CI check once]
  D --> E[Windows screenshot pass]
```

Documentation standard footer applies.
