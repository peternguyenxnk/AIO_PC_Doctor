using System;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Error popup with copy (owner 2026-12-22): shown for
    /// unhandled errors while running/using features. User can copy
    /// full details (type, message, stack, version, time) to paste
    /// into a bug report. Never throws.</summary>
    internal static class ErrorPopup {
        internal static void Show(Exception ex, string context, bool willClose)
        {
            try
            {
                string details =
                    "AIO_PC_Doctor error report\r\n" +
                    "Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                    "Context: " + (context ?? "-") + "\r\n" +
                    "Type: " + ex.GetType().FullName + "\r\n" +
                    "Message: " + ex.Message + "\r\n" +
                    (ex.InnerException != null
                        ? "Inner: " + ex.InnerException.GetType().Name + ": " + ex.InnerException.Message + "\r\n"
                        : string.Empty) +
                    "Stack:\r\n" + (ex.StackTrace ?? "-");
                using (var form = new Form())
                {
                    form.Text = "AIO_PC_Doctor - " + I18n.Pick("Error", "Lỗi");
                    form.Width = Draw.SI(640);
                    form.Height = Draw.SI(420);
                    form.StartPosition = FormStartPosition.CenterScreen;
                    form.MinimizeBox = false;
                    form.MaximizeBox = false;
                    var msg = new Label {
                        Dock = DockStyle.Top, AutoSize = false,
                        Height = Draw.SI(64),
                        Padding = new Padding(Draw.SI(14)),
                        Text = I18n.Pick(
                            "Something went wrong" + (willClose ? " and the app will close." : ". You can keep using the app.") +
                            " Copy the error below and send it with your report.",
                            "Đã xảy ra lỗi" + (willClose ? " và ứng dụng sẽ đóng." : ". Bạn có thể tiếp tục dùng ứng dụng.") +
                            " Sao chép lỗi bên dưới và gửi kèm báo cáo.")
                    };
                    var box = new TextBox {
                        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                        ScrollBars = ScrollBars.Both, WordWrap = false,
                        Font = new Font("Consolas", 9f), Text = details
                    };
                    var bar = new FlowLayoutPanel {
                        Dock = DockStyle.Bottom, AutoSize = true,
                        FlowDirection = FlowDirection.RightToLeft,
                        Padding = new Padding(Draw.SI(10))
                    };
                    var close = new Button { AutoSize = true,
                        Text = I18n.Pick("Close", "Đóng"), DialogResult = DialogResult.OK };
                    var copy = new Button { AutoSize = true,
                        Text = I18n.Pick("Copy error", "Sao chép lỗi") };
                    copy.Click += (s, e) =>
                    {
                        try { Clipboard.SetText(details); copy.Text = I18n.Pick("Copied!", "Đã sao chép!"); }
                        catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
                    };
                    bar.Controls.AddRange(new Control[] { close, copy });
                    form.Controls.Add(box);
                    form.Controls.Add(msg);
                    form.Controls.Add(bar);
                    form.AcceptButton = close;
                    form.ShowDialog();
                }
            }
            catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
        }
    }
}
