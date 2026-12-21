using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    public sealed partial class SplashForm : Form
    {
        public SplashForm()
        {
            InitializeComponent();

            this.DoubleBuffered = true;
            CheckForIllegalCrossThreadCalls = false;

            LoadingStatus.Font = FontHelper.Poppins15;

            pictureBox2.BackColor = OptionsHelper.CurrentOptions.Theme;
        }
    }
}
