# Contributing to AIO PC Doctor

Thank you for helping improve AIO PC Doctor.

## Before you start

- Read the [README](README.md), [dashboard guide](docs/DASHBOARD.md) and
  [design system](docs/DESIGN_SYSTEM.md).
- Keep changes focused. Do not remove or weaken existing features without
  discussing the change in an issue first.
- Never commit credentials, webhook URLs, bot tokens, SMTP passwords, local
  configuration (`config.js`), reports, logs or machine-specific data.
- Destructive or system-changing actions must keep explicit confirmation and,
  where the platform allows, an undo or rollback path. Unavailable data must
  be shown as `N/A`, never invented.

## Build and test

Requirements: Windows 10/11, .NET Framework 4.8 targeting pack, MSBuild and
NuGet. The dashboard also needs the Microsoft Edge WebView2 Runtime; the
native overview is the fallback when it is missing.

```powershell
nuget restore .\AIO_PC_Doctor.sln -NonInteractive
msbuild .\AIO_PC_Doctor.sln /t:Rebuild /m /p:Configuration=Release '/p:Platform=Any CPU' /verbosity:minimal
```

CI also runs the dashboard fixture test and `AIO_PC_Doctor.CoreTests`, then
packages one standard ZIP and verifies its contents and SHA-256.


## Feature inventory parity (required after every change)

After every edit, reconcile the features in source code with the features
shown in the UI. Totals in `ui-demo/inventory.md`, `ui-demo/source-data.js`,
README, navigation, Ctrl+K and About must match. A user-facing feature in
code without a UI entry point must be wired into the existing design or
explicitly documented as internal/command-only. A removed feature must be
removed from the inventory, README, Ctrl+K and About in the same change.
The CoreTests feature-inventory gate fails CI when totals, numbered entries
or stale removed-feature references drift.

## Pull requests

- Explain what changed, why, and how it was tested.
- For UI changes, include Windows screenshots at 100%, 125% and 150% DPI in
  light and dark themes, and check supported languages for clipped or
  overlapped text. A green CI run alone does not prove the interface.
- Reconcile code/UI feature totals (see above) and update the changelog and relevant documentation with user-visible changes.
- Keep public text free of local paths, private planning notes and personal
  data beyond the project's published contact details.

## License

By contributing, you agree that your contributions are licensed under the
[GPL-3.0](LICENSE), the same license as the project.
