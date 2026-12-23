using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Standing rule, no exceptions: every workspace has an
    /// About / Giới thiệu tab, FIRST (leftmost) in its sub-tab strip,
    /// explaining all of its sub-tabs/features plus the underlying
    /// theory and international standards, so a new user understands
    /// what they are doing. A new feature updates its workspace About
    /// content (AboutContent.*.cs) in the same change.
    ///
    /// About is never auto-opened: the default selection is always a
    /// functional tab. Injection preserves the sub-tab that was
    /// selected before it ran (for example History &amp; Recovery
    /// landing on Restore &amp; Undo); if there was none, the first
    /// non-About tab is selected. After that the TabControl itself
    /// remembers the last sub-tab chosen in each workspace for the
    /// rest of the session, and anything that selects a sub-tab
    /// later - a user click or a Ctrl+K deep link - simply overrides
    /// this initial selection. Nothing here hooks selection changes,
    /// so deep links are never blocked or undone.
    ///
    /// Injection is central so panels stay untouched: if a workspace
    /// already hosts a sub-tab TabControl, About is rebuilt as the
    /// first page of that strip (Clear + Add, never Insert - see
    /// AddAboutTab); otherwise the existing content is wrapped as
    /// About | Main and Main is selected. Only an About page that is
    /// a DIRECT page of the host strip counts as an existing
    /// workspace About; a feature-level About nested deeper inside a
    /// sub-tab (Disk Health, Copy Queue, USB History, ...) does not
    /// block the workspace About - those nested Abouts sit first in
    /// their own strips instead. Each workspace is isolated in
    /// try/catch: an About failure can never break the workspace
    /// itself.</summary>
    public sealed partial class MainForm {
        void InitAboutTabs()
        {
            // ~4 s at startup (2026-12-23 log, pid 5544): building an
            // AboutPanel (RichTextBox + search row) for every
            // workspace up front, plus Clear/Add reparenting of every
            // sub-tab strip. The page/tab structure is still built
            // eagerly here (navigation, hero pills, Ctrl+K and the
            // About-first rule are unchanged), but the panel itself
            // is deferred to first show of its About page - one at a
            // time, like the gradual heavy panels, never all on a
            // tab switch (the old lazy-About handle exhaustion).
            // Per-workspace timing over 50 ms names any remaining
            // culprit instead of one opaque phase total.
            int built = 0, existing = 0, none = 0;
            foreach (TabPage page in tabCollection.TabPages)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    string mode = AddAboutTab(page);
                    if (mode == "existing") existing++;
                    else if (mode == "none") none++;
                    else built++;
                    if (sw.ElapsedMilliseconds >= 50)
                        AppLog.Info("startup", "about workspace=" +
                            page.Name + " mode=" + mode + " ms=" +
                            sw.ElapsedMilliseconds);
                }
                catch (Exception ex) { AppLog.Error("MainForm.AddAboutTab " + page.Name, ex); }
            }
            AppLog.Info("startup", "about tabs ready built=" + built +
                " existing=" + existing + " none=" + none +
                " panels=deferred-to-first-show" + AppLog.UiResources());
        }

        // About injection moves functional controls to an inner Main page.
        // Layout and scrolling must follow the control that owns their bounds.
        static void TrackWorkspaceLayout(Control anchor, Action arrange)
        {
            var page = anchor.Parent as ScrollableControl;
            LayoutEventHandler layout = (sender, args) => arrange();
            if (page != null) page.Layout += layout;
            anchor.ParentChanged += (sender, args) =>
            {
                if (page != null)
                {
                    page.Layout -= layout;
                    if (!page.Disposing) page.AutoScrollMinSize = System.Drawing.Size.Empty;
                }
                page = anchor.Parent as ScrollableControl;
                if (page != null) page.Layout += layout;
            };
        }

        // Returns the mode for the startup log: host / wrap /
        // existing / none. Callers that ignore it are unaffected.
        internal string AddAboutTab(TabPage workspace)
        {
            AboutSection[] sections = AboutContent.For(workspace.Name);
            if (sections == null || sections.Length == 0) return "none";

            TabControl host = FindSubTabHost(workspace);
            if (host != null)
            {
                if (HasExistingAbout(host)) return "existing";

                // Preserve the pre-injection selection (the default
                // functional tab); About must never become the
                // landing tab just because it is first.
                TabPage was = host.SelectedTab;
                var existing = new List<TabPage>();
                foreach (TabPage page in host.TabPages) existing.Add(page);
                TabPage about = NewAboutPage(workspace.Name, sections);

                // Clear + Add (about first, then the existing pages
                // in their original order), never Insert: inserting
                // into a TabControl whose handle is not created yet
                // produces a phantom page / index -1. Clear does not
                // dispose the pages; the same page objects go back
                // in, so controls, handlers and state are unchanged.
                host.SuspendLayout();
                try
                {
                    host.TabPages.Clear();
                    host.TabPages.Add(about);
                    foreach (TabPage page in existing)
                        host.TabPages.Add(page);
                }
                finally { host.ResumeLayout(false); }

                // Only assign when it actually changes: selecting a
                // page creates its controls' window handles, which
                // is exactly the startup cost being deferred.
                TabPage target = was != null && !IsAboutTab(was) &&
                        host.TabPages.Contains(was)
                    ? was
                    : FirstNonAboutPage(host);
                if (target != null && host.SelectedTab != target)
                    host.SelectedTab = target;
                return "host";
            }

            // No sub-tabs yet: wrap current content beside About,
            // About first, Main selected.
            var tabs = new MoonTabs
            {
                Dock = DockStyle.Fill,
                Alignment = TabAlignment.Top,
                Font = Typography.Get(10f, Typography.Weight.Semibold)
            };
            var main = NewWorkspacePage("workspaceMainPage", AboutContent.Pick("Main", "Chính", "主要"));
            main.AutoScroll = true;
            TabPage aboutPage = NewAboutPage(workspace.Name, sections);
            var moved = new List<Control>();
            foreach (Control child in workspace.Controls) moved.Add(child);
            workspace.SuspendLayout();
            try
            {
                foreach (Control child in moved)
                {
                    workspace.Controls.Remove(child);
                    main.Controls.Add(child);
                }
                tabs.TabPages.Add(aboutPage);
                tabs.TabPages.Add(main);
                workspace.Controls.Add(tabs);
                // About is first but never the landing tab.
                tabs.SelectedTab = main;
            }
            finally { workspace.ResumeLayout(false); }
            return "wrap";
        }

        // Only a DIRECT page of the host strip counts as the
        // workspace About (a tab named or titled About in
        // EN/VI/zh-Hans). A feature-level About nested inside one
        // of the sub-tabs must not suppress the workspace About -
        // that is what previously left the Hardware (indiciumTab)
        // and Utilities workspace sections unreachable.
        static bool HasExistingAbout(TabControl host)
        {
            foreach (TabPage page in host.TabPages)
                if (IsAboutTab(page)) return true;
            return false;
        }

        // First functional (non-About) page of a strip, or null when
        // the strip holds only About. Removal fallbacks in the host
        // wrappers use this instead of SelectedIndex = 0, which is
        // About now that About is first.
        static TabPage FirstNonAboutPage(TabControl tabs)
        {
            if (tabs == null) return null;
            foreach (TabPage page in tabs.TabPages)
                if (!IsAboutTab(page)) return page;
            return null;
        }

        // Functional pages in a strip; About alone does not keep a
        // host workspace alive after its sub-tabs are removed.
        static int NonAboutTabCount(TabControl tabs)
        {
            if (tabs == null) return 0;
            int count = 0;
            foreach (TabPage page in tabs.TabPages)
                if (!IsAboutTab(page)) count++;
            return count;
        }

        static bool IsAboutTab(TabPage page)
        {
            if (!string.IsNullOrEmpty(page.Name) &&
                page.Name.IndexOf("about", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            string text = (page.Text ?? string.Empty).Trim();
            return string.Equals(text, "About", StringComparison.OrdinalIgnoreCase) ||
                text == "Giới thiệu" ||
                text == "关于";
        }

        // These pages are inserted after the initial theme walk. Color the
        // exposed margins before first paint without re-theming their contents.
        static TabPage NewWorkspacePage(string name, string title)
        {
            var palette = ThemeManager.Current;
            return new TabPage(title)
            {
                Name = name,
                UseVisualStyleBackColor = false,
                BackColor = palette.WindowBg,
                ForeColor = palette.TextPrimary
            };
        }

        TabPage NewAboutPage(string workspaceName, AboutSection[] sections)
        {
            var page = NewWorkspacePage("aboutTabPage", AboutContent.Pick("About", "Giới thiệu", "关于"));
            page.Margin = new Padding(0);
            page.Padding = new Padding(0);
            // Deferred panel (see InitAboutTabs): the AboutPanel
            // (RichTextBox + search row, ~6 handles) is built on
            // first show of THIS page only, in the then-current
            // language/theme, so startup neither builds ~30 panels
            // nor pays their handles (733 at ctor complete,
            // 2026-12-23 log). Presentation is the locked
            // AboutPanel unchanged; a build failure is logged and
            // retried on the next show, never a blank dead tab.
            page.VisibleChanged += (sender, args) =>
            {
                if (!page.Visible || page.IsDisposed) return;
                foreach (Control child in page.Controls)
                    if (child is AboutPanel) return;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    page.Controls.Add(new AboutPanel(sections));
                    AppLog.Info("startup", "about panel built workspace=" +
                        workspaceName + " ms=" + sw.ElapsedMilliseconds +
                        AppLog.UiResources());
                }
                catch (Exception ex)
                {
                    AppLog.Error("MainForm.NewAboutPage " + workspaceName, ex);
                }
            };
            return page;
        }

        // First TabControl below the workspace that hosts sub-tabs.
        // The main sidebar TabControl itself is never a candidate.
        TabControl FindSubTabHost(Control root)
        {
            var queue = new Queue<Control>();
            foreach (Control child in root.Controls) queue.Enqueue(child);
            while (queue.Count > 0)
            {
                Control current = queue.Dequeue();
                TabControl tabs = current as TabControl;
                if (tabs != null && !ReferenceEquals(tabs, tabCollection) &&
                    tabs.TabPages.Count > 0)
                    return tabs;
                foreach (Control child in current.Controls) queue.Enqueue(child);
            }
            return null;
        }
    }
}
