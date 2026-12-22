using System; using System.Collections.Generic;
namespace AIO_PC_Doctor {
 // Suspicious Ports watchlist. Risk + evidence + next check only;
 // never a "hacker detected" verdict. Ports per IANA assignments and
 // common RAT defaults documented by vendors/research.
 internal static class SuspiciousPorts {
  internal sealed class Risk {
   public int Port; public string Name; public string Why; public string Legit;
  }
  internal static readonly Risk[] Watchlist = new[] {
   new Risk{Port=4444,Name="Metasploit default",Why="Default reverse-shell handler port in Metasploit.",Legit="Rare; some dev tools."},
   new Risk{Port=1337,Name="Common RAT",Why="Frequently chosen by RATs/backdoors.",Legit="Some games/dev."},
   new Risk{Port=31337,Name="Back Orifice era",Why="Historic backdoor port, still reused.",Legit="Almost none."},
   new Risk{Port=5555,Name="ADB",Why="Android Debug Bridge; exposed ADB allows control.",Legit="Android dev/emulator."},
   new Risk{Port=5900,Name="VNC",Why="Remote desktop; weak/no auth common.",Legit="Managed VNC with auth."},
   new Risk{Port=3389,Name="RDP",Why="Remote Desktop; brute-force target when exposed.",Legit="Managed RDP behind VPN/NLA."},
   new Risk{Port=23,Name="Telnet",Why="Cleartext remote shell.",Legit="Legacy network gear only."},
   new Risk{Port=21,Name="FTP",Why="Cleartext credentials/files.",Legit="Legacy file transfer."},
  };
  internal static Risk For(int port) {
   foreach (var r in Watchlist) if (r.Port == port) return r;
   return null;
  }
 }
}
