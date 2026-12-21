# Command-line options

Use the published executable name for your installed version. Examples below
use `AIO_PC_Doctor.exe` for brevity.

## Server and recovery switches

- `/unsafe`: opens tools that are normally hidden on Windows Server. Some
  options may not apply to server editions.
- `/restart=safemode`: restarts Windows in Safe Mode.
- `/restart=normal`: restarts Windows normally.
- `/version`: displays version information.
- `/repair`: resets AIO PC Doctor configuration when the application cannot
  open normally.

## Disable selected tools

Use a comma-separated list:

```text
AIO_PC_Doctor.exe /disable=indicium,uwp,hosts
```

Available identifiers are `indicium`, `apps`, `hosts`, `uwp`, `startup`,
`cleaner`, `integrator`, and `pinger`.

## Advanced switches

- `/svchostsplit=<RAM-GB>`: sets the svchost splitting threshold for the
  stated amount of RAM.
- `/resetsvchostsplit`: restores the default svchost splitting behaviour.
- `/disablehpet`: disables the High Precision Event Timer.
- `/enablehpet`: enables the High Precision Event Timer.

Advanced switches can affect stability, gaming, drivers, and services. Test
them on a recoverable machine and record the previous state before use.
