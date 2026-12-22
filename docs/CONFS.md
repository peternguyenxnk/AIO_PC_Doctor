## Run AIO_PC_Doctor on Windows Server 2008-2012-2016-2019-2022

#### Some options might not work properly

- `` `AIO_PC_Doctor.exe /unsafe` ``

## How to restart in SAFE MODE / NORMAL easily

- `` `AIO_PC_Doctor.exe /restart=safemode` ``
- `` `AIO_PC_Doctor.exe /restart=normal` ``

## Display version info from command line using:

- `` `AIO_PC_Doctor.exe /version` ``

## You may disable specific tools for troubleshooting purposes

#### Available list:

- Hardware inspection utility (`indicium`)
- Common Apps downloader tool (`apps`)
- HOSTS Editor tool (`hosts`)
- UWP Apps Uninstaller (`uwp`)
- Startup items tool (`startup`)
- Cleaner utility (`cleaner`)
- Integrator tool (`integrator`)
- Pinger tool (`pinger`)

#### Examples

- `` `AIO_PC_Doctor.exe /disable=indicium,uwp` ``
- `` `AIO_PC_Doctor.exe /disable=indicium,uwp,hosts` ``

## Disable or Reset svchost process splitting mechanism

### Reduces the amount of svchost processes running, improving RAM usage

### To disable it, you need to provide your amount of RAM using this command (example for 8GB RAM):

`AIO_PC_Doctor.exe /svchostsplit=8`

#### Reset the mechanism to its default configuration using: ####
`AIO_PC_Doctor.exe /resetsvchostsplit`

## Reset AIO_PC_Doctor configuration might fix it when can't open

`AIO_PC_Doctor.exe /repair`

## How to disable/enable HPET (High Precision Event Timer) in order to gain a boost when gaming [use at your own risk!] ##

- `AIO_PC_Doctor.exe /disablehpet`
- `AIO_PC_Doctor.exe /enablehpet`

---

> Documentation standard: clear positioning · honest status · highlights · Mermaid architecture — see [docs/DOCUMENTATION_STANDARD.md](../docs/DOCUMENTATION_STANDARD.md). Feature changes update README in the same commit.
