using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // Inline actions a startup row can ask its owner to perform.
    internal enum StartupCardAction
    {
        LocateFile,
        LocateKey,
        Delete,
        Toggle
    }

    internal sealed class StartupCardActionEventArgs : EventArgs
    {
        internal StartupCardActionEventArgs(StartupCardAction action)
        {
            Action = action;
        }

        internal StartupCardAction Action { get; private set; }
    }

    // Owner-drawn row for one startup entry: selection box, program
    // icon, name over command line (plus an impact note when one
    // is known), a source badge, an enable switch where Windows
    // supports it, and locate / registry / delete buttons. There
    // are no child controls, so a long list stays cheap to paint.
    internal sealed class StartupCard : Control, IThemeable
    {
        // Hit zones. The text block reuses the check zone plus an
        // offset so it can carry its own tooltip.
        private const int ZoneNone = -1;
        private const int ZoneCheck = 0;
        private const int ZoneLocate = 1;
        private const int ZoneRegistry = 2;
        private const int ZoneDelete = 3;
        private const int ZoneToggle = 4;
        private const int ZoneText = ZoneCheck + 100;

        private readonly StartupItem entry;
        private readonly string badgeCaption;
        private readonly string impactCaption;

        private bool ticked;
        private bool pointerInside;
        private int hotZone = ZoneNone;
        private int pressedZone = ZoneNone;
        private Image entryIcon;
        private bool targetMissing;

        private Rectangle checkBox;
        private Rectangle iconBox;
        private Rectangle textBox;
        private Rectangle badgeBox;
        private Rectangle switchBox;
        private readonly Rectangle[] actionBoxes = new Rectangle[4];

        internal event EventHandler CheckedChanged;
        internal event EventHandler<StartupCardActionEventArgs> ActionInvoked;

        internal StartupCard(StartupItem item)
        {
            entry = item;
            badgeCaption = BadgeText(item);
            try
            {
                impactCaption = StartupHelper.ImpactText(StartupHelper.EstimateImpact(item));
            }
            catch
            {
                impactCaption = string.Empty;
            }

            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            TabStop = true;
            Height = Draw.SI(84);
            Margin = new Padding(0);
        }

        internal StartupItem Item { get { return entry; } }

        internal string Badge { get { return badgeCaption; } }

        internal bool CanLocateKey { get { return entry is RegistryStartupItem; } }

        internal bool CanToggle { get { return entry.CanToggle; } }

        // Entries Windows cannot switch count as enabled.
        internal bool IsItemEnabled { get { return !entry.CanToggle || entry.Enabled; } }

        /// <summary>Repaint after the entry's Enabled state changed.</summary>
        internal void RefreshState()
        {
            Invalidate();
        }

        // Captions for the inline actions and states. The owner
        // overwrites these with translations before showing rows.
        internal static string LocateFileText = "Locate file";
        internal static string LocateKeyText = "Find in Registry";
        internal static string DeleteText = "Delete";
        internal static string MissingText = "File not found";
        internal static string EnabledTipText = "Enabled at sign-in \u2014 click to disable";
        internal static string DisabledTipText = "Disabled \u2014 click to enable";
        internal static string DisabledText = "Disabled";

        internal ToolTip Tips { get; set; }

        internal bool Checked
        {
            get { return ticked; }
            set
            {
                if (ticked == value) return;
                ticked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Hand the card an icon copy; ownership passes to the card,
        /// which disposes the previous one.
        /// </summary>
        internal void SetIcon(Image icon, bool missing)
        {
            if (!ReferenceEquals(entryIcon, icon))
            {
                Image previous = entryIcon;
                entryIcon = icon;
                if (previous != null) previous.Dispose();
            }
            targetMissing = missing;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && entryIcon != null)
            {
                entryIcon.Dispose();
                entryIcon = null;
            }
            base.Dispose(disposing);
        }

        // Short origin label shown in the badge, e.g. which hive
        // and Run/RunOnce key, or which Startup folder.
        internal static string BadgeText(StartupItem item)
        {
            string kind = item.StartupType == StartupItemType.RunOnce ? "RunOnce" : "Run";
            switch (item.RegistryLocation)
            {
                case StartupItemLocation.HKCU:
                    return "HKCU \u00b7 " + kind;
                case StartupItemLocation.HKLM:
                    return "HKLM \u00b7 " + kind;
                case StartupItemLocation.HKLMWoW:
                    return "HKLM 32-bit \u00b7 " + kind;
                case StartupItemLocation.CUStartupFolder:
                    return "Startup folder \u00b7 User";
                case StartupItemLocation.LMStartupFolder:
                    return "Startup folder \u00b7 All users";
                default:
                    return item.ToString();
            }
        }

        public void ApplyTheme(Palette palette)
        {
            if (Parent != null) BackColor = Parent.BackColor;
            Invalidate();
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            if (Parent != null) BackColor = Parent.BackColor;
            base.OnParentBackColorChanged(e);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            ComputeZones();
        }

        // Lay out every painted region for the current size. The
        // right-hand cluster (badge, switch, three buttons) is
        // anchored to the right edge; text takes what remains.
        private void ComputeZones()
        {
            int h = Height;
            int pad = Draw.SI(14);

            int box = Draw.SI(18);
            checkBox = new Rectangle(pad, (h - box) / 2, box, box);

            int icon = Draw.SI(32);
            iconBox = new Rectangle(checkBox.Right + Draw.SI(14), (h - icon) / 2, icon, icon);

            int btn = Draw.SI(32);
            int gap = Draw.SI(4);
            int btnTop = (h - btn) / 2;
            int right = Width - Draw.SI(10);
            actionBoxes[ZoneDelete] = new Rectangle(right - btn, btnTop, btn, btn);
            actionBoxes[ZoneRegistry] = new Rectangle(
                actionBoxes[ZoneDelete].Left - gap - btn, btnTop, btn, btn);
            actionBoxes[ZoneLocate] = new Rectangle(
                actionBoxes[ZoneRegistry].Left - gap - btn, btnTop, btn, btn);

            // Reserve the switch column whenever the OS supports
            // it, even for rows that cannot toggle, so badges form
            // a straight column down the list.
            int badgeRight = actionBoxes[ZoneLocate].Left - Draw.SI(16);
            if (StartupApproval.IsSupported)
            {
                int tw = Draw.SI(40);
                int th = Draw.SI(20);
                switchBox = new Rectangle(badgeRight - tw, (h - th) / 2, tw, th);
                badgeRight = switchBox.Left - Draw.SI(20);
            }
            else
            {
                switchBox = Rectangle.Empty;
            }

            Size measured = TextRenderer.MeasureText(badgeCaption, BadgeFont,
                Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int badgeW = measured.Width + Draw.SI(20);
            int badgeH = Draw.SI(24);
            // Fixed-width slot keeps badges aligned; a longer
            // caption simply grows leftwards out of the slot.
            int slot = Math.Max(badgeW, Draw.SI(176));
            int badgeX = badgeRight - slot;
            badgeBox = new Rectangle(badgeX, (h - badgeH) / 2, badgeW, badgeH);

            int textX = iconBox.Right + Draw.SI(14);
            textBox = new Rectangle(textX, 0,
                Math.Max(0, badgeX - Draw.SI(16) - textX), h);
        }

        private static Font NameFont
        {
            get { return Typography.Get(10.5f, Typography.Weight.Semibold); }
        }

        private static Font DetailFont
        {
            get { return Typography.Get(9f, Typography.Weight.Regular); }
        }

        private static Font BadgeFont
        {
            get { return Typography.Get(8.5f, Typography.Weight.Regular); }
        }

        private int ZoneAt(Point pt)
        {
            if (actionBoxes[ZoneDelete].Contains(pt)) return ZoneDelete;
            if (CanLocateKey && actionBoxes[ZoneRegistry].Contains(pt)) return ZoneRegistry;
            if (actionBoxes[ZoneLocate].Contains(pt)) return ZoneLocate;
            if (CanToggle
                && Rectangle.Inflate(switchBox, Draw.SI(6), Draw.SI(8)).Contains(pt))
                return ZoneToggle;
            return ClientRectangle.Contains(pt) ? ZoneCheck : ZoneNone;
        }

        private string TipForZone(int zone)
        {
            switch (zone)
            {
                case ZoneLocate: return LocateFileText;
                case ZoneRegistry: return LocateKeyText;
                case ZoneDelete: return DeleteText;
                case ZoneToggle:
                    return entry.Enabled ? EnabledTipText : DisabledTipText;
            }
            if (textBox.Contains(PointToClient(Cursor.Position)))
            {
                string head = targetMissing
                    ? MissingText + Environment.NewLine + entry.FileLocation
                    : entry.FileLocation;
                return impactCaption.Length > 0
                    ? head + Environment.NewLine + impactCaption
                    : head;
            }
            return null;
        }

        private void SetHotZone(int zone)
        {
            if (hotZone == zone) return;
            hotZone = zone;
            if (Tips != null) Tips.SetToolTip(this, TipForZone(zone));
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            pointerInside = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            pointerInside = false;
            pressedZone = ZoneNone;
            SetHotZone(ZoneNone);
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int zone = ZoneAt(e.Location);
            // Text carries its own tooltip, so it counts as a
            // separate hot zone from the rest of the row.
            if (zone == ZoneCheck && textBox.Contains(e.Location)) zone = ZoneText;
            SetHotZone(zone);
            Cursor = zone == ZoneLocate || zone == ZoneRegistry
                || zone == ZoneDelete || zone == ZoneToggle
                ? Cursors.Hand
                : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                pressedZone = ZoneAt(e.Location);
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int pressed = pressedZone;
            pressedZone = ZoneNone;
            Invalidate();

            bool clickLanded = e.Button == MouseButtons.Left
                && pressed != ZoneNone
                && pressed == ZoneAt(e.Location);
            if (clickLanded)
            {
                switch (pressed)
                {
                    case ZoneCheck:
                        Checked = !Checked;
                        break;
                    case ZoneLocate:
                        RaiseAction(StartupCardAction.LocateFile);
                        break;
                    case ZoneRegistry:
                        RaiseAction(StartupCardAction.LocateKey);
                        break;
                    case ZoneDelete:
                        RaiseAction(StartupCardAction.Delete);
                        break;
                    case ZoneToggle:
                        RaiseAction(StartupCardAction.Toggle);
                        if (Tips != null) Tips.SetToolTip(this, TipForZone(ZoneToggle));
                        break;
                }
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                RaiseAction(StartupCardAction.Delete);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        private void RaiseAction(StartupCardAction action)
        {
            EventHandler<StartupCardActionEventArgs> handler = ActionInvoked;
            if (handler != null) handler(this, new StartupCardActionEventArgs(action));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill = pointerInside ? p.Layer1Hover : p.Layer1;
            var outline = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Draw.RoundedRect(outline, Draw.S(6)))
            using (var brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            if (Focused && ShowFocusCues)
            {
                var focus = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
                using (GraphicsPath path = Draw.RoundedRect(focus, Draw.S(5)))
                using (var pen = new Pen(p.TextPrimary, Draw.S(1.5f)))
                {
                    g.DrawPath(pen, path);
                }
            }

            DrawCheckBox(g, p);
            DrawIcon(g, p);
            DrawTextBlock(g, p, fill);
            DrawBadge(g, p);
            if (CanToggle) DrawSwitch(g, p, fill);

            DrawActionButton(g, p, ZoneLocate, fill);
            if (CanLocateKey) DrawActionButton(g, p, ZoneRegistry, fill);
            DrawActionButton(g, p, ZoneDelete, fill);
        }

        private void DrawCheckBox(Graphics g, Palette p)
        {
            var r = new RectangleF(checkBox.X + 0.5f, checkBox.Y + 0.5f,
                checkBox.Width - 1f, checkBox.Height - 1f);
            using (GraphicsPath path = Draw.RoundedRect(r, Draw.S(4)))
            {
                if (ticked)
                {
                    using (var brush = new SolidBrush(pointerInside ? p.AccentHover : p.Accent))
                        g.FillPath(brush, path);

                    float s = checkBox.Width;
                    using (var pen = new Pen(p.OnAccent, Draw.S(1.6f))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    })
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(checkBox.X + s * 0.26f, checkBox.Y + s * 0.52f),
                            new PointF(checkBox.X + s * 0.43f, checkBox.Y + s * 0.69f),
                            new PointF(checkBox.X + s * 0.75f, checkBox.Y + s * 0.33f)
                        });
                    }
                }
                else
                {
                    using (var brush = new SolidBrush(
                        pointerInside ? p.ControlHover : p.ControlFill))
                        g.FillPath(brush, path);
                    using (var pen = new Pen(pointerInside ? p.TextSecondary : p.StrokeStrong))
                        g.DrawPath(pen, path);
                }
            }
        }

        private void DrawIcon(Graphics g, Palette p)
        {
            if (entryIcon != null)
            {
                InterpolationMode previous = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (IsItemEnabled)
                {
                    g.DrawImage(entryIcon, iconBox);
                }
                else
                {
                    // Disabled entries fade to 40% opacity.
                    using (var attrs = new ImageAttributes())
                    {
                        attrs.SetColorMatrix(new ColorMatrix { Matrix33 = 0.4f });
                        g.DrawImage(entryIcon, iconBox, 0, 0,
                            entryIcon.Width, entryIcon.Height,
                            GraphicsUnit.Pixel, attrs);
                    }
                }
                g.InterpolationMode = previous;
                return;
            }

            // Placeholder window glyph while the real icon loads,
            // or when none could be extracted.
            Rectangle r = Rectangle.Inflate(iconBox, -Draw.SI(3), -Draw.SI(4));
            using (GraphicsPath path = Draw.RoundedRect(r, Draw.S(3)))
            using (var brush = new SolidBrush(p.ControlFill))
            using (var pen = new Pen(p.TextSecondary, Draw.S(1.2f)))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
                float titleBar = r.Top + Draw.S(6);
                g.DrawLine(pen, r.Left, titleBar, r.Right, titleBar);
            }
        }

        private void DrawTextBlock(Graphics g, Palette p, Color fill)
        {
            if (textBox.Width <= 0) return;

            Font nameFont = NameFont;
            Font detailFont = DetailFont;
            int nameH = TextRenderer.MeasureText(g, "Ag", nameFont,
                Size.Empty, TextFormatFlags.NoPadding).Height;
            int detailH = TextRenderer.MeasureText(g, "Ag", detailFont,
                Size.Empty, TextFormatFlags.NoPadding).Height;
            int gap = Draw.SI(2);
            int top = (Height - nameH - gap - detailH * 2 - gap) / 2;

            const TextFormatFlags lineFlags = TextFormatFlags.Left
                | TextFormatFlags.Top | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding
                | TextFormatFlags.NoPrefix;

            var nameRect = new Rectangle(textBox.Left, top, textBox.Width, nameH);
            if (IsItemEnabled)
            {
                TextRenderer.DrawText(g, entry.Name, nameFont, nameRect,
                    p.TextPrimary, fill, lineFlags);
            }
            else
            {
                DrawDisabledName(g, p, fill, nameFont, nameH, nameRect, lineFlags);
            }

            var detailRect = new Rectangle(textBox.Left, nameRect.Bottom + gap,
                textBox.Width, detailH);
            if (targetMissing)
            {
                string tag = MissingText + "  \u00b7  ";
                int tagW = TextRenderer.MeasureText(g, tag, detailFont, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding
                    | TextFormatFlags.NoPrefix).Width;
                TextRenderer.DrawText(g, tag, detailFont, detailRect,
                    p.Danger, fill, lineFlags);
                detailRect = new Rectangle(detailRect.Left + tagW, detailRect.Top,
                    Math.Max(0, detailRect.Width - tagW), detailRect.Height);
            }
            TextRenderer.DrawText(g, entry.FileLocation, detailFont, detailRect,
                p.TextSecondary, fill, lineFlags | TextFormatFlags.PathEllipsis);

            if (impactCaption.Length > 0)
            {
                var impactRect = new Rectangle(textBox.Left, detailRect.Bottom + gap,
                    textBox.Width, detailH);
                TextRenderer.DrawText(g, impactCaption, detailFont, impactRect,
                    p.TextSecondary, fill, lineFlags);
            }
        }

        // Dimmed name followed by a small Disabled pill.
        private void DrawDisabledName(Graphics g, Palette p, Color fill,
            Font nameFont, int nameH, Rectangle nameRect, TextFormatFlags lineFlags)
        {
            Font pillFont = BadgeFont;
            Size pillText = TextRenderer.MeasureText(g, DisabledText, pillFont,
                Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int pillW = pillText.Width + Draw.SI(14);
            int pillH = Math.Min(nameH, pillText.Height + Draw.SI(4));
            int pillGap = Draw.SI(8);

            int maxNameW = Math.Max(0, nameRect.Width - pillW - pillGap);
            int nameW = Math.Min(maxNameW,
                TextRenderer.MeasureText(g, entry.Name, nameFont, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding
                    | TextFormatFlags.NoPrefix).Width + 1);
            TextRenderer.DrawText(g, entry.Name, nameFont,
                new Rectangle(nameRect.Left, nameRect.Top, nameW, nameH),
                p.TextSecondary, fill, lineFlags);

            if (nameRect.Width < pillW) return;

            var pill = new Rectangle(
                nameRect.Left + nameW + (nameW > 0 ? pillGap : 0),
                nameRect.Top + (nameH - pillH) / 2, pillW, pillH);
            Color pillFill = p.IsDark
                ? ColorMath.Blend(fill, Color.White, 0.08)
                : ColorMath.Blend(fill, Color.Black, 0.06);
            var pillOutline = new RectangleF(pill.X + 0.5f, pill.Y + 0.5f,
                pill.Width - 1f, pill.Height - 1f);
            using (GraphicsPath path = Draw.RoundedRect(pillOutline, Draw.S(4)))
            using (var brush = new SolidBrush(pillFill))
            {
                g.FillPath(brush, path);
            }
            TextRenderer.DrawText(g, DisabledText, pillFont, pill,
                p.TextSecondary, pillFill,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private void DrawBadge(Graphics g, Palette p)
        {
            // Too narrow to show the badge without covering text.
            if (badgeBox.Left < textBox.Left) return;

            Color fill = p.IsDark
                ? ColorMath.Blend(p.Layer1, Color.White, 0.06)
                : ColorMath.Blend(p.Layer1, Color.Black, 0.04);
            var r = new RectangleF(badgeBox.X + 0.5f, badgeBox.Y + 0.5f,
                badgeBox.Width - 1f, badgeBox.Height - 1f);
            using (GraphicsPath path = Draw.RoundedRect(r, r.Height / 2f))
            using (var brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            TextRenderer.DrawText(g, badgeCaption, BadgeFont, badgeBox,
                p.TextSecondary, fill,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private void DrawSwitch(Graphics g, Palette p, Color cardFill)
        {
            bool on = entry.Enabled;
            bool hot = hotZone == ZoneToggle;
            bool pressed = hot && pressedZone == ZoneToggle;

            var track = new RectangleF(switchBox.X + 0.5f, switchBox.Y + 0.5f,
                switchBox.Width - 1f, switchBox.Height - 1f);
            float knob = track.Height * (pressed ? 0.70f : (hot ? 0.62f : 0.54f));
            float inset = (track.Height - knob) / 2f;
            float knobY = track.Y + inset;

            using (GraphicsPath path = Draw.RoundedRect(track, track.Height / 2f))
            {
                if (on)
                {
                    Color trackColour = pressed ? p.AccentPressed
                        : (hot ? p.AccentHover : p.Accent);
                    using (var brush = new SolidBrush(trackColour))
                        g.FillPath(brush, path);
                    using (var brush = new SolidBrush(p.OnAccent))
                        g.FillEllipse(brush, track.Right - inset - knob, knobY, knob, knob);
                }
                else
                {
                    Color trackColour = hot
                        ? ColorMath.Blend(cardFill, p.ControlHover, 0.8)
                        : ColorMath.Blend(cardFill, p.InputFill, 0.5);
                    using (var brush = new SolidBrush(trackColour))
                        g.FillPath(brush, path);
                    using (var pen = new Pen(p.ToggleOff))
                        g.DrawPath(pen, path);
                    using (var brush = new SolidBrush(p.ToggleOff))
                        g.FillEllipse(brush, track.X + inset, knobY, knob, knob);
                }
            }
        }

        private void DrawActionButton(Graphics g, Palette p, int zone, Color cardFill)
        {
            Rectangle r = actionBoxes[zone];
            bool hot = hotZone == zone;
            bool pressed = hot && pressedZone == zone;

            if (hot)
            {
                var rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
                Color hoverFill = pressed
                    ? p.ControlPressed
                    : (p.IsDark
                        ? ColorMath.Blend(cardFill, Color.White, 0.08)
                        : ColorMath.Blend(cardFill, Color.Black, 0.06));
                using (GraphicsPath path = Draw.RoundedRect(rf, Draw.S(4)))
                using (var brush = new SolidBrush(hoverFill))
                {
                    g.FillPath(brush, path);
                }
            }

            Color ink = hot
                ? (zone == ZoneDelete ? p.Danger : p.TextPrimary)
                : p.TextSecondary;
            int s = Draw.SI(16);
            var glyph = new Rectangle(r.X + (r.Width - s) / 2, r.Y + (r.Height - s) / 2, s, s);

            using (var pen = new Pen(ink, Draw.S(1.3f))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                float x = glyph.X;
                float y = glyph.Y;
                float w = glyph.Width;
                float h = glyph.Height;
                if (zone == ZoneLocate) DrawFolderGlyph(g, pen, x, y, w, h);
                else if (zone == ZoneRegistry) DrawCubesGlyph(g, pen, x, y, w, h);
                else if (zone == ZoneDelete) DrawTrashGlyph(g, pen, x, y, w, h);
            }
        }

        private static void DrawFolderGlyph(Graphics g, Pen pen,
            float x, float y, float w, float h)
        {
            using (var outline = new GraphicsPath())
            {
                outline.AddLines(new[]
                {
                    new PointF(x + 1, y + h * 0.82f),
                    new PointF(x + 1, y + h * 0.18f),
                    new PointF(x + w * 0.38f, y + h * 0.18f),
                    new PointF(x + w * 0.5f, y + h * 0.32f),
                    new PointF(x + w - 1, y + h * 0.32f),
                    new PointF(x + w - 1, y + h * 0.82f)
                });
                outline.CloseFigure();
                g.DrawPath(pen, outline);
            }
            g.DrawLine(pen, x + 1, y + h * 0.45f, x + w - 1, y + h * 0.45f);
        }

        private static void DrawCubesGlyph(Graphics g, Pen pen,
            float x, float y, float w, float h)
        {
            float q = w * 0.36f;
            g.DrawRectangle(pen, x + 1, y + h - 1 - q, q, q);
            g.DrawRectangle(pen, x + 1 + q, y + h - 1 - q, q, q);
            g.DrawRectangle(pen, x + 1, y + h - 1 - 2 * q, q, q);
            g.DrawRectangle(pen, x + w - 1 - q, y + 1, q, q);
        }

        private static void DrawTrashGlyph(Graphics g, Pen pen,
            float x, float y, float w, float h)
        {
            // Lid, handle, tapered bin and two ribs.
            g.DrawLine(pen, x + 1, y + h * 0.22f, x + w - 1, y + h * 0.22f);
            g.DrawLines(pen, new[]
            {
                new PointF(x + w * 0.36f, y + h * 0.22f),
                new PointF(x + w * 0.36f, y + 1),
                new PointF(x + w * 0.64f, y + 1),
                new PointF(x + w * 0.64f, y + h * 0.22f)
            });
            g.DrawLines(pen, new[]
            {
                new PointF(x + w * 0.18f, y + h * 0.22f),
                new PointF(x + w * 0.25f, y + h - 1),
                new PointF(x + w * 0.75f, y + h - 1),
                new PointF(x + w * 0.82f, y + h * 0.22f)
            });
            g.DrawLine(pen, x + w * 0.42f, y + h * 0.4f, x + w * 0.42f, y + h * 0.8f);
            g.DrawLine(pen, x + w * 0.58f, y + h * 0.4f, x + w * 0.58f, y + h * 0.8f);
        }
    }

    // Scrollable column of startup rows. Rows always span the
    // client width so there is never horizontal scrolling; hidden
    // rows take no space and an empty-state message is painted
    // when nothing is visible.
    public sealed class StartupList : Panel, IThemeable
    {
        private string emptyCaption = string.Empty;
        private readonly List<Control> displayOrder = new List<Control>();

        public StartupList()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.ResizeRedraw, true);
            AutoScroll = true;
        }

        public string EmptyText
        {
            get { return emptyCaption; }
            set
            {
                emptyCaption = value ?? string.Empty;
                Invalidate();
            }
        }

        /// <summary>
        /// Top-to-bottom display order. Controls missing from the
        /// list follow in collection order.
        /// </summary>
        internal void SetOrder(IEnumerable<Control> order)
        {
            displayOrder.Clear();
            displayOrder.AddRange(order);
            PerformLayout();
            Invalidate();
        }

        public void ApplyTheme(Palette palette)
        {
            if (Parent != null) BackColor = Parent.BackColor;
            ThemeManager.ThemeScrollbars(this);
            Invalidate();
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            if (Parent != null) BackColor = Parent.BackColor;
            base.OnParentBackColorChanged(e);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            int gap = Draw.SI(6);
            int y = AutoScrollPosition.Y;
            int width = Math.Max(0, ClientSize.Width - Draw.SI(2));

            var placed = new HashSet<Control>();
            foreach (Control c in displayOrder)
            {
                if (c.Parent != this) continue;
                placed.Add(c);
                y = PlaceRow(c, y, width, gap);
            }
            foreach (Control c in Controls)
            {
                if (placed.Contains(c)) continue;
                y = PlaceRow(c, y, width, gap);
            }

            base.OnLayout(levent);
        }

        private static int PlaceRow(Control c, int y, int width, int gap)
        {
            if (!LayoutUtil.IsShown(c)) return y;
            LayoutUtil.Arrange(c, new Rectangle(0, y, width, c.Height));
            return y + c.Height + gap;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (emptyCaption.Length == 0) return;

            foreach (Control c in Controls)
            {
                if (LayoutUtil.IsShown(c)) return;
            }

            Palette p = ThemeManager.Current;
            var area = new Rectangle(0, Draw.SI(48), ClientSize.Width, Draw.SI(60));
            TextRenderer.DrawText(e.Graphics, emptyCaption,
                Typography.Get(11f, Typography.Weight.Regular), area, p.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top
                | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
    }

    // Resolves startup command lines to executable paths and pulls
    // their icons, work that callers run off the UI thread. The
    // shared cache is locked; consumers get their own copies so a
    // cached bitmap is never painted from two threads at once.
    internal static class StartupIcons
    {
        private static readonly object cacheGate = new object();
        private static readonly Dictionary<string, Image> cache =
            new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static bool cacheClosed;

        internal sealed class Result
        {
            internal string Path;
            internal bool Missing;
            internal Image Icon;
        }

        internal static bool TryGetCached(string path, out Image icon)
        {
            lock (cacheGate)
            {
                if (cacheClosed)
                {
                    icon = null;
                    return false;
                }
                return cache.TryGetValue(path ?? string.Empty, out icon);
            }
        }

        /// <summary>
        /// Offer a freshly extracted icon to the cache and return
        /// the instance to use; an existing entry wins.
        /// </summary>
        internal static Image Store(string path, Image icon)
        {
            lock (cacheGate)
            {
                if (cacheClosed)
                {
                    if (icon != null) icon.Dispose();
                    return null;
                }

                Image existing;
                if (cache.TryGetValue(path ?? string.Empty, out existing))
                {
                    if (icon != null && !ReferenceEquals(icon, existing)) icon.Dispose();
                    return existing;
                }
                cache[path ?? string.Empty] = icon;
                return icon;
            }
        }

        /// <summary>
        /// Caller-owned copy of the icon for a path, extracting and
        /// caching it first when needed.
        /// </summary>
        internal static Bitmap LoadCopy(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            lock (cacheGate)
            {
                if (cacheClosed) return null;
                Image hit;
                if (cache.TryGetValue(path, out hit))
                    return hit == null ? null : new Bitmap(hit);
            }

            Result loaded = Load(path);

            lock (cacheGate)
            {
                if (cacheClosed)
                {
                    if (loaded.Icon != null) loaded.Icon.Dispose();
                    return null;
                }

                Image hit;
                if (cache.TryGetValue(path, out hit))
                {
                    if (loaded.Icon != null && !ReferenceEquals(loaded.Icon, hit))
                        loaded.Icon.Dispose();
                    return hit == null ? null : new Bitmap(hit);
                }

                cache[path] = loaded.Icon;
                return loaded.Icon == null ? null : new Bitmap(loaded.Icon);
            }
        }

        internal static void DisposeCache()
        {
            lock (cacheGate)
            {
                if (cacheClosed) return;
                cacheClosed = true;
                foreach (Image icon in cache.Values)
                {
                    if (icon != null) icon.Dispose();
                }
                cache.Clear();
            }
        }

        /// <summary>
        /// Best-effort executable path behind a startup command
        /// line, or null when nothing usable can be found.
        /// </summary>
        internal static string ResolvePath(StartupItem item)
        {
            try
            {
                string command = item.FileLocation;
                var folderItem = item as FolderStartupItem;
                if (string.IsNullOrWhiteSpace(command) && folderItem != null)
                    command = folderItem.Shortcut;
                if (string.IsNullOrWhiteSpace(command)) return null;

                command = Environment.ExpandEnvironmentVariables(command.Trim());
                string candidate = ExtractExecutable(command);

                candidate = candidate.Trim();
                if (candidate.Length == 0
                    || candidate.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                    return null;

                return Path.IsPathRooted(candidate)
                    ? candidate
                    : FindOnSearchPath(candidate);
            }
            catch
            {
                return null;
            }
        }

        private static string ExtractExecutable(string command)
        {
            if (command.StartsWith("\""))
            {
                int closing = command.IndexOf('"', 1);
                return closing > 1
                    ? command.Substring(1, closing - 1)
                    : command.Trim('"');
            }
            if (File.Exists(command)) return command;

            int exeAt = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeAt >= 0) return command.Substring(0, exeAt + 4);

            int spaceAt = command.IndexOf(' ');
            return spaceAt > 0 ? command.Substring(0, spaceAt) : command;
        }

        private static string FindOnSearchPath(string file)
        {
            var folders = new List<string>
            {
                Environment.SystemDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.Windows)
            };
            string pathVar = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathVar)) folders.AddRange(pathVar.Split(';'));

            foreach (string folder in folders)
            {
                if (string.IsNullOrWhiteSpace(folder)) continue;
                try
                {
                    string candidate = Path.Combine(folder.Trim(), file);
                    if (File.Exists(candidate)) return candidate;
                    if (!Path.HasExtension(candidate) && File.Exists(candidate + ".exe"))
                        return candidate + ".exe";
                }
                catch
                {
                    // A malformed PATH entry must not stop the search.
                }
            }
            return null;
        }

        /// <summary>
        /// Existence check plus icon extraction for one resolved
        /// path. Safe to run on a background thread.
        /// </summary>
        internal static Result Load(string path)
        {
            var result = new Result { Path = path };
            if (string.IsNullOrEmpty(path)) return result;

            try
            {
                if (!File.Exists(path))
                {
                    result.Missing = !Directory.Exists(path);
                    return result;
                }

                using (Icon icon = Icon.ExtractAssociatedIcon(path))
                {
                    if (icon != null) result.Icon = icon.ToBitmap();
                }
            }
            catch
            {
                result.Icon = null;
            }
            return result;
        }
    }
}
