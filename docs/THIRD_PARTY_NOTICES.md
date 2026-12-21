# Third-party components and notices

Status at `cleanroom/phase1-assets-i18n` head `9b5d73d` (2026-12-21).
Package versions below are taken verbatim from
`AIO_PC_Doctor/packages.config`; licenses and packaged-component versions
are taken from metadata already recorded in this repository
(`portable_apps/manifest.json`, `tools/yara-release.json`, and the
`LICENSES/` notices). No version or license below was assumed from outside
the repository; anything the repository does not record is listed under
"Open items" instead of being guessed.

This document is an engineering inventory, not legal advice. The project
itself remains GPL-3.0 (see `LICENSE` and
`docs/LICENSE_AND_ATTRIBUTION.md`) while GPL-derived parts remain,
including the Optimizer/hellzerg attribution recorded there; the
proprietary target license does **not** apply to the current mixed tree.
Every component below keeps its own license regardless of the project
license, now and after any future license change.

## NuGet packages (`AIO_PC_Doctor/packages.config`)

All 11 packages target `net48` in `packages.config`.

| Package | Version | License | Notice in repo |
|---|---|---|---|
| Newtonsoft.Json | 13.0.4 | MIT (James Newton-King) | `LICENSES/NEWTONSOFT-JSON-MIT.txt` |
| Microsoft.Web.WebView2 | 1.0.2903.40 | Microsoft proprietary SDK terms (see note below) | `LICENSES/MICROSOFT-WEBVIEW2-NOTICE.txt` |
| Microsoft.Bcl.AsyncInterfaces | 8.0.0 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| Microsoft.Extensions.Logging.Abstractions | 8.0.3 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| System.Buffers | 4.5.1 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| System.Memory | 4.5.5 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| System.Numerics.Vectors | 4.4.0 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| System.Runtime.CompilerServices.Unsafe | 4.5.3 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| System.Security.Cryptography.Pkcs | 8.0.1 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |
| System.Threading.Tasks.Extensions | 4.5.4 | MIT (.NET Foundation) | `LICENSES/DOTNET-FOUNDATION-MIT.txt` |

The nine .NET Foundation packages share one MIT license text, reproduced
in full in `LICENSES/DOTNET-FOUNDATION-MIT.txt` with the package/version
list it covers. Newtonsoft.Json is MIT-licensed by James Newton-King; the
full MIT text is in `LICENSES/NEWTONSOFT-JSON-MIT.txt`. These notice
files must ship with any distribution that includes the corresponding
assemblies (source release, ZIP package, or installer).

### Newtonsoft.Json — in-tree DLL (open item, not a notice gap)

The project references `packages\Newtonsoft.Json.13.0.4\...` from NuGet,
but an in-tree `AIO_PC_Doctor/Newtonsoft.Json.dll` (byte-identical to the
upstream copy) is still an `EmbeddedResource` in the csproj. Removing it
must change the csproj entry and verify the runtime assembly-loading path
together; it remains a provenance blocker, not a plain file deletion.
The MIT notice above covers the library either way.

### Microsoft.Web.WebView2 — SDK terms vs. Runtime

Microsoft.Web.WebView2 1.0.2903.40 is distributed under Microsoft's
proprietary SDK terms, not MIT; see
`LICENSES/MICROSOFT-WEBVIEW2-NOTICE.txt`. The Microsoft Edge WebView2
Runtime is a separate Microsoft component installed on the target
machine; this project does not bundle or redistribute the Runtime, and
the native overview remains the fallback when it is absent. Do not
redistribute SDK or Runtime binaries beyond Microsoft's terms. The exact
license text shipped inside the NuGet package is not recorded in this
repository (see "Open items").

The CoreTests gate (`TestProvenanceAndLicenseGate`) parses
`packages.config` and fails if any package id is not named in this
document, so a new package cannot land without a license entry.

## Bundled or downloaded at packaging time (not in the source tree)

| Component | Version (per repo metadata) | License | Notice | Notes |
|---|---|---|---|---|
| YARA (`yara64.exe`, pinned in `tools/yara-release.json`) | As pinned in `tools/yara-release.json` | BSD 3-Clause | `LICENSES/YARA-COPYING.txt` | Binary is fetched and verified during packaging, not committed. Rule files in `rules/` are project material; any future imported rule pack needs its own provenance row and license check per rule |
| 7-Zip installer (`portable_apps/`) | 26.06 | LGPL-2.1-or-later, parts BSD 3-Clause, unRAR restriction | `LICENSES/7ZIP-LGPL-NOTICE.txt` | Unmodified official installer, SHA-256 pinned in `portable_apps/manifest.json`. Keep the unRAR restriction in mind: the bundled code must not be used to recreate the RAR compression algorithm |
| UniKey (`portable_apps/`) | 4.6 RC2 (build 230919), file `unikey46RC2-230919-win64.zip` | Free; input core under GPL (source distributed under GPL by the author) | `LICENSES/UNIKEY-NOTICE.txt` and `LICENSES/UNIKEY-SOURCE-AVAILABILITY.txt` | Unmodified official portable build from `https://www.unikey.org/en/download.html`, SHA-256 pinned in `portable_apps/manifest.json`, signature of `UniKeyNT.exe` verified. GPL source-availability terms are recorded in the source-availability notice; see "Open items" for what must be confirmed before a public release |
| Poppins font (removed) | — | SIL Open Font License 1.1 | `LICENSES/POPPINS-NOTICE.txt` retained as the provenance record | Font binary was removed in Phase 1 and its placeholder at `AIO_PC_Doctor/Resources/Fonts/Poppins-Regular.ttf` has been deleted (UI uses Segoe UI); the CoreTests gate fails if that path returns. Reintroducing Poppins requires the official source plus the full OFL text |

