# WebView2 overview pilot

[Project hub](../README.md)

## Contract

MainForm starts the embedded view on the Overview tab. The native panel remains mounted and supplies the existing health snapshot and live sample. The host serializes a limited projection through Newtonsoft.Json. The JavaScript adapter receives data once per second when visible. It deduplicates timestamps and retains a rolling five-minute window. Pause freezes the display only. Refresh requests the native static probe. The C# health score, exclusions and deductions remain authoritative.

The disk card reports activity. Free capacity is a separate field. Network traffic combines receive and send rates in decimal megabits per second. Unknown observations use a dash. Windows Update pending counts, certificate expiry, BitLocker status, CIS results, restore age and YARA results have navigation links only. No extra scans run on page load. The inventory button groups entries by native workspace. The dashboard language is Vietnamese. Native localization stays in the existing program.

The host reads embedded resources, restricts initial navigation to about:blank, checks the message source, blocks new windows, external drops, permissions and host objects, and confines requests to explicit actions. The script nonce is per document. Only static assets form the HTML. Machine labels arrive separately and require escaping. Native modal actions are queued after message callbacks. Review this boundary on Windows because the application manifest requires elevation. The user profile for WebView2 is under LocalApplicationData even with the portable marker.

## Reproduction and acceptance

A Windows build requires the .NET Framework 4.8 targeting pack, MSBuild and NuGet restore. The [workflow](../.github/workflows/build.yml) contains the existing build procedure with added dashboard and archive checks. The [test project](../AIO_PC_Doctor.CoreTests/AIO_PC_Doctor.CoreTests.csproj) runs its executable after a normal build. The selected [WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.2903.40) contains net462 WinForms and Core references and native loader assets. Check the separate [Runtime requirement](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution) on the test endpoint. No new runtime installer runs at startup.

| Check | Evidence required |
|---|---|
| Restore and build | Record SDK, OS, architecture, clean Release build, CoreTests exit code and the standard ZIP inventory. Inspect all three native loader directories. |
| Startup and recovery | Check the first native screen, ready message, repeated tab changes, F8, tray restore, closing during startup, runtime unavailable and renderer failure. Confirm a usable native view. |
| Data and navigation | Compare native and live timestamps, score, deductions, RAM units and rates. Verify every sidebar and shortcut destination, keyboard access, restricted configurations and absence of unsolicited operations. Confirm native consent prompts remain intact. |
| Appearance | Use identical frozen fixture values in an isolated comparison harness, client size, fonts, theme, zoom and runtime. Disable animation during capture. Compare the content area at 100%, 125% and 150% DPI. Record changed pixels and screenshots. Exact parity requires zero differences for each claimed condition. |
| Isolation | Compare the separate mutex, settings and data directories. Confirm no unrelated configuration or task is changed by launch. Verify silent modes never initialize the UI. |

## Evidence and limits

Microsoft documents [WinForms integration](https://learn.microsoft.com/en-us/microsoft-edge/webview2/get-started/winforms), [local document constraints](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/working-with-local-content), [callback reentrancy](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/threading-model) and [WebView2 security](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security). Shared markup reduces drift. Differences in desktop chrome, text rendering, zoom, live content and the native fallback still require measurement. This is an engineering pilot. No deployment recommendation or approval is recorded.

## Dashboard revision

The score panel highlights the largest reported deduction. Hardware fields come from the existing static snapshot. Live detail lines show memory usage, combined disk throughput and separate receive and send rates. The group filter accepts Vietnamese without accents. CI publishes the standard ZIP only. The optional packaging switch remains available for manual builds.

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](../docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
