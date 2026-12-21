// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.Collections;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Numeric-aware, case-insensitive ListView column comparer.</summary>
    internal sealed class ListViewColumnSorter : IComparer {
        public int CurrentColumn { get; set; }
        public SortOrder SortOrder { get; set; }
        public ListViewColumnSorter() { CurrentColumn = 0; SortOrder = SortOrder.None; }

        public int Compare(object x, object y) {
            if (SortOrder == SortOrder.None) return 0;
            ListViewItem a = x as ListViewItem, b = y as ListViewItem;
            if (a == null || b == null) return 0;
            string sa = Text(a), sb = Text(b);
            int result;
            double na, nb;
            bool aNum = double.TryParse(sa, out na), bNum = double.TryParse(sb, out nb);
            if (aNum && bNum) result = na.CompareTo(nb);
            else result = string.Compare(sa, sb, StringComparison.CurrentCultureIgnoreCase);
            return SortOrder == SortOrder.Descending ? -result : result;
        }
        string Text(ListViewItem item) {
            if (CurrentColumn < 0 || CurrentColumn >= item.SubItems.Count) return item.Text ?? "";
            return item.SubItems[CurrentColumn].Text ?? "";
        }
    }
}
