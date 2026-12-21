# Common Apps catalog format

`feed.json` lists the applications shown in Common Apps. Each entry points
at an installer published by the application's own publisher. Do not add
repacked installers, unofficial mirrors, referral links, or icons copied
without permission.

## Entry fields

- `Title`: official application name. A community build must say so in
  the title (for example, "Chromium (Hibbiki build)").
- `Link`: 32-bit installer URL, or the only available installer URL.
- `Link64`: 64-bit installer URL when available.
- `Tag`: stable identifier beginning with `c`, without spaces. Tags are
  control names in the UI; do not rename an existing tag.
- `Image`: icon URL. Only the file name is used; it must match a file in
  `images/feed/` (and in `images/feed.zip` for the online feed).
- `Group`: one of `SystemTools`, `Internet`, `Coding`, or
  `GraphicsSound`. Entries with any other group are not shown.

## Rules for download URLs

- HTTPS only. The downloader refuses plain HTTP.
- The URL must return the installer file itself (`.exe` or `.msi`), not
  an HTML download page: the app saves the response as the installer.
- Prefer a publisher URL that always serves the current release. When a
  version is pinned in the URL, update it when the publisher ships a new
  release and remove the old pin.
- No version or checksum fields exist in this format; do not add fields
  the loader does not read.

Icons should be original, publisher-provided under a clear license, or a
simple generated initial mark. Keep the existing file name, dimensions,
and layout when replacing an icon.
