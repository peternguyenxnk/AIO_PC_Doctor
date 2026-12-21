using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Themed modal prompt with the familiar <see cref="MessageBox"/> call shape.
    /// Only the four button sets the application uses are supported; anything
    /// else is rejected instead of being silently approximated.
    /// </summary>
    internal static class FluentMessageBox {
        internal static DialogResult Show(string text)
        {
            return Show(null, text, Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        internal static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(null, text, caption, buttons, icon);
        }

        internal static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            OptionsHelper.SyncPalette();

            using (PromptForm prompt = new PromptForm(text, caption, buttons, icon))
            {
                IWin32Window host = owner ?? VisibleForm();
                prompt.StartPosition = host == null
                    ? FormStartPosition.CenterScreen
                    : FormStartPosition.CenterParent;
                return host == null ? prompt.ShowDialog() : prompt.ShowDialog(host);
            }
        }

        // A prompt with no explicit owner still belongs on top of the window
        // the user is looking at, so prefer the active form and otherwise
        // take the first visible one.
        static IWin32Window VisibleForm()
        {
            Form active = Form.ActiveForm;
            if (active != null && !active.IsDisposed && active.Visible) return active;

            foreach (Form candidate in Application.OpenForms)
                if (!candidate.IsDisposed && candidate.Visible) return candidate;

            return null;
        }

        // Button captions follow the loaded UI language when a translation
        // exists; a missing or blank entry falls back to English.
        static string Caption(string key, string english)
        {
            try
            {
                JObject table = OptionsHelper.TranslationList as JObject;
                JToken entry;
                if (table != null && table.TryGetValue(key, out entry))
                {
                    string translated = entry.ToString();
                    if (!string.IsNullOrWhiteSpace(translated)) return translated;
                }
            }
            catch { }

            return english;
        }

        sealed class Choice {
            internal readonly string Label;
            internal readonly DialogResult Outcome;
            internal int Width;

            internal Choice(string label, DialogResult outcome)
            {
                Label = label;
                Outcome = outcome;
            }

            // Dismissive answers read as secondary actions; the affirmative
            // answer carries the accent.
            internal ButtonKind Kind
            {
                get
                {
                    return Outcome == DialogResult.No || Outcome == DialogResult.Cancel
                        ? ButtonKind.Standard
                        : ButtonKind.Primary;
                }
            }
        }

        static List<Choice> ChoicesFor(MessageBoxButtons set)
        {
            switch (set)
            {
                case MessageBoxButtons.OK:
                    return new List<Choice> { new Choice(Caption("btnOk", "OK"), DialogResult.OK) };
                case MessageBoxButtons.YesNo:
                    return new List<Choice> {
                        new Choice(Caption("btnYes", "Yes"), DialogResult.Yes),
                        new Choice(Caption("btnNo", "No"), DialogResult.No)
                    };
                case MessageBoxButtons.OKCancel:
                    return new List<Choice> {
                        new Choice(Caption("btnOk", "OK"), DialogResult.OK),
                        new Choice(Caption("cancelBackup", "Cancel"), DialogResult.Cancel)
                    };
                case MessageBoxButtons.YesNoCancel:
                    return new List<Choice> {
                        new Choice(Caption("btnYes", "Yes"), DialogResult.Yes),
                        new Choice(Caption("btnNo", "No"), DialogResult.No),
                        new Choice(Caption("cancelBackup", "Cancel"), DialogResult.Cancel)
                    };
                default:
                    throw new NotSupportedException("The requested message box button set is not supported.");
            }
        }

        static bool ReadsRightToLeft(LanguageCode language)
        {
            return language == LanguageCode.AR || language == LanguageCode.KU
                || language == LanguageCode.FA || language == LanguageCode.UR;
        }

        /// <summary>All measurements for one prompt, in device pixels.</summary>
        struct Metrics {
            internal int Pad;
            internal int Gap;
            internal int IconSide;
            internal int IconGap;
            internal int TextWidth;
            internal int TextHeight;
            internal int BodyHeight;
            internal int ClientWidth;
            internal int ClientHeight;
            internal int FooterTop;
            internal bool Scrolls;
        }

        sealed class PromptForm : Form {
            // Logical-pixel limits: long messages wrap, then scroll, rather
            // than growing the dialog without bound.
            const int WidestText = 620;
            const int TallestBody = 440;

            readonly List<FluentButton> _actions = new List<FluentButton>();

            internal PromptForm(string text, string caption, MessageBoxButtons set, MessageBoxIcon icon)
            {
                string message = text ?? string.Empty;
                List<Choice> choices = ChoicesFor(set);
                Font bodyFont = Typography.Get(10f, Typography.Weight.Regular);
                Font actionFont = Typography.Get(9.5f, Typography.Weight.Semibold);
                Metrics m = Measure(message, icon, choices, bodyFont, actionFont);

                Palette palette = ThemeManager.Current;
                Text = string.IsNullOrWhiteSpace(caption) ? Application.ProductName : caption;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;
                ShowIcon = false;
                MinimizeBox = false;
                MaximizeBox = false;
                ControlBox = true;
                AutoScaleMode = AutoScaleMode.None;
                ClientSize = new Size(m.ClientWidth, m.ClientHeight);
                MinimumSize = Size.Empty;
                Font = bodyFont;
                BackColor = palette.WindowBg;
                ForeColor = palette.TextPrimary;
                KeyPreview = true;

                bool rtl = ReadsRightToLeft(OptionsHelper.CurrentOptions.LanguageCode);
                RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
                RightToLeftLayout = rtl;

                Controls.Add(BuildBody(message, icon, rtl, bodyFont, palette, m));
                BuildActions(choices, actionFont, m);
                WireKeyboardAndClose();
                ThemeManager.Apply(this);
            }

            static Metrics Measure(string message, MessageBoxIcon icon, List<Choice> choices, Font bodyFont, Font actionFont)
            {
                Metrics m = new Metrics {
                    Pad = Draw.SI(24),
                    Gap = Draw.SI(10),
                    IconSide = icon == MessageBoxIcon.None ? 0 : Draw.SI(42)
                };
                m.IconGap = m.IconSide > 0 ? Draw.SI(16) : 0;

                int widest = Draw.SI(WidestText);
                Size wrapped = TextRenderer.MeasureText(
                    message.Length == 0 ? " " : message, bodyFont,
                    new Size(widest, 10000),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
                m.TextWidth = Math.Max(Draw.SI(240), Math.Min(widest, wrapped.Width));
                m.TextHeight = Math.Max(Draw.SI(24), wrapped.Height);
                m.BodyHeight = Math.Max(m.IconSide, Math.Min(m.TextHeight, Draw.SI(TallestBody)));
                m.Scrolls = m.TextHeight > m.BodyHeight;

                int actionRow = 0;
                foreach (Choice choice in choices)
                {
                    int wanted = Math.Max(Draw.SI(88),
                        TextRenderer.MeasureText(choice.Label, actionFont).Width + Draw.SI(34));
                    choice.Width = Math.Min(Draw.SI(160), wanted);
                    actionRow += choice.Width;
                }
                if (choices.Count > 1) actionRow += (choices.Count - 1) * m.Gap;

                int content = m.IconSide + m.IconGap + m.TextWidth;
                m.ClientWidth = Math.Max(Draw.SI(360),
                    Math.Max(content + m.Pad * 2, actionRow + m.Pad * 2));
                m.FooterTop = m.Pad + m.BodyHeight + Draw.SI(16);
                m.ClientHeight = m.FooterTop + Draw.SI(58);
                return m;
            }

            Panel BuildBody(string message, MessageBoxIcon icon, bool rtl, Font bodyFont, Palette palette, Metrics m)
            {
                Panel body = new Panel {
                    AutoScroll = m.Scrolls,
                    BackColor = palette.WindowBg,
                    Location = new Point(m.Pad, m.Pad),
                    Size = new Size(m.ClientWidth - m.Pad * 2, m.BodyHeight),
                    TabStop = false
                };

                int textLeft = 0;
                if (m.IconSide > 0)
                {
                    body.Controls.Add(new PromptIcon(icon) {
                        Location = new Point(0, Math.Max(0, (m.BodyHeight - m.IconSide) / 2)),
                        Size = new Size(m.IconSide, m.IconSide)
                    });
                    textLeft = m.IconSide + m.IconGap;
                }

                int scrollbar = m.Scrolls ? SystemInformation.VerticalScrollBarWidth : 0;
                int room = Math.Max(Draw.SI(80), body.ClientSize.Width - textLeft - scrollbar);
                Label label = new Label {
                    AutoSize = true,
                    BackColor = palette.WindowBg,
                    Font = bodyFont,
                    Location = new Point(textLeft, Math.Max(0, (m.BodyHeight - m.TextHeight) / 2)),
                    MaximumSize = new Size(room, 0),
                    Text = message,
                    UseMnemonic = false,
                    TextAlign = rtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft
                };
                ThemeManager.SetRole(label, TextRole.Primary);
                body.Controls.Add(label);
                return body;
            }

            void BuildActions(List<Choice> choices, Font actionFont, Metrics m)
            {
                // Lay out right-to-left so the first (affirmative) choice
                // ends up leftmost in reading order; tab order still
                // follows the choice list.
                FluentButton[] placed = new FluentButton[choices.Count];
                int rightEdge = m.ClientWidth - m.Pad;
                for (int i = choices.Count - 1; i >= 0; i--)
                {
                    Choice choice = choices[i];
                    FluentButton button = new FluentButton {
                        DialogResult = choice.Outcome,
                        Font = actionFont,
                        Kind = choice.Kind,
                        Location = new Point(rightEdge - choice.Width, m.FooterTop),
                        Name = "button" + i,
                        Size = new Size(choice.Width, Draw.SI(34)),
                        TabIndex = i,
                        Text = choice.Label
                    };
                    Controls.Add(button);
                    placed[i] = button;
                    rightEdge -= choice.Width + m.Gap;
                }
                _actions.AddRange(placed);
            }

            FluentButton DismissiveAction()
            {
                foreach (FluentButton button in _actions)
                    if (button.DialogResult == DialogResult.Cancel
                        || button.DialogResult == DialogResult.No)
                        return button;
                return null;
            }

            void WireKeyboardAndClose()
            {
                if (_actions.Count == 0) return;

                AcceptButton = _actions[0];
                CancelButton = DismissiveAction() ?? _actions[0];

                // Closing from the title bar must answer the caller with
                // the same result Esc would have produced.
                FormClosing += (sender, args) =>
                {
                    if (DialogResult != DialogResult.None) return;
                    FluentButton dismissive = DismissiveAction();
                    DialogResult = dismissive != null
                        ? dismissive.DialogResult
                        : _actions[0].DialogResult;
                };
            }
        }

        /// <summary>Circular severity badge drawn beside the message.</summary>
        sealed class PromptIcon : Control, IThemeable {
            readonly MessageBoxIcon _severity;

            internal PromptIcon(MessageBoxIcon severity)
            {
                _severity = severity;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                    | ControlStyles.SupportsTransparentBackColor, true);
                TabStop = false;
                BackColor = Color.Transparent;
            }

            public void ApplyTheme(Palette palette)
            {
                BackColor = Color.Transparent;
                Invalidate();
            }

            void Appearance(Palette palette, out string glyph, out Color ink)
            {
                switch (_severity)
                {
                    case MessageBoxIcon.Error:
                        glyph = "×";
                        ink = palette.Danger;
                        break;
                    case MessageBoxIcon.Warning:
                        glyph = "!";
                        ink = palette.IsDark
                            ? Color.FromArgb(255, 190, 70)
                            : Color.FromArgb(153, 92, 0);
                        break;
                    case MessageBoxIcon.Question:
                        glyph = "?";
                        ink = palette.AccentText;
                        break;
                    default:
                        glyph = "i";
                        ink = palette.AccentText;
                        break;
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                Palette palette = ThemeManager.Current;
                string glyph;
                Color ink;
                Appearance(palette, out glyph, out ink);

                int diameter = Math.Min(Width, Height) - Draw.SI(2);
                Rectangle disc = new Rectangle(
                    (Width - diameter) / 2, (Height - diameter) / 2, diameter, diameter);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush fill = new SolidBrush(ColorMath.Blend(ink, palette.WindowBg, 0.88)))
                    e.Graphics.FillEllipse(fill, disc);

                TextRenderer.DrawText(e.Graphics, glyph,
                    Typography.Get(14f, Typography.Weight.Semibold), disc, ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.NoPadding);
            }
        }
    }
}
