using System;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class FirstRunForm : Form {
        public FirstRunForm()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            OptionsHelper.ApplyTheme(this);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void FirstRunForm_Load(object sender, EventArgs e)
        {
            this.Text = Constants.APP_NAME + " — Choose Language";
            radioEnglish.Text = Constants.ENGLISH;
            radioVietnam.Text = Constants.VIETNAMESE;
            radioChinese.Text = Constants.CHINESE;

            // Supported UI languages: English, Vietnamese and
            // Simplified Chinese. Hide every other language entry
            // (and the flag pictures) left in the designer layout,
            // then stack the three remaining choices together.
            System.Collections.Generic.List<RadioButton> kept =
                new System.Collections.Generic.List<RadioButton>();
            HideUnsupportedLanguageControls(this, kept);
            if (kept.Count > 1)
            {
                kept.Sort(delegate(RadioButton a, RadioButton b)
                {
                    return a.Top.CompareTo(b.Top);
                });
                Control parent = kept[0].Parent;
                bool sameParent = parent != null;
                foreach (RadioButton r in kept)
                    if (r.Parent != parent) sameParent = false;
                if (sameParent)
                {
                    int top = kept[0].Top;
                    int left = kept[0].Left;
                    foreach (RadioButton r in kept)
                    {
                        r.AutoSize = true;
                        r.Location = new System.Drawing.Point(left, top);
                        top += r.Height + 12;
                    }
                }
            }

            // Default language is English on first launch
            radioEnglish.Checked = true;
        }

        private static void HideUnsupportedLanguageControls(
            Control root, System.Collections.Generic.List<RadioButton> kept)
        {
            foreach (Control c in root.Controls)
            {
                RadioButton radio = c as RadioButton;
                if (radio != null)
                {
                    if (radio.Name == "radioEnglish" ||
                        radio.Name == "radioVietnam" ||
                        radio.Name == "radioChinese")
                        kept.Add(radio);
                    else
                        radio.Visible = false;
                }
                else if (c is PictureBox)
                {
                    c.Visible = false;
                }
                if (c.HasChildren)
                    HideUnsupportedLanguageControls(c, kept);
            }
        }

        private void pictureBox86_Click(object sender, EventArgs e)
        {
            radioEnglish.PerformClick();
        }

        private void pictureBox87_Click(object sender, EventArgs e)
        {
            radioRussian.PerformClick();
        }

        private void pictureBox88_Click(object sender, EventArgs e)
        {
            radioHellenic.PerformClick();
        }

        private void radioEnglish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioRussian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioHellenic_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            radioTurkish.PerformClick();
        }

        private void radioTurkish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioGerman_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
            radioGerman.PerformClick();
        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
            radioSpanish.PerformClick();
        }

        private void radioSpanish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioPortuguese_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {
            radioPortuguese.PerformClick();
        }

        private void radioFrench_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox5_Click(object sender, EventArgs e)
        {
            radioFrench.PerformClick();
        }

        private void radioitalian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox6_Click(object sender, EventArgs e)
        {
            radioItalian.PerformClick();
        }

        private void pictureBox7_Click(object sender, EventArgs e)
        {
            radioChinese.PerformClick();
        }

        private void radioChinese_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.CN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox8_Click(object sender, EventArgs e)
        {
            radioCzech.PerformClick();
        }

        private void radioCzech_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioTaiwan_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox9_Click(object sender, EventArgs e)
        {
            radioTaiwan.PerformClick();
        }

        private void radioKorean_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox10_Click(object sender, EventArgs e)
        {
            radioChinese.PerformClick();
        }

        private void pictureBox11_Click(object sender, EventArgs e)
        {
            radioPolish.PerformClick();
        }

        private void radioPolish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioArabic_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox12_Click(object sender, EventArgs e)
        {
            radioArabic.PerformClick();
        }

        private void pictureBox13_Click(object sender, EventArgs e)
        {
            radioKurdish.PerformClick();
        }

        private void radioKurdish_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox14_Click(object sender, EventArgs e)
        {
            radioHungarian.PerformClick();
        }

        private void radioHungarian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioRomanian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox15_Click(object sender, EventArgs e)
        {
            radioRomanian.PerformClick();
        }

        private void radioDutch_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox16_Click(object sender, EventArgs e)
        {
            radioDutch.PerformClick();
        }

        private void radioJapanese_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox17_Click(object sender, EventArgs e)
        {
            radioJapanese.PerformClick();
        }

        private void radioFarsi_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox18_Click(object sender, EventArgs e)
        {
            radioFarsi.PerformClick();
        }

        private void pictureBox19_Click(object sender, EventArgs e)
        {
            radioNepali.PerformClick();
        }

        private void radioNepali_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioBulgarian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioUkrainian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioVietnam_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.VN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox22_Click(object sender, EventArgs e)
        {
            radioVietnam.PerformClick();
        }

        private void pictureBox23_Click(object sender, EventArgs e)
        {
            radioUrdu.PerformClick();
        }

        private void radioUrdu_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void pictureBox25_Click(object sender, EventArgs e)
        {
            radioCroatian.PerformClick();
        }

        private void pictureBox24_Click(object sender, EventArgs e)
        {
            radioIndonesian.PerformClick();
        }

        private void radioCroatian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }

        private void radioIndonesian_CheckedChanged(object sender, EventArgs e)
        {
            OptionsHelper.CurrentOptions.LanguageCode = LanguageCode.EN;
            OptionsHelper.SaveSettings();
            OptionsHelper.LoadTranslation();
        }
    }
}
