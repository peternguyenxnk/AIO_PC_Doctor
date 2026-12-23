using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Utilities sub-tab: PDF Tools (inventory 120; the visual
    /// editor 121 is not built - no page rendering exists here).
    /// Native engine only (PdfToolsHelper): info/metadata, basic
    /// text extraction, merge, split, extract/delete/rotate/reorder
    /// pages, metadata rewrite, embedded-JPEG extraction and
    /// images-to-PDF. Originals are never overwritten; every output
    /// is a new file that the helper re-opens and verifies.
    /// Encrypted and object-stream PDFs are refused with a clear
    /// message. No protect/unlock/watermark/annotation buttons:
    /// those inventory items are not implemented, so they are not
    /// shown as if they worked.
    /// </summary>
    public sealed class PdfToolsPanel : UserControl, IThemeable {
        readonly ToolTip _toolTip = new ToolTip();
        readonly List<string> _pdfs = new List<string>();
        ListBox _list;
        TextBox _view;
        TextBox _rangeBox;
        TextBox _titleBox;
        TextBox _authorBox;
        Label _status;
        bool _busy;

        static string L3(string en, string vi, string zh)
        {
            return AboutContent.Pick(en, vi, zh);
        }

        public PdfToolsPanel()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            AllowDrop = true;
            _toolTip.InitialDelay = 450;
            _toolTip.AutoPopDelay = 12000;
            DragEnter += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
            };
            DragDrop += (s, e) =>
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null) AddPdfs(files);
            };
            BuildUi();
            ApplyTheme(ThemeManager.Current);
        }

        void Hover(Control control, string en, string vi, string zh)
        {
            _toolTip.SetToolTip(control, L3(en, vi, zh));
        }

        TextBox Input(int width)
        {
            return new TextBox {
                Width = Draw.SI(width),
                Height = Draw.SI(30),
                Margin = new Padding(0, Draw.SI(2), Draw.SI(8), Draw.SI(4))
            };
        }

        void BuildUi()
        {
            Padding = new Padding(Draw.SI(10), Draw.SI(8), Draw.SI(10), Draw.SI(8));
            TableLayoutPanel root = PanelUi.Rows(52, 42, 42, 42, 0, 30);

            Label explain = PanelUi.Label(I18n.T(
                "Work with PDFs fully offline: info and metadata, basic text extraction, " +
                "merge, split, extract / delete / rotate / reorder pages, edit metadata, " +
                "extract embedded JPEGs, and turn images into a PDF. Originals are never " +
                "overwritten and every output is re-opened and verified. Encrypted PDFs " +
                "are refused - this tool does not unlock protected files."),
                Typography.DescPt, Typography.Weight.Regular, true);
            root.Controls.Add(explain, 0, 0);
            root.Resize += (s, e) =>
            {
                int w = Math.Max(Draw.SI(200), root.ClientSize.Width);
                foreach (Label label in new[] { explain, _status })
                    if (label != null && label.MaximumSize.Width != w)
                        label.MaximumSize = new Size(w, 0);
            };

            FlowLayoutPanel bar1 = PanelUi.Toolbar();
            FluentButton pick = PanelUi.Button(I18n.T("Pick PDFs..."), 140,
                ButtonKind.Primary, PickPdfs);
            Hover(pick,
                "Choose one or more PDFs. You can also drag and drop them onto this tab. Merge uses the list order.",
                "Chọn một hoặc nhiều PDF. Cũng có thể kéo thả vào tab này. Gộp theo thứ tự danh sách.",
                "选择一个或多个 PDF。也可以拖放到此标签页。合并按列表顺序。");
            FluentButton info = PanelUi.Button(I18n.T("PDF Info"), 120,
                ButtonKind.Standard, ShowInfo);
            FluentButton text = PanelUi.Button(I18n.T("Extract Text"), 140,
                ButtonKind.Standard, ExtractText);
            Hover(text,
                "Basic text extraction from the first selected PDF. Scanned/image PDFs and custom font encodings may give little or garbled text - this is not OCR.",
                "Trích xuất chữ cơ bản từ PDF đầu tiên đã chọn. PDF scan/ảnh và font mã hóa riêng có thể cho ít chữ hoặc chữ lỗi - đây không phải OCR.",
                "从第一个选中的 PDF 提取基本文本。扫描/图片 PDF 和自定义字体编码可能文本很少或乱码 - 这不是 OCR。");
            FluentButton merge = PanelUi.Button(I18n.T("Merge PDFs..."), 150,
                ButtonKind.Primary, Merge);
            FluentButton split = PanelUi.Button(I18n.T("Split Pages..."), 150,
                ButtonKind.Standard, Split);
            FluentButton images = PanelUi.Button(I18n.T("Images to PDF..."), 170,
                ButtonKind.Standard, ImagesToPdf);
            Hover(images,
                "Pick images (JPG/PNG/BMP/GIF/TIFF); each becomes one A4 page in a new PDF.",
                "Chọn ảnh (JPG/PNG/BMP/GIF/TIFF); mỗi ảnh thành một trang A4 trong PDF mới.",
                "选择图片（JPG/PNG/BMP/GIF/TIFF）；每张图片成为新 PDF 中的一页 A4。");
            FluentButton remove = PanelUi.Button(I18n.T("Remove Selected"), 170,
                ButtonKind.Standard, RemoveSelected);
            FluentButton clear = PanelUi.Button(I18n.T("Clear List"), 120,
                ButtonKind.Standard, () =>
                {
                    _pdfs.Clear();
                    RefreshList();
                    SetStatus(L3("List cleared. Files on disk were not touched.",
                        "Đã xóa danh sách. Tệp trên đĩa không bị đụng tới.",
                        "列表已清空。磁盘文件未被触碰。"));
                });
            bar1.Controls.AddRange(new Control[] {
                pick, info, text, merge, split, images, remove, clear });
            root.Controls.Add(bar1, 0, 1);

            FlowLayoutPanel bar2 = PanelUi.Toolbar();
            Label rangeLabel = PanelUi.Label(I18n.T("Pages"), 9.5f,
                Typography.Weight.Regular, true);
            _rangeBox = Input(170);
            _rangeBox.Text = "1";
            Hover(_rangeBox,
                "Page selection such as 1,3-5 or all. Reorder uses this as the new order, for example 3,1,2.",
                "Chọn trang như 1,3-5 hoặc all. Sắp xếp lại dùng đây làm thứ tự mới, ví dụ 3,1,2.",
                "页码选择，如 1,3-5 或 all。重新排序将其作为新顺序，如 3,1,2。");
            FluentButton extract = PanelUi.Button(I18n.T("Extract Pages..."), 170,
                ButtonKind.Standard, () => PageOperation("extract"));
            FluentButton delete = PanelUi.Button(I18n.T("Delete Pages..."), 170,
                ButtonKind.Standard, () => PageOperation("delete"));
            FluentButton rotate = PanelUi.Button(I18n.T("Rotate 90°..."), 140,
                ButtonKind.Standard, () => PageOperation("rotate"));
            FluentButton reorder = PanelUi.Button(I18n.T("Reorder Pages..."), 180,
                ButtonKind.Standard, () => PageOperation("reorder"));
            FluentButton jpegs = PanelUi.Button(I18n.T("Extract JPEGs..."), 170,
                ButtonKind.Standard, ExtractJpegs);
            Hover(jpegs,
                "Save embedded JPEG images from the first selected PDF, byte-for-byte. PDFs without JPEG images produce nothing.",
                "Lưu ảnh JPEG nhúng trong PDF đầu tiên đã chọn, nguyên byte. PDF không có ảnh JPEG sẽ không tạo gì.",
                "逐字节保存第一个选中 PDF 中嵌入的 JPEG 图片。没有 JPEG 图片的 PDF 不会产生文件。");
            bar2.Controls.AddRange(new Control[] {
                rangeLabel, _rangeBox, extract, delete, rotate, reorder, jpegs });
            root.Controls.Add(bar2, 0, 2);

            FlowLayoutPanel bar3 = PanelUi.Toolbar();
            Label titleLabel = PanelUi.Label(I18n.T("Title"), 9.5f,
                Typography.Weight.Regular, true);
            _titleBox = Input(300);
            Label authorLabel = PanelUi.Label(I18n.T("Author"), 9.5f,
                Typography.Weight.Regular, true);
            _authorBox = Input(240);
            FluentButton metadata = PanelUi.Button(I18n.T("Save Metadata Copy..."), 210,
                ButtonKind.Standard, SaveMetadata);
            Hover(metadata,
                "Write a copy of the first selected PDF with this Title/Author metadata. Subject/keywords are kept. The original is unchanged.",
                "Ghi bản sao của PDF đầu tiên đã chọn với metadata Title/Author này. Subject/keywords được giữ. Bản gốc không đổi.",
                "写入第一个选中 PDF 的副本，并设置此 Title/Author 元数据。Subject/keywords 保留。原件不变。");
            FluentButton saveText = PanelUi.Button(I18n.T("Save Text As..."), 150,
                ButtonKind.Standard, SaveViewText);
            bar3.Controls.AddRange(new Control[] {
                titleLabel, _titleBox, authorLabel, _authorBox, metadata, saveText });
            root.Controls.Add(bar3, 0, 3);

            var splitView = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            splitView.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Draw.SI(300)));
            splitView.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            splitView.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _list = new ListBox {
                Dock = DockStyle.Fill,
                IntegralHeight = false,
                HorizontalScrollbar = true,
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                Margin = new Padding(0, 0, Draw.SI(8), 0)
            };
            _view = new TextBox {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = Typography.GetMono(9.5f),
                BorderStyle = BorderStyle.FixedSingle,
                Text = I18n.T("Pick PDFs to see info or extracted text here.")
            };
            splitView.Controls.Add(_list, 0, 0);
            splitView.Controls.Add(_view, 1, 0);
            root.Controls.Add(splitView, 0, 4);

            _status = PanelUi.Label(I18n.T("No PDF chosen yet."), 9f,
                Typography.Weight.Regular, true);
            root.Controls.Add(_status, 0, 5);
            Controls.Add(root);
        }

        void SetStatus(string text)
        {
            PanelUi.Ui(this, () => { _status.Text = text; });
        }

        void SetView(string text)
        {
            PanelUi.Ui(this, () =>
            {
                _view.Text = text;
                _view.SelectionStart = 0;
                _view.ScrollToCaret();
            });
        }

        string FirstPdf()
        {
            int index = _list.SelectedIndex;
            if (index >= 0 && index < _pdfs.Count) return _pdfs[index];
            return _pdfs.Count > 0 ? _pdfs[0] : null;
        }

        bool RequirePdf(out string path)
        {
            path = FirstPdf();
            if (path != null) return true;
            SetStatus(L3("Pick a PDF first.", "Hãy chọn PDF trước.",
                "请先选择 PDF。"));
            return false;
        }

        void PickPdfs()
        {
            using (var dialog = new OpenFileDialog {
                Filter = "PDF (*.pdf)|*.pdf|All files (*.*)|*.*",
                Title = I18n.T("Pick PDFs..."),
                Multiselect = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    AddPdfs(dialog.FileNames);
            }
        }

        void AddPdfs(string[] files)
        {
            int added = 0;
            foreach (string file in files)
            {
                if (!string.Equals(Path.GetExtension(file), ".pdf",
                        StringComparison.OrdinalIgnoreCase)) continue;
                if (_pdfs.Contains(file)) continue;
                _pdfs.Add(file);
                added++;
            }
            RefreshList();
            SetStatus(added > 0
                ? L3("Added ", "Đã thêm ", "已添加 ") + added +
                  L3(" PDF(s). Merge uses this list order.",
                      " PDF. Gộp theo thứ tự danh sách này.",
                      " 个 PDF。合并按此列表顺序。")
                : L3("No new PDF was added (only .pdf files, no duplicates).",
                      "Không thêm PDF mới (chỉ tệp .pdf, không trùng).",
                      "未添加新 PDF（仅 .pdf 文件，不重复）。"));
        }

        void RefreshList()
        {
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (string pdf in _pdfs) _list.Items.Add(Path.GetFileName(pdf));
            _list.EndUpdate();
            if (_list.Items.Count > 0 && _list.SelectedIndex < 0)
                _list.SelectedIndex = 0;
        }

        void RemoveSelected()
        {
            int index = _list.SelectedIndex;
            if (index < 0 || index >= _pdfs.Count) return;
            _pdfs.RemoveAt(index);
            RefreshList();
        }

        // Run work off the UI thread; one operation at a time.
        void Run(string workingEn, string workingVi, string workingZh,
            Func<string> work)
        {
            if (_busy) return;
            _busy = true;
            SetStatus(L3(workingEn, workingVi, workingZh));
            Task.Run(() =>
            {
                try
                {
                    string done = work();
                    PanelUi.Ui(this, () => { _busy = false; SetStatus(done); });
                }
                catch (Exception ex)
                {
                    PanelUi.Ui(this, () =>
                    {
                        _busy = false;
                        SetStatus(ex.GetType().Name + ": " + ex.Message);
                    });
                }
            });
        }

        string SavePdfDialog(string suggestedName)
        {
            using (var dialog = new SaveFileDialog {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = suggestedName,
                Title = I18n.T("Save PDF As...")
            })
            {
                return dialog.ShowDialog(this) == DialogResult.OK
                    ? dialog.FileName : null;
            }
        }

        string PickFolder()
        {
            using (var dialog = new FolderBrowserDialog {
                Description = I18n.T("Choose output folder")
            })
            {
                return dialog.ShowDialog(this) == DialogResult.OK
                    ? dialog.SelectedPath : null;
            }
        }

        void ShowInfo()
        {
            string path;
            if (!RequirePdf(out path)) return;
            Run("Reading PDF info...", "Đang đọc thông tin PDF...",
                "正在读取 PDF 信息...", () =>
            {
                PdfToolsHelper.PdfInfo info = PdfToolsHelper.Inspect(path);
                var sb = new StringBuilder();
                sb.AppendLine(Path.GetFileName(path));
                sb.AppendLine(L3("Path: ", "Đường dẫn: ", "路径：") + path);
                sb.AppendLine(L3("PDF version: ", "Phiên bản PDF: ", "PDF 版本：") +
                    info.Version);
                sb.AppendLine(L3("Pages: ", "Số trang: ", "页数：") + info.PageCount);
                sb.AppendLine(L3("Size: ", "Dung lượng: ", "大小：") +
                    PanelUi.FormatBytes(info.FileSize));
                sb.AppendLine(L3("Encrypted: ", "Có mã hóa: ", "已加密：") +
                    (info.Encrypted
                        ? L3("yes (page tools will refuse it)",
                              "có (công cụ trang sẽ từ chối)",
                              "是（页面工具将拒绝）")
                        : L3("no", "không", "否")));
                if (info.HasObjectStreams)
                    sb.AppendLine(L3(
                        "Object streams: yes (page-copy tools will refuse it; info/text still work)",
                        "Object streams: có (công cụ sao chép trang sẽ từ chối; thông tin/chữ vẫn được)",
                        "对象流：是（页面复制工具将拒绝；信息/文本仍可用）"));
                AppendMeta(sb, "Title", info.Title);
                AppendMeta(sb, "Author", info.Author);
                AppendMeta(sb, "Subject", info.Subject);
                AppendMeta(sb, "Keywords", info.Keywords);
                AppendMeta(sb, "Creator", info.Creator);
                AppendMeta(sb, "Producer", info.Producer);
                AppendMeta(sb, "CreationDate", info.CreationDate);
                AppendMeta(sb, "ModDate", info.ModDate);
                sb.AppendLine();
                for (int i = 0; i < info.PageSizes.Count; i++)
                    sb.AppendLine(L3("Page ", "Trang ", "第 ") + (i + 1) + ": " +
                        info.PageSizes[i]);
                SetView(sb.ToString());
                PanelUi.Ui(this, () =>
                {
                    _titleBox.Text = info.Title;
                    _authorBox.Text = info.Author;
                });
                return L3("Info read. Title/Author boxes filled for metadata editing.",
                    "Đã đọc thông tin. Ô Title/Author đã điền để sửa metadata.",
                    "信息已读取。Title/Author 框已填入，可编辑元数据。");
            });
        }

        static void AppendMeta(StringBuilder sb, string name, string value)
        {
            if (!string.IsNullOrEmpty(value))
                sb.AppendLine(name + ": " + value);
        }

        void ExtractText()
        {
            string path;
            if (!RequirePdf(out path)) return;
            Run("Extracting text...", "Đang trích xuất chữ...",
                "正在提取文本...", () =>
            {
                bool truncated;
                string text = PdfToolsHelper.ExtractText(path, 200000, out truncated);
                SetView(text.Length == 0
                    ? L3("(no extractable text found - scanned/image PDF or custom font encoding; this is not OCR)",
                          "(không tìm thấy chữ trích xuất được - PDF scan/ảnh hoặc font mã hóa riêng; đây không phải OCR)",
                          "（未找到可提取文本 - 扫描/图片 PDF 或自定义字体编码；这不是 OCR）")
                    : text);
                return L3("Extracted ", "Đã trích xuất ", "已提取 ") +
                    text.Length + L3(" characters", " ký tự", " 个字符") +
                    (truncated
                        ? L3(" (truncated at 200,000).", " (cắt ở 200.000).",
                              "（在 200,000 处截断）。")
                        : ".");
            });
        }

        void Merge()
        {
            if (_pdfs.Count < 2)
            {
                SetStatus(L3("Pick at least two PDFs to merge.",
                    "Hãy chọn ít nhất hai PDF để gộp.",
                    "请选择至少两个 PDF 进行合并。"));
                return;
            }
            string output = SavePdfDialog("merged.pdf");
            if (output == null) return;
            var inputs = new List<string>(_pdfs);
            Run("Merging PDFs...", "Đang gộp PDF...", "正在合并 PDF...", () =>
            {
                int pages = PdfToolsHelper.Merge(inputs, output);
                return L3("Merged ", "Đã gộp ", "已合并 ") + inputs.Count +
                    L3(" PDFs into ", " PDF thành ", " 个 PDF 为 ") +
                    Path.GetFileName(output) + " (" + pages +
                    L3(" pages, verified). Open it to check before sending.",
                        " trang, đã kiểm chứng). Hãy mở kiểm tra trước khi gửi.",
                        " 页，已验证）。发送前请打开检查。");
            });
        }

        void Split()
        {
            string path;
            if (!RequirePdf(out path)) return;
            string folder = PickFolder();
            if (folder == null) return;
            Run("Splitting PDF...", "Đang tách PDF...", "正在拆分 PDF...", () =>
            {
                List<string> created = PdfToolsHelper.Split(path, folder);
                SetView(string.Join("\r\n", created.ToArray()));
                return L3("Created ", "Đã tạo ", "已创建 ") + created.Count +
                    L3(" one-page PDF(s) in ", " PDF một trang trong ",
                        " 个单页 PDF，位于 ") + folder + ".";
            });
        }

        void PageOperation(string operation)
        {
            string path;
            if (!RequirePdf(out path)) return;
            string range = _rangeBox.Text;
            string baseName = Path.GetFileNameWithoutExtension(path);
            string output = SavePdfDialog(baseName + "-" + operation + ".pdf");
            if (output == null) return;
            Run("Working on pages...", "Đang xử lý trang...",
                "正在处理页面...", () =>
            {
                PdfToolsHelper.PdfInfo info = PdfToolsHelper.Inspect(path);
                List<int> pages = PdfToolsHelper.ParsePageRange(
                    range, info.PageCount, operation == "reorder");
                int count;
                if (operation == "extract")
                    count = PdfToolsHelper.ExtractPages(path, pages, output);
                else if (operation == "delete")
                    count = PdfToolsHelper.DeletePages(path, pages, output);
                else if (operation == "rotate")
                    count = PdfToolsHelper.RotatePages(path, pages, 90, output);
                else
                    count = PdfToolsHelper.ReorderPages(path, pages, output);
                return L3("Wrote ", "Đã ghi ", "已写入 ") +
                    Path.GetFileName(output) + " (" + count +
                    L3(" pages, verified). Original unchanged.",
                        " trang, đã kiểm chứng). Bản gốc không đổi.",
                        " 页，已验证）。原件不变。");
            });
        }

        void SaveMetadata()
        {
            string path;
            if (!RequirePdf(out path)) return;
            string title = _titleBox.Text;
            string author = _authorBox.Text;
            string output = SavePdfDialog(
                Path.GetFileNameWithoutExtension(path) + "-metadata.pdf");
            if (output == null) return;
            Run("Saving metadata copy...", "Đang lưu bản sao metadata...",
                "正在保存元数据副本...", () =>
            {
                PdfToolsHelper.SetMetadata(path, output, title, author, null, null);
                return L3("Metadata copy written: ", "Đã ghi bản sao metadata: ",
                    "元数据副本已写入：") + Path.GetFileName(output) +
                    L3(". Original unchanged.", ". Bản gốc không đổi.",
                        "。原件不变。");
            });
        }

        void ExtractJpegs()
        {
            string path;
            if (!RequirePdf(out path)) return;
            string folder = PickFolder();
            if (folder == null) return;
            Run("Extracting JPEGs...", "Đang trích xuất JPEG...",
                "正在提取 JPEG...", () =>
            {
                List<string> created = PdfToolsHelper.ExtractJpegImages(path, folder);
                SetView(created.Count == 0
                    ? L3("(no embedded JPEG images found)",
                          "(không tìm thấy ảnh JPEG nhúng)",
                          "（未找到嵌入的 JPEG 图片）")
                    : string.Join("\r\n", created.ToArray()));
                return L3("Extracted ", "Đã trích xuất ", "已提取 ") +
                    created.Count + L3(" JPEG image(s).", " ảnh JPEG.",
                        " 张 JPEG 图片。");
            });
        }

        void ImagesToPdf()
        {
            string[] images;
            using (var dialog = new OpenFileDialog {
                Filter = "Images (*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff)|" +
                    "*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|All files (*.*)|*.*",
                Title = I18n.T("Images to PDF..."),
                Multiselect = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                images = dialog.FileNames;
            }
            string output = SavePdfDialog("images.pdf");
            if (output == null) return;
            Run("Building PDF from images...", "Đang tạo PDF từ ảnh...",
                "正在从图片生成 PDF...", () =>
            {
                int pages = PdfToolsHelper.ImagesToPdf(
                    new List<string>(images), output);
                return L3("Wrote ", "Đã ghi ", "已写入 ") +
                    Path.GetFileName(output) + " (" + pages +
                    L3(" pages, verified).", " trang, đã kiểm chứng).",
                        " 页，已验证）。");
            });
        }

        void SaveViewText()
        {
            using (var dialog = new SaveFileDialog {
                Filter = "Text (*.txt)|*.txt",
                FileName = "pdf-text.txt",
                Title = I18n.T("Save Text As...")
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dialog.FileName, _view.Text, Encoding.UTF8);
                    SetStatus(L3("Saved ", "Đã lưu ", "已保存 ") +
                        Path.GetFileName(dialog.FileName) + ".");
                }
                catch (Exception ex)
                {
                    SetStatus(ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        public void ApplyTheme(Palette palette)
        {
            PanelUi.ApplyTheme(this, palette);
        }
    }
}
