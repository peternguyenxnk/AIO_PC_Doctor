// Designer surface of the first-run language picker.  Only
// English, Vietnamese and Simplified Chinese are shown at
// runtime (see FirstRunForm_Load); the remaining language
// entries stay in the layout, hidden, as before.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class FirstRunForm {
        // Designer-owned controls.  Field names and types are the
        // contract the rest of the partial class (and the
        // translation tables, which key off control names) rely on.
        private IContainer components = null;
        private PictureBox pictureBox88;
        private MoonRadio radioHellenic;
        private PictureBox pictureBox87;
        private MoonRadio radioEnglish;
        private MoonRadio radioRussian;
        private PictureBox pictureBox86;
        private FluentButton btnStart;
        private PictureBox pictureBox1;
        private MoonRadio radioTurkish;
        private MoonRadio radioGerman;
        private PictureBox pictureBox2;
        private MoonRadio radioSpanish;
        private PictureBox pictureBox3;
        private MoonRadio radioPortuguese;
        private PictureBox pictureBox4;
        private MoonRadio radioFrench;
        private PictureBox pictureBox5;
        private MoonRadio radioItalian;
        private PictureBox pictureBox6;
        private MoonRadio radioChinese;
        private PictureBox pictureBox7;
        private MoonRadio radioCzech;
        private PictureBox pictureBox8;
        private MoonRadio radioTaiwan;
        private PictureBox pictureBox9;
        private MoonRadio radioKorean;
        private PictureBox pictureBox10;
        private MoonRadio radioPolish;
        private PictureBox pictureBox11;
        private MoonRadio radioArabic;
        private PictureBox pictureBox12;
        private MoonRadio radioKurdish;
        private PictureBox pictureBox13;
        private MoonRadio radioHungarian;
        private PictureBox pictureBox14;
        private MoonRadio radioRomanian;
        private PictureBox pictureBox15;
        private MoonRadio radioDutch;
        private PictureBox pictureBox16;
        private PictureBox pictureBox17;
        private MoonRadio radioJapanese;
        private MoonRadio radioFarsi;
        private PictureBox pictureBox18;
        private MoonRadio radioNepali;
        private PictureBox pictureBox19;
        private MoonRadio radioUkrainian;
        private PictureBox pictureBox20;
        private MoonRadio radioBulgarian;
        private PictureBox pictureBox21;
        private MoonRadio radioVietnam;
        private PictureBox pictureBox22;
        private MoonRadio radioUrdu;
        private PictureBox pictureBox23;
        private MoonRadio radioIndonesian;
        private PictureBox pictureBox24;
        private MoonRadio radioCroatian;
        private PictureBox pictureBox25;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        // Build the designer surface in the original statement
        // order: create every control first, then configure them
        // section by section, then resume layout.  Splitting the
        // work into phase methods changes nothing at runtime -
        // the phases run back to back in declaration order.
        private void InitializeComponent()
        {
            var resources = new ComponentResourceManager(typeof(FirstRunForm));
            DesignerPhase01();
            DesignerPhase02();
            DesignerPhase03(resources);
        }

        // Create the controls and suspend layout.
        private void DesignerPhase01()
        {
            pictureBox88 = new PictureBox();
            pictureBox87 = new PictureBox();
            pictureBox86 = new PictureBox();
            btnStart = new FluentButton();
            pictureBox1 = new PictureBox();
            pictureBox2 = new PictureBox();
            pictureBox3 = new PictureBox();
            pictureBox4 = new PictureBox();
            pictureBox5 = new PictureBox();
            pictureBox6 = new PictureBox();
            pictureBox7 = new PictureBox();
            pictureBox8 = new PictureBox();
            pictureBox9 = new PictureBox();
            pictureBox10 = new PictureBox();
            radioKorean = new MoonRadio();
            radioTaiwan = new MoonRadio();
            radioCzech = new MoonRadio();
            radioChinese = new MoonRadio();
            radioItalian = new MoonRadio();
            radioFrench = new MoonRadio();
            radioPortuguese = new MoonRadio();
            radioSpanish = new MoonRadio();
            radioGerman = new MoonRadio();
            radioTurkish = new MoonRadio();
            radioHellenic = new MoonRadio();
            radioEnglish = new MoonRadio();
            radioRussian = new MoonRadio();
            radioPolish = new MoonRadio();
            pictureBox11 = new PictureBox();
            radioArabic = new MoonRadio();
            pictureBox12 = new PictureBox();
            radioKurdish = new MoonRadio();
            pictureBox13 = new PictureBox();
            radioHungarian = new MoonRadio();
            pictureBox14 = new PictureBox();
            radioRomanian = new MoonRadio();
            pictureBox15 = new PictureBox();
            radioDutch = new MoonRadio();
            pictureBox16 = new PictureBox();
            pictureBox17 = new PictureBox();
            radioJapanese = new MoonRadio();
            radioFarsi = new MoonRadio();
            pictureBox18 = new PictureBox();
            radioNepali = new MoonRadio();
            pictureBox19 = new PictureBox();
            radioUkrainian = new MoonRadio();
            pictureBox20 = new PictureBox();
            radioBulgarian = new MoonRadio();
            pictureBox21 = new PictureBox();
            radioVietnam = new MoonRadio();
            pictureBox22 = new PictureBox();
            radioUrdu = new MoonRadio();
            pictureBox23 = new PictureBox();
            radioIndonesian = new MoonRadio();
            pictureBox24 = new PictureBox();
            radioCroatian = new MoonRadio();
            pictureBox25 = new PictureBox();
            ((ISupportInitialize)pictureBox88).BeginInit();
            ((ISupportInitialize)pictureBox87).BeginInit();
            ((ISupportInitialize)pictureBox86).BeginInit();
            ((ISupportInitialize)pictureBox1).BeginInit();
            ((ISupportInitialize)pictureBox2).BeginInit();
            ((ISupportInitialize)pictureBox3).BeginInit();
            ((ISupportInitialize)pictureBox4).BeginInit();
            ((ISupportInitialize)pictureBox5).BeginInit();
            ((ISupportInitialize)pictureBox6).BeginInit();
            ((ISupportInitialize)pictureBox7).BeginInit();
            ((ISupportInitialize)pictureBox8).BeginInit();
            ((ISupportInitialize)pictureBox9).BeginInit();
            ((ISupportInitialize)pictureBox10).BeginInit();
            ((ISupportInitialize)pictureBox11).BeginInit();
            ((ISupportInitialize)pictureBox12).BeginInit();
            ((ISupportInitialize)pictureBox13).BeginInit();
            ((ISupportInitialize)pictureBox14).BeginInit();
            ((ISupportInitialize)pictureBox15).BeginInit();
            ((ISupportInitialize)pictureBox16).BeginInit();
            ((ISupportInitialize)pictureBox17).BeginInit();
            ((ISupportInitialize)pictureBox18).BeginInit();
            ((ISupportInitialize)pictureBox19).BeginInit();
            ((ISupportInitialize)pictureBox20).BeginInit();
            ((ISupportInitialize)pictureBox21).BeginInit();
            ((ISupportInitialize)pictureBox22).BeginInit();
            ((ISupportInitialize)pictureBox23).BeginInit();
            ((ISupportInitialize)pictureBox24).BeginInit();
            ((ISupportInitialize)pictureBox25).BeginInit();
            SuspendLayout();
        }

        // Configure pictureBox88 through radioDutch.
        private void DesignerPhase02()
        {
            // -- pictureBox88 --
            pictureBox88.Image = Properties.Resources.greece;
            pictureBox88.Location = new Point(13, 72);
            pictureBox88.Name = "pictureBox88";
            pictureBox88.Size = new Size(32, 19);
            pictureBox88.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox88.TabIndex = 83;
            pictureBox88.TabStop = false;
            pictureBox88.Click += pictureBox88_Click;
            // -- pictureBox87 --
            pictureBox87.Image = Properties.Resources.russia;
            pictureBox87.Location = new Point(13, 43);
            pictureBox87.Name = "pictureBox87";
            pictureBox87.Size = new Size(32, 19);
            pictureBox87.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox87.TabIndex = 82;
            pictureBox87.TabStop = false;
            pictureBox87.Click += pictureBox87_Click;
            // -- pictureBox86 --
            pictureBox86.Image = Properties.Resources.united_kingdom;
            pictureBox86.Location = new Point(13, 14);
            pictureBox86.Name = "pictureBox86";
            pictureBox86.Size = new Size(32, 19);
            pictureBox86.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox86.TabIndex = 81;
            pictureBox86.TabStop = false;
            pictureBox86.Click += pictureBox86_Click;
            // -- btnStart --
            btnStart.Anchor = ((AnchorStyles.Bottom | AnchorStyles.Left) | AnchorStyles.Right);
            btnStart.DialogResult = DialogResult.Cancel;
            btnStart.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            btnStart.Location = new Point(11, 464);
            btnStart.Margin = new Padding(2);
            btnStart.Name = "btnStart";
            btnStart.Kind = ButtonKind.Primary;
            btnStart.Size = new Size(406, 31);
            btnStart.TabIndex = 86;
            btnStart.Tag = "themeable";
            btnStart.Text = "✓";
            btnStart.Click += btnStart_Click;
            // -- pictureBox1 --
            pictureBox1.Image = Properties.Resources.turkey;
            pictureBox1.Location = new Point(213, 12);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(32, 19);
            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox1.TabIndex = 87;
            pictureBox1.TabStop = false;
            pictureBox1.Click += pictureBox1_Click;
            // -- pictureBox2 --
            pictureBox2.Image = Properties.Resources.germany;
            pictureBox2.Location = new Point(13, 101);
            pictureBox2.Name = "pictureBox2";
            pictureBox2.Size = new Size(32, 19);
            pictureBox2.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox2.TabIndex = 89;
            pictureBox2.TabStop = false;
            pictureBox2.Click += pictureBox2_Click;
            // -- pictureBox3 --
            pictureBox3.Image = Properties.Resources.spain;
            pictureBox3.Location = new Point(213, 41);
            pictureBox3.Name = "pictureBox3";
            pictureBox3.Size = new Size(32, 19);
            pictureBox3.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox3.TabIndex = 91;
            pictureBox3.TabStop = false;
            pictureBox3.Click += pictureBox3_Click;
            // -- pictureBox4 --
            pictureBox4.Image = Properties.Resources.brazil;
            pictureBox4.Location = new Point(213, 70);
            pictureBox4.Name = "pictureBox4";
            pictureBox4.Size = new Size(32, 19);
            pictureBox4.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox4.TabIndex = 93;
            pictureBox4.TabStop = false;
            pictureBox4.Click += pictureBox4_Click;
            // -- pictureBox5 --
            pictureBox5.Image = Properties.Resources.france;
            pictureBox5.Location = new Point(214, 99);
            pictureBox5.Name = "pictureBox5";
            pictureBox5.Size = new Size(32, 19);
            pictureBox5.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox5.TabIndex = 95;
            pictureBox5.TabStop = false;
            pictureBox5.Click += pictureBox5_Click;
            // -- pictureBox6 --
            pictureBox6.Image = Properties.Resources.italy;
            pictureBox6.Location = new Point(13, 130);
            pictureBox6.Name = "pictureBox6";
            pictureBox6.Size = new Size(32, 19);
            pictureBox6.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox6.TabIndex = 97;
            pictureBox6.TabStop = false;
            pictureBox6.Click += pictureBox6_Click;
            // -- pictureBox7 --
            pictureBox7.Image = Properties.Resources.china;
            pictureBox7.Location = new Point(214, 130);
            pictureBox7.Name = "pictureBox7";
            pictureBox7.Size = new Size(32, 19);
            pictureBox7.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox7.TabIndex = 99;
            pictureBox7.TabStop = false;
            pictureBox7.Click += pictureBox7_Click;
            // -- pictureBox8 --
            pictureBox8.Image = Properties.Resources.czech;
            pictureBox8.Location = new Point(13, 159);
            pictureBox8.Name = "pictureBox8";
            pictureBox8.Size = new Size(32, 19);
            pictureBox8.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox8.TabIndex = 101;
            pictureBox8.TabStop = false;
            pictureBox8.Click += pictureBox8_Click;
            // -- pictureBox9 --
            pictureBox9.Image = Properties.Resources.china;
            pictureBox9.Location = new Point(214, 160);
            pictureBox9.Name = "pictureBox9";
            pictureBox9.Size = new Size(32, 19);
            pictureBox9.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox9.TabIndex = 103;
            pictureBox9.TabStop = false;
            pictureBox9.Click += pictureBox9_Click;
            // -- pictureBox10 --
            pictureBox10.Image = Properties.Resources.korea;
            pictureBox10.Location = new Point(214, 189);
            pictureBox10.Name = "pictureBox10";
            pictureBox10.Size = new Size(32, 19);
            pictureBox10.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox10.TabIndex = 105;
            pictureBox10.TabStop = false;
            pictureBox10.Click += pictureBox10_Click;
            // -- radioKorean --
            radioKorean.AutoSize = true;
            radioKorean.Font = new Font("Segoe UI Semibold", 12F);
            radioKorean.ForeColor = Color.White;
            radioKorean.Location = new Point(254, 186);
            radioKorean.Margin = new Padding(2);
            radioKorean.Name = "radioKorean";
            radioKorean.Size = new Size(76, 25);
            radioKorean.TabIndex = 106;
            radioKorean.Tag = "";
            radioKorean.Text = "한국어";
            radioKorean.UseVisualStyleBackColor = true;
            radioKorean.CheckedChanged += radioKorean_CheckedChanged;
            // -- radioTaiwan --
            radioTaiwan.AutoSize = true;
            radioTaiwan.Font = new Font("Segoe UI Semibold", 12F);
            radioTaiwan.ForeColor = Color.White;
            radioTaiwan.Location = new Point(254, 157);
            radioTaiwan.Margin = new Padding(2);
            radioTaiwan.Name = "radioTaiwan";
            radioTaiwan.Size = new Size(96, 25);
            radioTaiwan.TabIndex = 104;
            radioTaiwan.Tag = "";
            radioTaiwan.Text = "繁體中文";
            radioTaiwan.UseVisualStyleBackColor = true;
            radioTaiwan.CheckedChanged += radioTaiwan_CheckedChanged;
            // -- radioCzech --
            radioCzech.AutoSize = true;
            radioCzech.Font = new Font("Segoe UI Semibold", 12F);
            radioCzech.ForeColor = Color.White;
            radioCzech.Location = new Point(53, 156);
            radioCzech.Margin = new Padding(2);
            radioCzech.Name = "radioCzech";
            radioCzech.Size = new Size(81, 25);
            radioCzech.TabIndex = 102;
            radioCzech.Tag = "";
            radioCzech.Text = "Čeština";
            radioCzech.UseVisualStyleBackColor = true;
            radioCzech.CheckedChanged += radioCzech_CheckedChanged;
            // -- radioChinese --
            radioChinese.AutoSize = true;
            radioChinese.Font = new Font("Segoe UI Semibold", 12F);
            radioChinese.ForeColor = Color.White;
            radioChinese.Location = new Point(254, 127);
            radioChinese.Margin = new Padding(2);
            radioChinese.Name = "radioChinese";
            radioChinese.Size = new Size(96, 25);
            radioChinese.TabIndex = 100;
            radioChinese.Tag = "";
            radioChinese.Text = "简体中文";
            radioChinese.UseVisualStyleBackColor = true;
            radioChinese.CheckedChanged += radioChinese_CheckedChanged;
            // -- radioItalian --
            radioItalian.AutoSize = true;
            radioItalian.Font = new Font("Segoe UI Semibold", 12F);
            radioItalian.ForeColor = Color.White;
            radioItalian.Location = new Point(53, 127);
            radioItalian.Margin = new Padding(2);
            radioItalian.Name = "radioItalian";
            radioItalian.Size = new Size(82, 25);
            radioItalian.TabIndex = 98;
            radioItalian.Tag = "";
            radioItalian.Text = "Italiano";
            radioItalian.UseVisualStyleBackColor = true;
            radioItalian.CheckedChanged += radioitalian_CheckedChanged;
            // -- radioFrench --
            radioFrench.AutoSize = true;
            radioFrench.Font = new Font("Segoe UI Semibold", 12F);
            radioFrench.ForeColor = Color.White;
            radioFrench.Location = new Point(254, 96);
            radioFrench.Margin = new Padding(2);
            radioFrench.Name = "radioFrench";
            radioFrench.Size = new Size(86, 25);
            radioFrench.TabIndex = 96;
            radioFrench.Tag = "";
            radioFrench.Text = "Français";
            radioFrench.UseVisualStyleBackColor = true;
            radioFrench.CheckedChanged += radioFrench_CheckedChanged;
            // -- radioPortuguese --
            radioPortuguese.AutoSize = true;
            radioPortuguese.Font = new Font("Segoe UI Semibold", 12F);
            radioPortuguese.ForeColor = Color.White;
            radioPortuguese.Location = new Point(253, 67);
            radioPortuguese.Margin = new Padding(2);
            radioPortuguese.Name = "radioPortuguese";
            radioPortuguese.Size = new Size(102, 25);
            radioPortuguese.TabIndex = 94;
            radioPortuguese.Tag = "";
            radioPortuguese.Text = "Português";
            radioPortuguese.UseVisualStyleBackColor = true;
            radioPortuguese.CheckedChanged += radioPortuguese_CheckedChanged;
            // -- radioSpanish --
            radioSpanish.AutoSize = true;
            radioSpanish.Font = new Font("Segoe UI Semibold", 12F);
            radioSpanish.ForeColor = Color.White;
            radioSpanish.Location = new Point(253, 38);
            radioSpanish.Margin = new Padding(2);
            radioSpanish.Name = "radioSpanish";
            radioSpanish.Size = new Size(84, 25);
            radioSpanish.TabIndex = 92;
            radioSpanish.Tag = "";
            radioSpanish.Text = "Español";
            radioSpanish.UseVisualStyleBackColor = true;
            radioSpanish.CheckedChanged += radioSpanish_CheckedChanged;
            // -- radioGerman --
            radioGerman.AutoSize = true;
            radioGerman.Font = new Font("Segoe UI Semibold", 12F);
            radioGerman.ForeColor = Color.White;
            radioGerman.Location = new Point(53, 98);
            radioGerman.Margin = new Padding(2);
            radioGerman.Name = "radioGerman";
            radioGerman.Size = new Size(87, 25);
            radioGerman.TabIndex = 90;
            radioGerman.Tag = "";
            radioGerman.Text = "Deutsch";
            radioGerman.UseVisualStyleBackColor = true;
            radioGerman.CheckedChanged += radioGerman_CheckedChanged;
            // -- radioTurkish --
            radioTurkish.AutoSize = true;
            radioTurkish.Font = new Font("Segoe UI Semibold", 12F);
            radioTurkish.ForeColor = Color.White;
            radioTurkish.Location = new Point(253, 9);
            radioTurkish.Margin = new Padding(2);
            radioTurkish.Name = "radioTurkish";
            radioTurkish.Size = new Size(76, 25);
            radioTurkish.TabIndex = 88;
            radioTurkish.Tag = "";
            radioTurkish.Text = "Türkçe";
            radioTurkish.UseVisualStyleBackColor = true;
            radioTurkish.CheckedChanged += radioTurkish_CheckedChanged;
            // -- radioHellenic --
            radioHellenic.AutoSize = true;
            radioHellenic.Font = new Font("Segoe UI Semibold", 12F);
            radioHellenic.ForeColor = Color.White;
            radioHellenic.Location = new Point(53, 69);
            radioHellenic.Margin = new Padding(2);
            radioHellenic.Name = "radioHellenic";
            radioHellenic.Size = new Size(94, 25);
            radioHellenic.TabIndex = 84;
            radioHellenic.Tag = "";
            radioHellenic.Text = "Ελληνικά";
            radioHellenic.UseVisualStyleBackColor = true;
            radioHellenic.CheckedChanged += radioHellenic_CheckedChanged;
            // -- radioEnglish --
            radioEnglish.AutoSize = true;
            radioEnglish.Checked = true;
            radioEnglish.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Underline);
            radioEnglish.ForeColor = Color.MediumOrchid;
            radioEnglish.Location = new Point(53, 11);
            radioEnglish.Margin = new Padding(2);
            radioEnglish.Name = "radioEnglish";
            radioEnglish.Size = new Size(79, 25);
            radioEnglish.TabIndex = 80;
            radioEnglish.TabStop = true;
            radioEnglish.Tag = "themeable";
            radioEnglish.Text = "English";
            radioEnglish.UseVisualStyleBackColor = true;
            radioEnglish.CheckedChanged += radioEnglish_CheckedChanged;
            // -- radioRussian --
            radioRussian.AutoSize = true;
            radioRussian.Font = new Font("Segoe UI Semibold", 12F);
            radioRussian.ForeColor = Color.White;
            radioRussian.Location = new Point(53, 40);
            radioRussian.Margin = new Padding(2);
            radioRussian.Name = "radioRussian";
            radioRussian.Size = new Size(90, 25);
            radioRussian.TabIndex = 79;
            radioRussian.Tag = "";
            radioRussian.Text = "русский";
            radioRussian.UseVisualStyleBackColor = true;
            radioRussian.CheckedChanged += radioRussian_CheckedChanged;
            // -- radioPolish --
            radioPolish.AutoSize = true;
            radioPolish.Font = new Font("Segoe UI Semibold", 12F);
            radioPolish.ForeColor = Color.White;
            radioPolish.Location = new Point(53, 185);
            radioPolish.Margin = new Padding(2);
            radioPolish.Name = "radioPolish";
            radioPolish.Size = new Size(69, 25);
            radioPolish.TabIndex = 108;
            radioPolish.Tag = "";
            radioPolish.Text = "Polski";
            radioPolish.UseVisualStyleBackColor = true;
            radioPolish.CheckedChanged += radioPolish_CheckedChanged;
            // -- pictureBox11 --
            pictureBox11.Image = Properties.Resources.poland;
            pictureBox11.Location = new Point(13, 188);
            pictureBox11.Name = "pictureBox11";
            pictureBox11.Size = new Size(32, 19);
            pictureBox11.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox11.TabIndex = 107;
            pictureBox11.TabStop = false;
            pictureBox11.Click += pictureBox11_Click;
            // -- radioArabic --
            radioArabic.AutoSize = true;
            radioArabic.Font = new Font("Segoe UI Semibold", 12F);
            radioArabic.ForeColor = Color.White;
            radioArabic.Location = new Point(254, 309);
            radioArabic.Margin = new Padding(2);
            radioArabic.Name = "radioArabic";
            radioArabic.Size = new Size(71, 25);
            radioArabic.TabIndex = 110;
            radioArabic.Tag = "";
            radioArabic.Text = "العربية";
            radioArabic.UseVisualStyleBackColor = true;
            radioArabic.CheckedChanged += radioArabic_CheckedChanged;
            // -- pictureBox12 --
            pictureBox12.Image = Properties.Resources.egypt;
            pictureBox12.Location = new Point(214, 312);
            pictureBox12.Name = "pictureBox12";
            pictureBox12.Size = new Size(32, 19);
            pictureBox12.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox12.TabIndex = 109;
            pictureBox12.TabStop = false;
            pictureBox12.Click += pictureBox12_Click;
            // -- radioKurdish --
            radioKurdish.AutoSize = true;
            radioKurdish.Font = new Font("Segoe UI Semibold", 12F);
            radioKurdish.ForeColor = Color.White;
            radioKurdish.Location = new Point(53, 307);
            radioKurdish.Margin = new Padding(2);
            radioKurdish.Name = "radioKurdish";
            radioKurdish.Size = new Size(70, 25);
            radioKurdish.TabIndex = 112;
            radioKurdish.Tag = "";
            radioKurdish.Text = "کوردی";
            radioKurdish.UseVisualStyleBackColor = true;
            radioKurdish.CheckedChanged += radioKurdish_CheckedChanged;
            // -- pictureBox13 --
            pictureBox13.Image = Properties.Resources.kurdish;
            pictureBox13.Location = new Point(13, 310);
            pictureBox13.Name = "pictureBox13";
            pictureBox13.Size = new Size(32, 19);
            pictureBox13.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox13.TabIndex = 111;
            pictureBox13.TabStop = false;
            pictureBox13.Click += pictureBox13_Click;
            // -- radioHungarian --
            radioHungarian.AutoSize = true;
            radioHungarian.Font = new Font("Segoe UI Semibold", 12F);
            radioHungarian.ForeColor = Color.White;
            radioHungarian.Location = new Point(254, 337);
            radioHungarian.Margin = new Padding(2);
            radioHungarian.Name = "radioHungarian";
            radioHungarian.Size = new Size(83, 25);
            radioHungarian.TabIndex = 114;
            radioHungarian.Tag = "";
            radioHungarian.Text = "Magyar";
            radioHungarian.UseVisualStyleBackColor = true;
            radioHungarian.CheckedChanged += radioHungarian_CheckedChanged;
            // -- pictureBox14 --
            pictureBox14.Image = Properties.Resources.hungary;
            pictureBox14.Location = new Point(214, 340);
            pictureBox14.Name = "pictureBox14";
            pictureBox14.Size = new Size(32, 19);
            pictureBox14.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox14.TabIndex = 113;
            pictureBox14.TabStop = false;
            pictureBox14.Click += pictureBox14_Click;
            // -- radioRomanian --
            radioRomanian.AutoSize = true;
            radioRomanian.Font = new Font("Segoe UI Semibold", 12F);
            radioRomanian.ForeColor = Color.White;
            radioRomanian.Location = new Point(53, 336);
            radioRomanian.Margin = new Padding(2);
            radioRomanian.Name = "radioRomanian";
            radioRomanian.Size = new Size(87, 25);
            radioRomanian.TabIndex = 116;
            radioRomanian.Tag = "";
            radioRomanian.Text = "Română";
            radioRomanian.UseVisualStyleBackColor = true;
            radioRomanian.CheckedChanged += radioRomanian_CheckedChanged;
            // -- pictureBox15 --
            pictureBox15.Image = Properties.Resources.romania;
            pictureBox15.Location = new Point(13, 339);
            pictureBox15.Name = "pictureBox15";
            pictureBox15.Size = new Size(32, 19);
            pictureBox15.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox15.TabIndex = 115;
            pictureBox15.TabStop = false;
            pictureBox15.Click += pictureBox15_Click;
            // -- radioDutch --
            radioDutch.AutoSize = true;
            radioDutch.Font = new Font("Segoe UI Semibold", 12F);
            radioDutch.ForeColor = Color.White;
            radioDutch.Location = new Point(254, 366);
            radioDutch.Margin = new Padding(2);
            radioDutch.Name = "radioDutch";
            radioDutch.Size = new Size(112, 25);
            radioDutch.TabIndex = 118;
            radioDutch.Tag = "";
            radioDutch.Text = "Nederlands";
            radioDutch.UseVisualStyleBackColor = true;
            radioDutch.CheckedChanged += radioDutch_CheckedChanged;
        }

        // Configure pictureBox16 through FirstRunForm.
        private void DesignerPhase03(ComponentResourceManager resources)
        {
            // -- pictureBox16 --
            pictureBox16.Image = Properties.Resources.dutch;
            pictureBox16.Location = new Point(214, 369);
            pictureBox16.Name = "pictureBox16";
            pictureBox16.Size = new Size(32, 19);
            pictureBox16.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox16.TabIndex = 117;
            pictureBox16.TabStop = false;
            pictureBox16.Click += pictureBox16_Click;
            // -- pictureBox17 --
            pictureBox17.Image = Properties.Resources.japan;
            pictureBox17.Location = new Point(13, 367);
            pictureBox17.Name = "pictureBox17";
            pictureBox17.Size = new Size(32, 19);
            pictureBox17.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox17.TabIndex = 119;
            pictureBox17.TabStop = false;
            pictureBox17.Click += pictureBox17_Click;
            // -- radioJapanese --
            radioJapanese.AutoSize = true;
            radioJapanese.Font = new Font("Segoe UI Semibold", 12F);
            radioJapanese.ForeColor = Color.White;
            radioJapanese.Location = new Point(53, 365);
            radioJapanese.Margin = new Padding(2);
            radioJapanese.Name = "radioJapanese";
            radioJapanese.Size = new Size(79, 25);
            radioJapanese.TabIndex = 120;
            radioJapanese.Tag = "";
            radioJapanese.Text = "日本語";
            radioJapanese.UseVisualStyleBackColor = true;
            radioJapanese.CheckedChanged += radioJapanese_CheckedChanged;
            // -- radioFarsi --
            radioFarsi.AutoSize = true;
            radioFarsi.Font = new Font("Segoe UI Semibold", 12F);
            radioFarsi.ForeColor = Color.White;
            radioFarsi.Location = new Point(254, 220);
            radioFarsi.Margin = new Padding(2);
            radioFarsi.Name = "radioFarsi";
            radioFarsi.Size = new Size(69, 25);
            radioFarsi.TabIndex = 122;
            radioFarsi.Tag = "";
            radioFarsi.Text = "فارسی";
            radioFarsi.UseVisualStyleBackColor = true;
            radioFarsi.CheckedChanged += radioFarsi_CheckedChanged;
            // -- pictureBox18 --
            pictureBox18.Image = Properties.Resources.iran;
            pictureBox18.Location = new Point(214, 222);
            pictureBox18.Name = "pictureBox18";
            pictureBox18.Size = new Size(32, 19);
            pictureBox18.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox18.TabIndex = 121;
            pictureBox18.TabStop = false;
            pictureBox18.Click += pictureBox18_Click;
            // -- radioNepali --
            radioNepali.AutoSize = true;
            radioNepali.Font = new Font("Segoe UI Semibold", 12F);
            radioNepali.ForeColor = Color.White;
            radioNepali.Location = new Point(53, 220);
            radioNepali.Margin = new Padding(2);
            radioNepali.Name = "radioNepali";
            radioNepali.Size = new Size(67, 25);
            radioNepali.TabIndex = 124;
            radioNepali.Tag = "";
            radioNepali.Text = "नेपाली";
            radioNepali.UseVisualStyleBackColor = true;
            radioNepali.CheckedChanged += radioNepali_CheckedChanged;
            // -- pictureBox19 --
            pictureBox19.Image = Properties.Resources.nepal;
            pictureBox19.Location = new Point(13, 222);
            pictureBox19.Name = "pictureBox19";
            pictureBox19.Size = new Size(32, 19);
            pictureBox19.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox19.TabIndex = 123;
            pictureBox19.TabStop = false;
            pictureBox19.Click += pictureBox19_Click;
            // -- radioUkrainian --
            radioUkrainian.AutoSize = true;
            radioUkrainian.Font = new Font("Segoe UI Semibold", 12F);
            radioUkrainian.ForeColor = Color.White;
            radioUkrainian.Location = new Point(53, 249);
            radioUkrainian.Margin = new Padding(2);
            radioUkrainian.Name = "radioUkrainian";
            radioUkrainian.Size = new Size(67, 25);
            radioUkrainian.TabIndex = 128;
            radioUkrainian.Tag = "";
            radioUkrainian.Text = "नेपाली";
            radioUkrainian.UseVisualStyleBackColor = true;
            radioUkrainian.CheckedChanged += radioUkrainian_CheckedChanged;
            // -- pictureBox20 --
            pictureBox20.Image = Properties.Resources.ukraine;
            pictureBox20.Location = new Point(13, 251);
            pictureBox20.Name = "pictureBox20";
            pictureBox20.Size = new Size(32, 19);
            pictureBox20.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox20.TabIndex = 127;
            pictureBox20.TabStop = false;
            // -- radioBulgarian --
            radioBulgarian.AutoSize = true;
            radioBulgarian.Font = new Font("Segoe UI Semibold", 12F);
            radioBulgarian.ForeColor = Color.White;
            radioBulgarian.Location = new Point(254, 249);
            radioBulgarian.Margin = new Padding(2);
            radioBulgarian.Name = "radioBulgarian";
            radioBulgarian.Size = new Size(69, 25);
            radioBulgarian.TabIndex = 126;
            radioBulgarian.Tag = "";
            radioBulgarian.Text = "فارسی";
            radioBulgarian.UseVisualStyleBackColor = true;
            radioBulgarian.CheckedChanged += radioBulgarian_CheckedChanged;
            // -- pictureBox21 --
            pictureBox21.Image = Properties.Resources.bulgaria;
            pictureBox21.Location = new Point(214, 251);
            pictureBox21.Name = "pictureBox21";
            pictureBox21.Size = new Size(32, 19);
            pictureBox21.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox21.TabIndex = 125;
            pictureBox21.TabStop = false;
            // -- radioVietnam --
            radioVietnam.AutoSize = true;
            radioVietnam.Font = new Font("Segoe UI Semibold", 12F);
            radioVietnam.ForeColor = Color.White;
            radioVietnam.Location = new Point(254, 278);
            radioVietnam.Margin = new Padding(2);
            radioVietnam.Name = "radioVietnam";
            radioVietnam.Size = new Size(113, 25);
            radioVietnam.TabIndex = 130;
            radioVietnam.Tag = "";
            radioVietnam.Text = "Vietnamese";
            radioVietnam.UseVisualStyleBackColor = true;
            radioVietnam.CheckedChanged += radioVietnam_CheckedChanged;
            // -- pictureBox22 --
            pictureBox22.Image = Properties.Resources.vietnam;
            pictureBox22.Location = new Point(214, 280);
            pictureBox22.Name = "pictureBox22";
            pictureBox22.Size = new Size(32, 19);
            pictureBox22.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox22.TabIndex = 129;
            pictureBox22.TabStop = false;
            pictureBox22.Click += pictureBox22_Click;
            // -- radioUrdu --
            radioUrdu.AutoSize = true;
            radioUrdu.Font = new Font("Segoe UI Semibold", 12F);
            radioUrdu.ForeColor = Color.White;
            radioUrdu.Location = new Point(52, 278);
            radioUrdu.Margin = new Padding(2);
            radioUrdu.Name = "radioUrdu";
            radioUrdu.Size = new Size(64, 25);
            radioUrdu.TabIndex = 132;
            radioUrdu.Tag = "";
            radioUrdu.Text = "Urdu";
            radioUrdu.UseVisualStyleBackColor = true;
            radioUrdu.CheckedChanged += radioUrdu_CheckedChanged;
            // -- pictureBox23 --
            pictureBox23.Image = Properties.Resources.pakistan;
            pictureBox23.Location = new Point(12, 280);
            pictureBox23.Name = "pictureBox23";
            pictureBox23.Size = new Size(32, 19);
            pictureBox23.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox23.TabIndex = 131;
            pictureBox23.TabStop = false;
            pictureBox23.Click += pictureBox23_Click;
            // -- radioIndonesian --
            radioIndonesian.AutoSize = true;
            radioIndonesian.Font = new Font("Segoe UI Semibold", 12F);
            radioIndonesian.ForeColor = Color.White;
            radioIndonesian.Location = new Point(254, 395);
            radioIndonesian.Margin = new Padding(2);
            radioIndonesian.Name = "radioIndonesian";
            radioIndonesian.Size = new Size(153, 25);
            radioIndonesian.TabIndex = 134;
            radioIndonesian.Tag = "";
            radioIndonesian.Text = "Bahasa Indonesia";
            radioIndonesian.UseVisualStyleBackColor = true;
            radioIndonesian.CheckedChanged += radioIndonesian_CheckedChanged;
            // -- pictureBox24 --
            pictureBox24.Image = Properties.Resources.indonesia;
            pictureBox24.Location = new Point(214, 397);
            pictureBox24.Name = "pictureBox24";
            pictureBox24.Size = new Size(32, 19);
            pictureBox24.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox24.TabIndex = 133;
            pictureBox24.TabStop = false;
            pictureBox24.Click += pictureBox24_Click;
            // -- radioCroatian --
            radioCroatian.AutoSize = true;
            radioCroatian.Font = new Font("Segoe UI Semibold", 12F);
            radioCroatian.ForeColor = Color.White;
            radioCroatian.Location = new Point(53, 394);
            radioCroatian.Margin = new Padding(2);
            radioCroatian.Name = "radioCroatian";
            radioCroatian.Size = new Size(69, 25);
            radioCroatian.TabIndex = 136;
            radioCroatian.Tag = "";
            radioCroatian.Text = "Hrvat";
            radioCroatian.UseVisualStyleBackColor = true;
            radioCroatian.CheckedChanged += radioCroatian_CheckedChanged;
            // -- pictureBox25 --
            pictureBox25.Image = Properties.Resources.croatia;
            pictureBox25.Location = new Point(13, 397);
            pictureBox25.Name = "pictureBox25";
            pictureBox25.Size = new Size(32, 19);
            pictureBox25.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox25.TabIndex = 135;
            pictureBox25.TabStop = false;
            pictureBox25.Click += pictureBox25_Click;
            // -- FirstRunForm --
            AcceptButton = btnStart;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            CancelButton = btnStart;
            ClientSize = new Size(428, 506);
            Controls.Add(radioCroatian);
            Controls.Add(pictureBox25);
            Controls.Add(radioIndonesian);
            Controls.Add(pictureBox24);
            Controls.Add(radioUrdu);
            Controls.Add(pictureBox23);
            Controls.Add(radioVietnam);
            Controls.Add(pictureBox22);
            Controls.Add(radioUkrainian);
            Controls.Add(pictureBox20);
            Controls.Add(radioBulgarian);
            Controls.Add(pictureBox21);
            Controls.Add(radioNepali);
            Controls.Add(pictureBox19);
            Controls.Add(radioFarsi);
            Controls.Add(pictureBox18);
            Controls.Add(radioJapanese);
            Controls.Add(pictureBox17);
            Controls.Add(radioDutch);
            Controls.Add(pictureBox16);
            Controls.Add(radioRomanian);
            Controls.Add(pictureBox15);
            Controls.Add(radioHungarian);
            Controls.Add(pictureBox14);
            Controls.Add(radioKurdish);
            Controls.Add(pictureBox13);
            Controls.Add(radioArabic);
            Controls.Add(pictureBox12);
            Controls.Add(radioPolish);
            Controls.Add(pictureBox11);
            Controls.Add(radioKorean);
            Controls.Add(pictureBox10);
            Controls.Add(radioTaiwan);
            Controls.Add(pictureBox9);
            Controls.Add(radioCzech);
            Controls.Add(pictureBox8);
            Controls.Add(radioChinese);
            Controls.Add(pictureBox7);
            Controls.Add(radioItalian);
            Controls.Add(pictureBox6);
            Controls.Add(radioFrench);
            Controls.Add(pictureBox5);
            Controls.Add(radioPortuguese);
            Controls.Add(pictureBox4);
            Controls.Add(radioSpanish);
            Controls.Add(pictureBox3);
            Controls.Add(radioGerman);
            Controls.Add(pictureBox2);
            Controls.Add(radioTurkish);
            Controls.Add(pictureBox1);
            Controls.Add(btnStart);
            Controls.Add(pictureBox88);
            Controls.Add(radioHellenic);
            Controls.Add(pictureBox87);
            Controls.Add(radioEnglish);
            Controls.Add(radioRussian);
            Controls.Add(pictureBox86);
            DoubleBuffered = true;
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FirstRunForm";
            SizeGripStyle = SizeGripStyle.Hide;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "AIO_PC_Doctor";
            Load += FirstRunForm_Load;
            ((ISupportInitialize)pictureBox88).EndInit();
            ((ISupportInitialize)pictureBox87).EndInit();
            ((ISupportInitialize)pictureBox86).EndInit();
            ((ISupportInitialize)pictureBox1).EndInit();
            ((ISupportInitialize)pictureBox2).EndInit();
            ((ISupportInitialize)pictureBox3).EndInit();
            ((ISupportInitialize)pictureBox4).EndInit();
            ((ISupportInitialize)pictureBox5).EndInit();
            ((ISupportInitialize)pictureBox6).EndInit();
            ((ISupportInitialize)pictureBox7).EndInit();
            ((ISupportInitialize)pictureBox8).EndInit();
            ((ISupportInitialize)pictureBox9).EndInit();
            ((ISupportInitialize)pictureBox10).EndInit();
            ((ISupportInitialize)pictureBox11).EndInit();
            ((ISupportInitialize)pictureBox12).EndInit();
            ((ISupportInitialize)pictureBox13).EndInit();
            ((ISupportInitialize)pictureBox14).EndInit();
            ((ISupportInitialize)pictureBox15).EndInit();
            ((ISupportInitialize)pictureBox16).EndInit();
            ((ISupportInitialize)pictureBox17).EndInit();
            ((ISupportInitialize)pictureBox18).EndInit();
            ((ISupportInitialize)pictureBox19).EndInit();
            ((ISupportInitialize)pictureBox20).EndInit();
            ((ISupportInitialize)pictureBox21).EndInit();
            ((ISupportInitialize)pictureBox22).EndInit();
            ((ISupportInitialize)pictureBox23).EndInit();
            ((ISupportInitialize)pictureBox24).EndInit();
            ((ISupportInitialize)pictureBox25).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
