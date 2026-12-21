using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIO_PC_Doctor
{
    // Developer-only diagnostics. Not reachable from the normal UI.
    internal sealed class DebugHelper
    {
        // Lists translation keys present in English but missing in the
        // Indonesian table, to help translators spot gaps.
        internal static void FindDifferenceInTwoJsons()
        {
            JObject reference = JObject.Parse(Properties.Resources.EN);
            JObject compared = JObject.Parse(Properties.Resources.ID);

            HashSet<string> comparedKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (JProperty property in compared.Properties())
                comparedKeys.Add(property.Name);

            StringBuilder missing = new StringBuilder();
            foreach (JProperty property in reference.Properties())
            {
                if (!comparedKeys.Contains(property.Name))
                    missing.AppendLine(property.Name);
            }
            FluentMessageBox.Show(missing.ToString());
        }
    }
}
