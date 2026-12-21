# AIO PC Doctor — Frequently asked questions

AIO PC Doctor is created and maintained by Peter Nguyen (MyLabs InfraOps).
It is a Windows support suite for diagnosis, repair guidance, hardening,
recovery, and reporting.

## Before changing system settings

### Should I create a restore point first?

Yes. Create a restore point or a verified backup before applying system,
privacy, service, registry, or application changes. Test important changes in
a virtual machine or on a non-production computer first.

### Do changes need a restart?

Some settings apply immediately. Others need sign-out or restart before
Windows reloads the affected service or policy. Follow the message shown by
the tool and restart when it asks.

### Does AIO PC Doctor need to stay open?

No. Close it after finishing a task. A scheduled copy, scan, or monitoring job
that you explicitly created may run later through its configured mechanism.

## If something stops working

### A game, Xbox sign-in, or Game Bar stopped working

Turn the related gaming options back on, restart Windows, and test again. If
the problem remains, undo the most recent privacy or service changes one group
at a time so the cause stays identifiable.

### Windows Hello, fingerprint, pen, clipboard, or Phone Link stopped working

Re-enable the matching privacy, biometric, ink, clipboard, or phone feature,
then restart. Do not disable services required by hardware you actively use.

### Printing or faxing stopped working

Re-enable the print and fax services, restart, and confirm that the correct
default printer is selected before changing drivers.

### Files disappeared after removing OneDrive

Stop making changes and check the Recycle Bin, OneDrive web storage, and your
backup first. Removing OneDrive from an account that redirects Desktop or
Documents can make those folders appear empty. Do not remove OneDrive until
folder redirection and synchronization have been checked.

## Safety choices

### Should I disable System Restore?

Keep it enabled unless you have another tested recovery method. Disabling it
can remove existing restore points and reduces your ability to undo a bad
change.

### Should I disable sensor services?

Keep sensor services enabled on tablets, convertibles, touch-screen devices,
and computers that use automatic brightness or orientation.

### What should I send when asking for support?

Send the exported diagnostic or report file, the AIO PC Doctor version, the
Windows version, the exact feature used, and a screenshot of the error. Review
the export first and remove passwords, tokens, recovery keys, and private data.

## License

The current mixed tree remains under GPL-3.0 because it still contains
Optimizer-derived parts. See `LICENSE` and
`docs/LICENSE_AND_ATTRIBUTION.md`. Third-party components keep their own
licenses and notices.
