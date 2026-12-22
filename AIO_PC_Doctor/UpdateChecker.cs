using System;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AIO_PC_Doctor {
 // Item 13: opt-in auto-update check. Contacts GitHub only when the
 // user explicitly clicks Check; verifies nothing is downloaded
 // automatically. Caller compares tag with Program version and shows
 // the release page link; download stays manual + checksum-checked.
 internal static class UpdateChecker {
  internal const string RepoUrl = "https://github.com/peternguyenxnk/AIO_PC_Doctor";

  internal static async Task<string> LatestTagAsync() {
   using (var wc = new WebClient()) {
    wc.Headers.Add("User-Agent", "AIO_PC_Doctor");
    string json = await wc.DownloadStringTaskAsync(
      "https://api.github.com/repos/peternguyenxnk/AIO_PC_Doctor/releases/latest");
    // Use proper JSON parsing instead of manual string indexing.
    var doc = JObject.Parse(json);
    var tag = doc["tag_name"]?.Value<string>();
    return string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();
   }
  }
 }
}