Only the bundled UniKey and 7-Zip above are fetched (from their pinned
official URLs, hash-checked) and staged into the release ZIP. Every
other Portable Apps catalog entry in `portable_apps/manifest.json` is an
official-page link or a built-in-OS guide only: the app never downloads,
bundles, or copies it, so no redistribution notice is owed for those
entries. Application names in the catalog remain their owners'
trademarks, used nominatively to identify the software; keep official
download links only. The same applies to the feed catalog (`feed.json`,
`images/feed/`): catalog rewritten in Phase 1 against publisher
locations, icons are original initial-letter tiles, names are nominative
trademark use.

## UniKey GPL source availability

UniKey's input core is distributed by its author under the GPL, and this
project redistributes the unmodified official UniKey 4.6 RC2 (build
230919) portable binary in the release ZIP. Redistributing a GPL binary
requires making the corresponding source available (or a written offer
to provide it). The recorded position is in
`LICENSES/UNIKEY-SOURCE-AVAILABILITY.txt`: the binary is unmodified and
obtained from the official UniKey download page recorded in
`portable_apps/manifest.json`, and the corresponding GPL source is the
source distribution published by the UniKey author for that release.
Before any public release, the distributor must confirm that notice's
written-offer contact and period are filled in and that the referenced
source location actually serves the corresponding source for build
230919; until then this remains an open item, not a closed one.

## In-tree code with third-party origins

| Path | Status | Notice / action |
|---|---|---|
| `AIO_PC_Doctor/ByteSize/*.cs` (3 files) | Rewritten in the clean-room core rewrite (`rewritten-pending-ci-vm-screenshot` in `docs/provenance/PROVENANCE_MANIFEST.csv`). The ByteSize library was credited as a third-party component upstream, but no license/notice for it exists in this tree, and this repository records neither its author nor its license | Attribution and the unresolved-license position are recorded in `LICENSES/BYTESIZE-ATTRIBUTION.txt`. Do not assume a license: if the final similarity audit finds any original ByteSize expression in the rewritten files, either restore the verified original license/attribution or rewrite again |
| `AIO_PC_Doctor/Controls/ColorPicker.cs` | Rewritten in Batch C (`rewritten-pending-ci-vm-screenshot` in the manifest); the upstream third-party credit no longer describes the current file, pending CI/VM/screenshot proof | Keep the rewrite proof with the batch; if any upstream expression is found in the final similarity audit, restore verified attribution or rewrite again |
| Flag and logo artwork | Redrawn programmatically in Phase 1 | Recorded in `docs/PROVENANCE_PHASE1.csv` |

## Removed components

- PDFsharp: no longer referenced in `packages.config` or
  `AIO_PC_Doctor.csproj` at this head, and the PDF feature entries were
  removed from the 152-feature inventory. Any stale PDF text in docs
  should be deleted when found; no PDFsharp notice is required while it
  stays out.
- The 25 derivative translation files (all languages except EN/VI/zh-Hans)
  were emptied to stubs and removed from selection in Phase 1.

## Windows platform references (not redistributed)

`System.Management.Automation` (GAC reference), the `Shell32` COM
reference, and the .NET Framework 4.8 / WinForms assemblies are part of
Windows and are referenced, not shipped, by this project. The Microsoft
Edge WebView2 Runtime is likewise a separate Microsoft component on the
target machine (see the WebView2 note above).

## Open items (release blockers, not closed by this document)

1. **WebView2 exact license text.** The repository records only that
   Microsoft.Web.WebView2 1.0.2903.40 is under Microsoft proprietary SDK
   terms. Copy the license file shipped inside the restored NuGet
   package verbatim into `LICENSES/` (or record its exact package path)
   before redistributing SDK binaries.
2. **UniKey written offer.** Fill in and confirm the contact and offer
   period in `LICENSES/UNIKEY-SOURCE-AVAILABILITY.txt`, and verify the
   corresponding GPL source for build 230919 is actually obtainable
   from the referenced official location, before a public release.
3. **ByteSize license.** Author/license of the original ByteSize library
   are not recorded in this repository. The rewritten files stay
   `rewritten-pending-ci-vm-screenshot` until CI/VM/screenshot proof and
   the final similarity audit; see `LICENSES/BYTESIZE-ATTRIBUTION.txt`.
4. **Embedded Newtonsoft.Json.dll.** Removal (csproj `EmbeddedResource`
   entry plus runtime loading path) is still outstanding; the MIT notice
   does not close that provenance item.
5. **YARA version string.** This document deliberately does not restate
   a YARA version: the pin lives in `tools/yara-release.json`, which is
   the single source of truth. If a version is ever printed here, copy
   it from that file.
