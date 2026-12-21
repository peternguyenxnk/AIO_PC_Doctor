# Common Apps catalog format

`feed.json` describes applications shown in Common Apps. Entries must use
official publisher download pages or official direct-download URLs. Do not add
repacked installers, unofficial mirrors, or icons copied without permission.

## Entry fields

- `Title`: official application name.
- `Link`: 32-bit download URL, or the only available download URL.
- `Link64`: 64-bit download URL when available.
- `Tag`: stable identifier beginning with `c`, without spaces.
- `Image`: application icon file or URL accepted by the catalog loader.
- `Group`: one of `SystemTools`, `Internet`, `Coding`, or `GraphicsSound`.

## Example

```json
{
  "Title": "Example App",
  "Link": "https://publisher.example/download/x86",
  "Link64": "https://publisher.example/download/x64",
  "Tag": "cExampleApp",
  "Image": "example-app.png",
  "Group": "SystemTools"
}
```

Icons should be original, publisher-provided under a clear license, or a
simple generated initial mark. Keep the existing file name, dimensions, and
layout when replacing an icon during clean-room phase 1.
