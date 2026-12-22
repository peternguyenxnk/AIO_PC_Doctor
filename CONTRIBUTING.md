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

## Pull requests

- Explain what changed, why, and how it was tested.
- For UI changes, include Windows screenshots at 100%, 125% and 150% DPI in
  light and dark themes, and check supported languages for clipped or
  overlapped text. A green CI run alone does not prove the interface.
- Update the changelog and relevant documentation with user-visible changes.
- Keep public text free of local paths, private planning notes and personal
  data beyond the project's published contact details.

## License

By contributing, you agree that your contributions are licensed under the
[GPL-3.0](LICENSE), the same license as the project.

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
