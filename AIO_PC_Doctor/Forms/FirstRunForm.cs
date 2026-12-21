// First-run language picker.  The designer surface still carries the
// full legacy language list; at load time only English, Vietnamese
// and Simplified Chinese stay visible, stacked together, with
// English preselected.  Every other entry maps to English if it is
// ever shown again, exactly as the original handlers did.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class FirstRunForm : Form {
        // The three languages the UI actually ships in.
        private static readonly string[] SupportedRadios =
        {
            "radioEnglish", "radioVietnam", "radioChinese"
        };

        public FirstRunForm()
        {
            InitializeComponent();
            DoubleBuffered = true;
            OptionsHelper.ApplyTheme(this);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void FirstRunForm_Load(object sender, EventArgs e)
        {
            Text = Constants.APP_NAME + " — Choose Language";
            radioEnglish.Text = Constants.ENGLISH;
            radioVietnam.Text = Constants.VIETNAMESE;
            radioChinese.Text = Constants.CHINESE;

            var kept = new List<RadioButton>();
            HideUnsupportedLanguageControls(this, kept);
            StackKeptChoices(kept);

            // Default language is English on first launch.
            radioEnglish.Checked = true;
        }

        // Hide every unsupported language entry (and all flag
        // pictures), collecting the supported radios that remain.
        private static void HideUnsupportedLanguageControls(
            Control root, List<RadioButton> kept)
        {
            foreach (Control child in root.Controls)
            {
                var radio = child as RadioButton;
                if (radio != null)
                {
                    if (Array.IndexOf(SupportedRadios, radio.Name) >= 0)
                        kept.Add(radio);
                    else
                        radio.Visible = false;
                }
                else if (child is PictureBox)
                {
                    child.Visible = false;
                }
                if (child.HasChildren)
                    HideUnsupportedLanguageControls(child, kept);
            }
        }

        // Close the gaps left by the hidden entries: same parent,
        // sorted by their designer top, restacked from the first one.
        private static void StackKeptChoices(List<RadioButton> kept)
        {
            if (kept.Count <= 1) return;
            kept.Sort((a, b) => a.Top.CompareTo(b.Top));
            Control parent = kept[0].Parent;
            if (parent == null) return;
            foreach (RadioButton radio in kept)
                if (radio.Parent != parent) return;
            int top = kept[0].Top;
            int left = kept[0].Left;
            foreach (RadioButton radio in kept)
            {
                radio.AutoSize = true;
                radio.Location = new Point(left, top);
                top += radio.Height + 12;
            }
        }

        // Flag pictures forward their click to the matching radio.
        private static void ForwardClick(MoonRadio radio)
        {
            radio.PerformClick();
        }

        // Persist the chosen language and reload translations.
        private static void PersistLanguageChoice()
        {
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox86_Click(object sender, EventArgs e)
        {
            ForwardClick(radioEnglish);
        }

        private void pictureBox87_Click(object sender, EventArgs e)
        {
            ForwardClick(radioRussian);
        }

        private void pictureBox88_Click(object sender, EventArgs e)
        {
            ForwardClick(radioHellenic);
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            ForwardClick(radioTurkish);
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
            ForwardClick(radioGerman);
        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
            ForwardClick(radioSpanish);
        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {
            ForwardClick(radioPortuguese);
        }

        private void pictureBox5_Click(object sender, EventArgs e)
        {
            ForwardClick(radioFrench);
        }

        private void pictureBox6_Click(object sender, EventArgs e)
        {
            ForwardClick(radioItalian);
        }

        private void pictureBox7_Click(object sender, EventArgs e)
        {
            ForwardClick(radioChinese);
        }

        private void pictureBox8_Click(object sender, EventArgs e)
        {
            ForwardClick(radioCzech);
        }

        private void pictureBox9_Click(object sender, EventArgs e)
        {
            ForwardClick(radioTaiwan);
        }

        private void pictureBox10_Click(object sender, EventArgs e)
        {
            ForwardClick(radioChinese);
        }

        private void pictureBox11_Click(object sender, EventArgs e)
        {
            ForwardClick(radioPolish);
        }

        private void pictureBox12_Click(object sender, EventArgs e)
        {
            ForwardClick(radioArabic);
        }

        private void pictureBox13_Click(object sender, EventArgs e)
        {
            ForwardClick(radioKurdish);
        }

        private void pictureBox14_Click(object sender, EventArgs e)
        {
            ForwardClick(radioHungarian);
        }

        private void pictureBox15_Click(object sender, EventArgs e)
        {
            ForwardClick(radioRomanian);
        }

        private void pictureBox16_Click(object sender, EventArgs e)
        {
            ForwardClick(radioDutch);
        }

        private void pictureBox17_Click(object sender, EventArgs e)
        {
            ForwardClick(radioJapanese);
        }

        private void pictureBox18_Click(object sender, EventArgs e)
        {
            ForwardClick(radioFarsi);
        }

        private void pictureBox19_Click(object sender, EventArgs e)
        {
            ForwardClick(radioNepali);
        }

        private void pictureBox22_Click(object sender, EventArgs e)
        {
            ForwardClick(radioVietnam);
        }

        private void pictureBox23_Click(object sender, EventArgs e)
        {
            ForwardClick(radioUrdu);
        }

        private void pictureBox25_Click(object sender, EventArgs e)
        {
            ForwardClick(radioCroatian);
        }

        private void pictureBox24_Click(object sender, EventArgs e)
        {
            ForwardClick(radioIndonesian);
        }

        private void radioEnglish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioRussian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioHellenic_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioTurkish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioGerman_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioSpanish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioPortuguese_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioFrench_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioitalian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioChinese_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.CN;
            PersistLanguageChoice();
        }

        private void radioCzech_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioTaiwan_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioKorean_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioPolish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioArabic_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioKurdish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioHungarian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioRomanian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioDutch_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioJapanese_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioFarsi_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioNepali_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioBulgarian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioUkrainian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioVietnam_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.VN;
            PersistLanguageChoice();
        }

        private void radioUrdu_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioCroatian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

        private void radioIndonesian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            PersistLanguageChoice();
        }

    }
}
