# Security Policy

## Supported scope

AIO PC Doctor is currently a dashboard pilot (version 1.0.2) with no approved
public release. Security fixes are applied to the `main` branch.

## Reporting a vulnerability

Please report security issues privately through GitHub Security Advisories
for this repository when available, or contact the maintainer using the
support details published in the application. Do not open a public issue with
exploit details, credentials, webhook URLs, tokens or personal data.

Include, where possible:

- Affected version or commit and Windows version.
- Steps to reproduce and the observed impact.
- Whether administrator rights, user interaction or a specific configuration
  are required.
- A redacted proof of concept. Never attach real secrets, reports containing
  personal data, or malware samples.

## Handling secrets

Real notification configuration belongs in local `config.js`, which is
git-ignored; only `config.example.js` with empty values is published. When
saved from the application, webhook URLs, bot tokens and SMTP passwords are
protected with Windows DPAPI for the current Windows account. If a secret is
ever committed, rotate it immediately — removing it from the latest commit
does not remove it from Git history.

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
