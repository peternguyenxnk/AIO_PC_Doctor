# AIO_PC_Doctor

**1.0.2 · Windows dashboard pilot · Windows verification pending**

A Windows Forms support suite with a WebView2 overview. The assembly stays on .NET Framework 4.8. The dashboard shares its central template, illustration and stylesheet with the browser preview. Existing tools run in their native panels. The source tree is independent, with separate project identifiers, application data and process mutex. No remote, release or deployment is configured by this handoff.

## Start here

1. Read the [checkpoint](CHECKPOINT.md) before changing anything. Check the Windows evidence gaps and record the unit you own.
2. Open the [solution](AIO_PC_Doctor.sln) for development or the [offline demo](ui-demo/index.html) for a visual reference. The browser demo uses fixtures. Live measurements require the Windows host.
3. Use the [screen inventory](ui-demo/inventory.md) to trace 154 catalog entries in 12 groups and three shared shortcuts to source. These are screen and workflow counts. Buttons, steps and individual settings are counted separately in the inventory.
4. Follow the [dashboard design and validation guide](docs/DASHBOARD.md). Return to the native overview with the WinForms button. F8 from the native window reopens the dashboard.
5. At handoff update [CHECKPOINT.md](CHECKPOINT.md) and [CHANGELOG.md](CHANGELOG.md). Preserve failures and unrun checks. Record the accepted revision only after explicit owner verification.

## Work ownership

| Area | Entry points | Coordination |
|---|---|---|
| Host and data | [Bridge](AIO_PC_Doctor/Forms/DoctorDashboard.cs), [Overview](AIO_PC_Doctor/Controls/OverviewPanel.cs), [score](AIO_PC_Doctor/OverviewHealthHelper.cs), [live sampler](AIO_PC_Doctor/SystemDashboardHelper.cs) | Keep collection in C#. Agree on units, nulls and field names before editing the renderer. |
| UI | [Preview notes](ui-demo/README.md), [shared template](ui-demo/dashboard.js), [live adapter](ui-demo/live.js), [styles](ui-demo/styles.css), [native theme](docs/DESIGN_SYSTEM.md) | Keep fixture code outside the embedded document. Use one editor for each shared file. |
| Navigation | [Main window](AIO_PC_Doctor/Forms/MainForm.cs), [workspace routing](AIO_PC_Doctor/Forms/MainForm.ModernTabs.cs) | Reuse native feature gates and handlers. Check every changed route on Windows. |
| Build and test | [Project](AIO_PC_Doctor/AIO_PC_Doctor.csproj), [core tests](AIO_PC_Doctor.CoreTests/README.md), [fixture tests](scripts/dashboard-test.cjs), [Windows workflow](.github/workflows/build.yml), [packaging](scripts/package-release.ps1) | One integration owner coordinates project files, version and artifacts. Never publish from a review task. |
| Operations | [FAQ](FAQ.md), [configuration](docs/CONFS.md), [automation](docs/AUTOMATION.md), [app catalog](docs/FEED.md), [bundled tools](tools/README.md), [rules](rules/README.md), [YARA guidance](docs/YARA_BEST_PRACTICE.md) | These inherited references require compatibility checks before operational use. |

## Boundaries

Keep local configuration, logs, reports, extracted tools and credentials out of source control. Review [constants](AIO_PC_Doctor/Constants.cs) and owner contact details before sharing externally. The GitHub address is a proposed destination. Automated release checks, remote changelog and catalog retrieval are gated until ownership and release integrity are confirmed. The bundled catalog remains available. Existing third-party software downloads and Windows tools require their own review.

[License](LICENSE) · [PDFsharp notice](LICENSES/PDFSHARP-MIT.txt) · [YARA notice](LICENSES/YARA-COPYING.txt)
