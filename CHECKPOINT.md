# Project checkpoint

## Dashboard and packaging revision

The owner tested the first Windows build. The revised overview and single standard archive need a fresh Windows run. Verify scaling, focus, score details, group filtering and the fallback. The earlier pilot evidence below applies to the initial revision.

[Start here](README.md) · [Validation matrix](docs/DASHBOARD.md) · [Change log](CHANGELOG.md)

**2026-12-21 · Dashboard pilot · Windows integration pending · No release approval**

The next owner should start with the Windows Release build in [build.yml](.github/workflows/build.yml). Capture errors before making further UI changes. Confirm startup and data delivery in [DoctorDashboard.cs](AIO_PC_Doctor/Forms/DoctorDashboard.cs), then compare the [reference](ui-demo/index.html) with the embedded view. Record runtime, build revision, screenshots, pixel differences, routes tested, regressions and recovery. Keep production settings and publishing untouched.

## Local evidence

- macOS, Node 26.7.0. The fixture harness evaluated preview and embedded JavaScript with a simulated document and message bridge. Catalog totals, missing data, escaped machine label, valid zero, combined traffic, route-key presence, sample deduplication and expiry passed. These checks exercise strings and data contracts only.
- Python 3.14.7 regenerated 154 business entries across 12 groups, with three shared pages excluded. Checked XML, project file references, resource paths, local Markdown links, JSON parsing and product identifiers. Legitimate compiler settings, Windows feature names, third-party catalog names and licensing remain.
- Examined the pinned NuGet archive for managed assemblies, build targets and native loaders. Windows compilation, CoreTests, ZIP assembly, elevated WebView2 initialization, live sensor values, navigation, fallback and screenshot parity remain untested.
- The proposed GitHub repository has no verified publication or release channel. Keep remote product feeds gated. No source history, local secrets, machine-specific settings or compiled release artifacts were imported.

## Next handoff

Record owner, date, files changed, exact checks and evidence, pending failures and next action. Do not mark this pilot accepted without Windows evidence and explicit review.
