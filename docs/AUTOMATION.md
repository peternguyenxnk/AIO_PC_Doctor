# Silent configuration templates

AIO PC Doctor can apply a reviewed JSON template without opening the main
window. Treat every template as executable configuration: read it first, test
it in a virtual machine, and keep a restore point or verified backup.

## Run a template

Download the template that matches the target Windows version from
`templates/` in this repository, edit a copy, then run:

```text
AIO_PC_Doctor_<version>.exe /config=template.json
```

`WindowsVersion` is required and must be one of `7`, `8`, `10`, or `11`.

## Main sections

- `Cleaner`: selects cleanup targets. Only enable locations you intend to
  clean.
- `Pinger`: selects a DNS provider or custom IPv4/IPv6 servers and can flush
  the DNS cache.
- `ProcessControl`: lists processes to prevent or allow, blocked extensions,
  and the action used for blocked extensions.
- `HostsEditor`: adds, blocks, or removes hosts-file entries. Blocked names
  are routed to `0.0.0.0`.
- `RegistryFix`: re-enables selected core Windows components.
- `Integrator`: adds or removes supported Explorer context-menu entries.
- `AdvancedTweaks`: contains higher-risk options such as HPET, verbose sign-in,
  registry backups, and svchost process splitting. Leave a value `null` when
  you do not want AIO PC Doctor to change it.

Example DNS section:

```json
"Pinger": {
  "SetDNS": "Cloudflare",
  "CustomDNSv4": [],
  "CustomDNSv6": [],
  "FlushDNSCache": true
}
```

Example hosts section:

```json
"HostsEditor": {
  "IncludeWwwCname": true,
  "Block": ["example.invalid"],
  "Remove": [],
  "Add": [
    { "Domain": "printer.local", "IPAddress": "192.168.1.50" }
  ]
}
```

## Safety checklist

1. Confirm the template targets the correct Windows version.
2. Remove every change you do not understand.
3. Test on a virtual-machine snapshot.
4. Restart when requested and verify networking, printing, sign-in, games,
   and business applications.
5. Keep the previous template so the change can be reviewed or reversed.
