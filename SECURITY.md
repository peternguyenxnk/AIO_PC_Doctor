# Security policy

AIO PC Doctor runs with administrator rights and can change Windows
settings, services, drivers and files. Treat every build as privileged
software: only run packages you obtained from this repository's own
releases, and verify the published SHA-256 checksum before launching.

## Supported versions

Only the newest published release receives security fixes. Pilot and
trial builds are not supported for production use.

## Reporting a vulnerability

Please report security issues privately through GitHub's private
vulnerability reporting for this repository ("Security" tab →
"Report a vulnerability") instead of opening a public issue. Include:

- the app version and Windows version;
- steps that reproduce the problem;
- the impact you observed (what an attacker gains, and what access
  they need first);
- logs or screenshots with passwords, tokens, license keys and other
  secrets removed.

Do not attach real credentials, private keys, or dumps of other
people's machines. Reports are acknowledged as maintainer time
allows; please allow a reasonable window for a fix before public
disclosure.

## Scope notes

- Destructive actions (cleanup, secure erase, uninstall, driver
  removal, policy changes) are expected to ask for confirmation
  first. A path that performs them silently is a security bug.
- Settings export must never contain passwords, tokens, webhook URLs
  or channel secrets. A leak there is a security bug.
- License commands are copy-only: the app must never execute them,
  and must never contact a public KMS server.
- Update checks are notify-only: the app must never download or
  install an update by itself.
- A YARA "no match" result is not a safety guarantee and is not, by
  itself, a vulnerability.
- Findings that require an already-elevated attacker on the same
  machine are lower priority, but privilege-boundary mistakes are
  still welcome reports.

## License note

Parts of this codebase derive from the GPL-3.0 Optimizer project, so
the project remains under GPL-3.0 with that attribution until a
clean-room replacement of every derived part is proven complete.
Bundled third-party components keep their own licenses; see the
notices shipped with the app.
