# Core tests

Deterministic tests for the pure-logic helpers, with no test framework
and no extra packages:

- Feature-inventory parity (152 entries, 12 groups, 3 shared Ctrl+K
  pages), About/catalog safety, and the provenance/license gate
- `FileHashHelper` hash computation and duplicate detection
- `SnapshotDiffHelper` diff logic and text/HTML rendering
- `ReportRedactionHelper` masking rules and toggles

The harness is a console project in the solution. Building the solution
builds it and then runs it as a post-build step (`RunCoreTests` target
in the csproj), so CI executes the tests on every build and a failing
test fails the build. Tests only use a fresh temp folder: no network,
no admin rights, no user profile data.

Run manually after a build:

```text
AIO_PC_Doctor.CoreTests\bin\Release\AIO_PC_Doctor.CoreTests.exe
```

Exit code 0 means all tests passed. To build without running the
tests, pass `/p:RunCoreTests=false` to MSBuild.
