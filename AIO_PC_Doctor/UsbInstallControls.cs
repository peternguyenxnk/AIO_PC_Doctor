using System; using Microsoft.Win32;
namespace AIO_PC_Doctor {
 // USB storage + software install controls. Official policy keys.
 // Admin required; caller backs up .reg + restore point first.
 internal static class UsbInstallControls {
  const string UsbStor = @"SYSTEM\CurrentControlSet\Services\USBSTOR";
  const string Installer = @"SOFTWARE\Policies\Microsoft\Windows\Installer";
  internal static bool UsbBlocked() {
   try {
    using (var k = Registry.LocalMachine.OpenSubKey(UsbStor))
     return k != null && Convert.ToInt32(k.GetValue("Start", 3)) == 4;
   } catch { return false; }
  }
  internal static void SetUsbBlocked(bool block) {
   using (var k = Registry.LocalMachine.CreateSubKey(UsbStor))
    k.SetValue("Start", block ? 4 : 3, RegistryValueKind.DWord);
  }
  internal static bool MsiDisabled() {
   try {
    using (var k = Registry.LocalMachine.OpenSubKey(Installer))
     return k != null && Convert.ToInt32(k.GetValue("DisableMSI", 0)) != 0;
   } catch { return false; }
  }
  internal static void SetMsiDisabled(bool disable) {
   using (var k = Registry.LocalMachine.CreateSubKey(Installer))
    k.SetValue("DisableMSI", disable ? 2 : 0, RegistryValueKind.DWord);
  }
 }
}
