using System;
namespace AIO_PC_Doctor {
 // Phase B7: copy-ready ticket summary. Plain text, no secrets.
 internal static class TicketSummary {
  internal static string Build(string problem, string checks, string actions, string result) {
   return "Problem: " + (problem ?? "") + "\nChecks: " + (checks ?? "") +
     "\nActions: " + (actions ?? "") + "\nResult: " + (result ?? "") +
     "\n-- AIO_PC_Doctor by Peter Nguyen";
  }
 }
}
