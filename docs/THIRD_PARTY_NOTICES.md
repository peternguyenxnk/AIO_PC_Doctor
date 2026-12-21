# Third-party components and notices

Status at `cleanroom/phase1-assets-i18n` head `13c9e832` (2026-12-21),
reviewed in Batch E. Naming a package below is an inventory entry, not
the license notice itself: the MIT/Microsoft notice texts are still
missing and remain a release blocker.
This document is an engineering inventory, not legal advice. The project
itself remains GPL-3.0 (see `LICENSE` and `docs/LICENSE_AND_ATTRIBUTION.md`)
while GPL-derived parts remain; every component below keeps its own license
regardless of the project license, now and after any future license change.

## NuGet packages (`AIO_PC_Doctor/packages.config`)

| Package | Version | License | Notice in repo | Action |
|---|---|---|---|---|
| Newtonsoft.Json | 13.0.4 | MIT (James Newton-King) | **Missing** | Add MIT notice; remove the in-tree `AIO_PC_Doctor/Newtonsoft.Json.dll` (byte-identical to the upstream copy). The project already references `packages\Newtonsoft.Json.13.0.4\...`, but the DLL is still an `EmbeddedResource` in the csproj, so removal must change the csproj entry and verify the runtime assembly-loading path together — it is a provenance blocker, not a plain file deletion |
| Microsoft.Web.WebView2 | 1.0.2903.40 | Microsoft proprietary SDK terms; the Edge WebView2 Runtime is a separate Microsoft component on the target machine | **Missing** | Add Microsoft notice; do not redistribute the runtime beyond Microsoft's terms |
| Microsoft.Bcl.AsyncInterfaces | 8.0.0 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| Microsoft.Extensions.Logging.Abstractions | 8.0.3 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| System.Buffers | 4.5.1 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| System.Memory | 4.5.5 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| System.Numerics.Vectors | 4.4.0 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| System.Runtime.CompilerServices.Unsafe | 4.5.3 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| System.Security.Cryptography.Pkcs | 8.0.1 | MIT (.NET Foundation) | **Missing** | Add MIT notice |
| System.Threading.Tasks.Extensions | 4.5.4 | MIT (.NET Foundation) | **Missing** | Add MIT notice |

The CoreTests gate (`TestProvenanceAndLicenseGate`) parses `packages.config`
and fails if any package id is not named in this document, so a new package
cannot land without a license entry.

## Bundled or downloaded at packaging time (not in the source tree)

| Component | License | Notice | Notes |
|---|---|---|---|
| YARA (`yara64.exe`, pinned in `tools/yara-release.json`) | BSD 3-Clause | `LICENSES/YARA-COPYING.txt` present | Binary is fetched and verified during packaging, not committed. Rule files in `rules/` are project material; any future imported rule pack needs its own provenance row and license check per rule |
| 7-Zip 26.06 installer (`portable_apps/`) | LGPL-2.1-or-later, parts BSD 3-Clause, unRAR restriction | `LICENSES/7ZIP-LGPL-NOTICE.txt` present | Unmodified official installer, SHA-256 pinned in `portable_apps/manifest.json`. Keep the unRAR restriction in mind: the bundled code must not be used to recreate the RAR compression algorithm |
| UniKey 4.6 RC2 (`portable_apps/`) | GPL (source distributed under GPL by the author) | `LICENSES/UNIKEY-NOTICE.txt` present | Unmodified official portable build, signature verified. **Open item:** redistributing a GPL binary normally requires making the corresponding source available (or a written offer); record how this is satisfied before a public release |
| Poppins font (removed) | SIL Open Font License 1.1 | `LICENSES/POPPINS-NOTICE.txt` retained as the provenance record | Font binary was removed in Phase 1 and its 389-byte placeholder at `AIO_PC_Doctor/Resources/Fonts/Poppins-Regular.ttf` has been deleted (UI uses Segoe UI); the CoreTests gate fails if that path returns. Reintroducing Poppins requires the official source plus the full OFL text |

## In-tree code with third-party origins (not yet cleared)

| Path | Status | Action |
|---|---|---|
| `AIO_PC_Doctor/ByteSize/*.cs` (3 files) | Derivative-path files, unchanged in Phase 1; the ByteSize library was credited as a third-party component upstream, but no license/notice for it exists in this tree | Phase 3: either replace with an original implementation or verify the original source and restore its exact license/attribution. Do not assume a license |
| `AIO_PC_Doctor/Controls/ColorPicker.cs` | Rewritten in Batch C (`rewritten-pending-ci-vm-screenshot` in the manifest); the upstream third-party credit no longer describes the current file, pending CI/VM/screenshot proof | Keep the rewrite proof with the batch; if any upstream expression is found in the final similarity audit, restore verified attribution or rewrite again |
| Feed catalog (`feed.json`, `images/feed/`) | Catalog rewritten in Phase 1 against publisher locations; icons are original initial-letter tiles | Application names remain their owners' trademarks, used nominatively to identify the software; keep official download links only |
| Flag and logo artwork | Redrawn programmatically in Phase 1 | Recorded in `docs/PROVENANCE_PHASE1.csv` |

## Removed components

- PDFsharp: no longer referenced in `packages.config` or
  `AIO_PC_Doctor.csproj` at this head, and the PDF feature entries were
  removed from the 152-feature inventory. Any stale PDF text in docs should
  be deleted when found; no PDFsharp notice is required while it stays out.
- The 25 derivative translation files (all languages except EN/VI/zh-Hans)
  were emptied to stubs and removed from selection in Phase 1.

## Windows platform references (not redistributed)

`System.Management.Automation` (GAC reference), the `Shell32` COM reference,
and the .NET Framework 4.8 / WinForms assemblies are part of Windows and are
referenced, not shipped, by this project.
