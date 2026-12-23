using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace AIO_PC_Doctor {
    /// <summary>
    /// PDF Tools engine (inventory 120/121), native only: no external
    /// PDF library is added to this .NET Framework 4.8 old-style
    /// project. Decision 2026-12-23: PDFsharp 6.2.4 is MIT and its
    /// GDI package targets .NET Framework 4.6.2+, but wiring it here
    /// would mean manual packages.config + HintPath + binding
    /// redirects in a project whose CI is already red for an unknown
    /// reason; a native engine keeps restore/build unchanged.
    ///
    /// What it does, honestly:
    ///  - Info / metadata read, basic text extraction (literal and
    ///    hex strings in Tj/TJ operators, FlateDecode inflated;
    ///    custom font encodings may extract as gibberish - this is
    ///    not OCR and not a layout engine).
    ///  - Merge, split, extract / delete / rotate / reorder pages
    ///    and metadata rewrite by copying indirect objects from the
    ///    source files, renumbering them, and writing a fresh
    ///    classic cross-reference table. Page content streams are
    ///    copied byte-for-byte, never re-rendered.
    ///  - Images to PDF with a native writer (JPEG XObjects,
    ///    DCTDecode), and extraction of embedded JPEG (DCTDecode)
    ///    images byte-for-byte.
    /// What it refuses, with a clear message instead of guessing:
    ///  - Encrypted PDFs (no password handling, no unlocking).
    ///  - PDFs whose pages live in compressed object streams
    ///    (/ObjStm) for page-copy operations, because those objects
    ///    are not present as plain indirect objects to copy.
    ///  - Overwriting any source file; output is written to a temp
    ///    file, re-opened and page-count verified, then moved.
    /// Visual editing, protect/unlock, watermark, page numbers,
    /// annotations and compression from the inventory list are NOT
    /// implemented here and have no buttons in the UI.
    /// </summary>
    internal static class PdfToolsHelper {
        internal sealed class PdfInfo {
            internal string Path = string.Empty;
            internal string Version = string.Empty;
            internal long FileSize;
            internal int PageCount;
            internal bool Encrypted;
            internal bool HasObjectStreams;
            internal string Title = string.Empty;
            internal string Author = string.Empty;
            internal string Subject = string.Empty;
            internal string Keywords = string.Empty;
            internal string Creator = string.Empty;
            internal string Producer = string.Empty;
            internal string CreationDate = string.Empty;
            internal string ModDate = string.Empty;
            internal readonly List<string> PageSizes = new List<string>();
        }

        internal sealed class PdfObject {
            internal int Num;
            internal string Head = string.Empty; // dict / body text, Latin-1
            internal byte[] Stream;              // null = no stream
        }

        sealed class PageRef {
            internal int ObjNum;
            internal readonly Dictionary<string, string> Inherited =
                new Dictionary<string, string>();
            internal string MediaBox = string.Empty;
        }

        sealed class Source {
            internal string Path = string.Empty;
            internal byte[] Bytes;
            internal string Text = string.Empty;
            internal readonly Dictionary<int, PdfObject> Objects =
                new Dictionary<int, PdfObject>();
            internal int RootNum;
            internal int PagesRootNum;
            internal int InfoNum;
            internal bool Encrypted;
            internal bool HasObjectStreams;
            internal string Version = string.Empty;
            internal readonly List<PageRef> Pages = new List<PageRef>();
        }

        static readonly Encoding Latin1 = Encoding.GetEncoding(28591);
        const long MaxPdfBytes = 512L * 1024 * 1024;

        // ---------------------------------------------------- public API

        internal static PdfInfo Inspect(string path)
        {
            Source src = Parse(path);
            var info = new PdfInfo {
                Path = path,
                Version = src.Version,
                FileSize = src.Bytes.Length,
                PageCount = src.Pages.Count,
                Encrypted = src.Encrypted,
                HasObjectStreams = src.HasObjectStreams
            };
            foreach (PageRef page in src.Pages)
                info.PageSizes.Add(FormatMediaBox(page.MediaBox));
            PdfObject infoObj;
            if (src.InfoNum > 0 && src.Objects.TryGetValue(src.InfoNum, out infoObj))
            {
                List<KeyValuePair<string, string>> entries = ParseDictEntries(infoObj.Head);
                info.Title = DecodePdfString(GetEntry(entries, "Title"));
                info.Author = DecodePdfString(GetEntry(entries, "Author"));
                info.Subject = DecodePdfString(GetEntry(entries, "Subject"));
                info.Keywords = DecodePdfString(GetEntry(entries, "Keywords"));
                info.Creator = DecodePdfString(GetEntry(entries, "Creator"));
                info.Producer = DecodePdfString(GetEntry(entries, "Producer"));
                info.CreationDate = DecodePdfString(GetEntry(entries, "CreationDate"));
                info.ModDate = DecodePdfString(GetEntry(entries, "ModDate"));
            }
            return info;
        }

        /// <summary>Basic text extraction. Returns at most maxChars;
        /// truncated is set when more text existed.</summary>
        internal static string ExtractText(string path, int maxChars, out bool truncated)
        {
            Source src = Parse(path);
            var sb = new StringBuilder();
            truncated = false;
            // Page content streams first, in page order, so the text
            // reads front to back; other streams are not page text.
            var contentNums = new List<int>();
            foreach (PageRef page in src.Pages)
            {
                PdfObject pageObj;
                if (!src.Objects.TryGetValue(page.ObjNum, out pageObj)) continue;
                string contents = GetEntry(ParseDictEntries(pageObj.Head), "Contents");
                if (contents == null) continue;
                foreach (int num in CollectRefs(contents)) contentNums.Add(num);
            }
            if (contentNums.Count == 0)
            {
                // Fallback: every stream that looks like content.
                foreach (KeyValuePair<int, PdfObject> kv in src.Objects)
                    if (kv.Value.Stream != null) contentNums.Add(kv.Key);
                contentNums.Sort();
            }
            foreach (int num in contentNums)
            {
                PdfObject obj;
                if (!src.Objects.TryGetValue(num, out obj) || obj.Stream == null)
                    continue;
                byte[] data = DecodeStream(obj);
                if (data == null || data.Length == 0) continue;
                string text = Latin1.GetString(data);
                if (text.IndexOf("Tj", StringComparison.Ordinal) < 0 &&
                    text.IndexOf("TJ", StringComparison.Ordinal) < 0) continue;
                ExtractTextFromContent(text, sb);
                if (sb.Length > maxChars)
                {
                    sb.Length = maxChars;
                    truncated = true;
                    break;
                }
            }
            return sb.ToString().Trim();
        }

        /// <summary>Parse "1,3-5" / "all" into 1-based page numbers,
        /// order preserved, duplicates removed unless keepDuplicates
        /// (reorder may legitimately repeat a page).</summary>
        internal static List<int> ParsePageRange(string text, int pageCount,
            bool keepDuplicates)
        {
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidDataException("Enter pages, for example 1,3-5.");
            string trimmed = text.Trim();
            if (string.Equals(trimmed, "all", StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 1; i <= pageCount; i++) result.Add(i);
                return result;
            }
            foreach (string part in trimmed.Split(','))
            {
                string piece = part.Trim();
                if (piece.Length == 0) continue;
                int dash = piece.IndexOf('-');
                if (dash > 0)
                {
                    int from, to;
                    if (!int.TryParse(piece.Substring(0, dash).Trim(), out from) ||
                        !int.TryParse(piece.Substring(dash + 1).Trim(), out to))
                        throw new InvalidDataException("Page range not understood: " + piece);
                    int step = from <= to ? 1 : -1;
                    for (int p = from; ; p += step)
                    {
                        AddPage(result, p, pageCount, keepDuplicates);
                        if (p == to) break;
                    }
                }
                else
                {
                    int page;
                    if (!int.TryParse(piece, out page))
                        throw new InvalidDataException("Page not understood: " + piece);
                    AddPage(result, page, pageCount, keepDuplicates);
                }
            }
            if (result.Count == 0)
                throw new InvalidDataException("No pages selected.");
            return result;
        }

        static void AddPage(List<int> result, int page, int pageCount,
            bool keepDuplicates)
        {
            if (page < 1 || page > pageCount)
                throw new InvalidDataException(
                    "Page " + page + " is outside 1-" + pageCount + ".");
            if (keepDuplicates || !result.Contains(page)) result.Add(page);
        }

        internal static int Merge(IList<string> inputs, string output)
        {
            if (inputs == null || inputs.Count < 2)
                throw new InvalidDataException("Pick at least two PDFs to merge.");
            var sources = new List<Source>();
            var selections = new List<Selection>();
            for (int i = 0; i < inputs.Count; i++)
            {
                Source src = Parse(inputs[i]);
                sources.Add(src);
                for (int p = 0; p < src.Pages.Count; p++)
                    selections.Add(new Selection(i, p, 0));
            }
            WriteCopied(sources, selections, output, null);
            return selections.Count;
        }

        internal static int ExtractPages(string input, IList<int> pages, string output)
        {
            Source src = Parse(input);
            var selections = new List<Selection>();
            foreach (int page in pages) selections.Add(new Selection(0, page - 1, 0));
            WriteCopied(new List<Source> { src }, selections, output, null);
            return selections.Count;
        }

        internal static int DeletePages(string input, IList<int> pages, string output)
        {
            Source src = Parse(input);
            var remove = new HashSet<int>(pages);
            var selections = new List<Selection>();
            for (int p = 0; p < src.Pages.Count; p++)
                if (!remove.Contains(p + 1)) selections.Add(new Selection(0, p, 0));
            if (selections.Count == 0)
                throw new InvalidDataException("That would delete every page.");
            WriteCopied(new List<Source> { src }, selections, output, null);
            return selections.Count;
        }

        internal static int RotatePages(string input, IList<int> pages,
            int degrees, string output)
        {
            int delta = ((degrees % 360) + 360) % 360;
            if (delta % 90 != 0)
                throw new InvalidDataException("Rotation must be 90, 180 or 270 degrees.");
            Source src = Parse(input);
            var rotate = new HashSet<int>(pages);
            var selections = new List<Selection>();
            for (int p = 0; p < src.Pages.Count; p++)
                selections.Add(new Selection(0, p, rotate.Contains(p + 1) ? delta : 0));
            WriteCopied(new List<Source> { src }, selections, output, null);
            return selections.Count;
        }

        internal static int ReorderPages(string input, IList<int> order, string output)
        {
            Source src = Parse(input);
            var selections = new List<Selection>();
            foreach (int page in order) selections.Add(new Selection(0, page - 1, 0));
            WriteCopied(new List<Source> { src }, selections, output, null);
            return selections.Count;
        }

        /// <summary>One PDF per page into folder. Returns created paths.</summary>
        internal static List<string> Split(string input, string folder)
        {
            Source src = Parse(input);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            string baseName = Path.GetFileNameWithoutExtension(input);
            var created = new List<string>();
            int width = src.Pages.Count.ToString(CultureInfo.InvariantCulture).Length;
            for (int p = 0; p < src.Pages.Count; p++)
            {
                string name = baseName + "-page-" +
                    (p + 1).ToString(CultureInfo.InvariantCulture).PadLeft(width, '0') + ".pdf";
                string output = UniquePath(Path.Combine(folder, name));
                try
                {
                    WriteCopied(new List<Source> { src },
                        new List<Selection> { new Selection(0, p, 0) }, output, null);
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException(
                        "Split stopped at page " + (p + 1) + " after creating " +
                        created.Count + " file(s): " + ex.Message, ex);
                }
                created.Add(output);
            }
            return created;
        }

        /// <summary>Rewrite document metadata. Null keeps the current
        /// value, empty string clears it. Pages are copied unchanged.</summary>
        internal static void SetMetadata(string input, string output,
            string title, string author, string subject, string keywords)
        {
            PdfInfo current = Inspect(input);
            var metadata = new Dictionary<string, string> {
                { "Title", title ?? current.Title },
                { "Author", author ?? current.Author },
                { "Subject", subject ?? current.Subject },
                { "Keywords", keywords ?? current.Keywords },
                { "Creator", current.Creator },
                { "Producer", "AIO_PC_Doctor PDF Tools" }
            };
            Source src = Parse(input);
            var selections = new List<Selection>();
            for (int p = 0; p < src.Pages.Count; p++)
                selections.Add(new Selection(0, p, 0));
            WriteCopied(new List<Source> { src }, selections, output, metadata);
        }

        /// <summary>Extract embedded JPEG images byte-for-byte.</summary>
        internal static List<string> ExtractJpegImages(string input, string folder)
        {
            Source src = Parse(input);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            string baseName = Path.GetFileNameWithoutExtension(input);
            var created = new List<string>();
            var nums = new List<int>(src.Objects.Keys);
            nums.Sort();
            int index = 0;
            foreach (int num in nums)
            {
                PdfObject obj = src.Objects[num];
                if (obj.Stream == null || obj.Stream.Length < 4) continue;
                if (!Regex.IsMatch(obj.Head, @"/DCTDecode\b")) continue;
                if (obj.Stream[0] != 0xFF || obj.Stream[1] != 0xD8) continue;
                index++;
                string output = UniquePath(Path.Combine(folder,
                    baseName + "-image-" + index.ToString(CultureInfo.InvariantCulture) + ".jpg"));
                File.WriteAllBytes(output, obj.Stream);
                created.Add(output);
            }
            return created;
        }

        /// <summary>Native images-to-PDF: one A4 page per image,
        /// image re-encoded as JPEG and embedded as DCTDecode.</summary>
        internal static int ImagesToPdf(IList<string> images, string output)
        {
            if (images == null || images.Count == 0)
                throw new InvalidDataException("Pick at least one image.");
            foreach (string image in images) RefuseSameFile(image, output);

            var objects = new Dictionary<int, PdfObject>();
            int catalogNum = 1, pagesNum = 2, infoNum = 3, next = 4;
            var kids = new List<int>();
            const double pageW = 595.28, pageH = 841.89, margin = 36;
            foreach (string imagePath in images)
            {
                int pixelW, pixelH;
                byte[] jpeg = EncodeJpeg(imagePath, out pixelW, out pixelH);
                double scale = Math.Min((pageW - 2 * margin) / pixelW,
                    (pageH - 2 * margin) / pixelH);
                if (scale > 2.0) scale = 2.0;
                double drawW = pixelW * scale, drawH = pixelH * scale;
                double x = (pageW - drawW) / 2, y = (pageH - drawH) / 2;
                int imageNum = next++, contentNum = next++, pageNum = next++;
                objects[imageNum] = new PdfObject {
                    Num = imageNum,
                    Head = "<< /Type /XObject /Subtype /Image /Width " + pixelW +
                        " /Height " + pixelH + " /ColorSpace /DeviceRGB" +
                        " /BitsPerComponent 8 /Filter /DCTDecode /Length " +
                        jpeg.Length + " >>",
                    Stream = jpeg
                };
                string content = "q " + F(drawW) + " 0 0 " + F(drawH) + " " +
                    F(x) + " " + F(y) + " cm /Im0 Do Q\n";
                byte[] contentBytes = Encoding.ASCII.GetBytes(content);
                objects[contentNum] = new PdfObject {
                    Num = contentNum,
                    Head = "<< /Length " + contentBytes.Length + " >>",
                    Stream = contentBytes
                };
                objects[pageNum] = new PdfObject {
                    Num = pageNum,
                    Head = "<< /Type /Page /Parent " + pagesNum + " 0 R" +
                        " /MediaBox [0 0 " + F(pageW) + " " + F(pageH) + "]" +
                        " /Resources << /XObject << /Im0 " + imageNum + " 0 R >> >>" +
                        " /Contents " + contentNum + " 0 R >>"
                };
                kids.Add(pageNum);
            }
            objects[catalogNum] = new PdfObject {
                Num = catalogNum,
                Head = "<< /Type /Catalog /Pages " + pagesNum + " 0 R >>"
            };
            var kidsText = new StringBuilder();
            foreach (int kid in kids) kidsText.Append(kid).Append(" 0 R ");
            objects[pagesNum] = new PdfObject {
                Num = pagesNum,
                Head = "<< /Type /Pages /Kids [" + kidsText + "] /Count " +
                    kids.Count + " >>"
            };
            objects[infoNum] = new PdfObject {
                Num = infoNum,
                Head = BuildInfoDict(new Dictionary<string, string> {
                    { "Producer", "AIO_PC_Doctor PDF Tools" } })
            };
            WriteVerified(Serialize(objects, catalogNum, infoNum), output, kids.Count);
            return kids.Count;
        }

        static string F(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        static byte[] EncodeJpeg(string imagePath, out int width, out int height)
        {
            using (Image loaded = Image.FromFile(imagePath))
            using (var bitmap = new Bitmap(loaded.Width, loaded.Height))
            {
                ApplyExifOrientation(loaded, bitmap);
                width = bitmap.Width;
                height = bitmap.Height;
                using (var ms = new MemoryStream())
                {
                    ImageCodecInfo codec = null;
                    foreach (ImageCodecInfo candidate in ImageCodecInfo.GetImageEncoders())
                        if (candidate.FormatID == ImageFormat.Jpeg.Guid) codec = candidate;
                    if (codec == null)
                    {
                        bitmap.Save(ms, ImageFormat.Jpeg);
                    }
                    else
                    {
                        using (var parameters = new EncoderParameters(1))
                        {
                            parameters.Param[0] = new EncoderParameter(
                                System.Drawing.Imaging.Encoder.Quality, 90L);
                            bitmap.Save(ms, codec, parameters);
                        }
                    }
                    return ms.ToArray();
                }
            }
        }

        static void ApplyExifOrientation(Image loaded, Bitmap bitmap)
        {
            // Draw onto white first (flattens transparency), then
            // honour the EXIF orientation tag 0x0112 when present.
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                graphics.DrawImage(loaded, 0, 0, loaded.Width, loaded.Height);
            }
            try
            {
                if (Array.IndexOf(loaded.PropertyIdList, 0x0112) < 0) return;
                int orientation = loaded.GetPropertyItem(0x0112).Value[0];
                if (orientation == 3) bitmap.RotateFlip(RotateFlipType.Rotate180FlipNone);
                else if (orientation == 6) bitmap.RotateFlip(RotateFlipType.Rotate90FlipNone);
                else if (orientation == 8) bitmap.RotateFlip(RotateFlipType.Rotate270FlipNone);
                else if (orientation == 2) bitmap.RotateFlip(RotateFlipType.RotateNoneFlipX);
                else if (orientation == 4) bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);
            }
            catch { /* orientation is best-effort */ }
        }

        // ---------------------------------------------------- copy engine

        sealed class Selection {
            internal readonly int SourceIndex;
            internal readonly int PageIndex; // 0-based
            internal readonly int RotateDelta;
            internal Selection(int sourceIndex, int pageIndex, int rotateDelta)
            {
                SourceIndex = sourceIndex;
                PageIndex = pageIndex;
                RotateDelta = rotateDelta;
            }
        }

        static void WriteCopied(List<Source> sources, List<Selection> selections,
            string output, Dictionary<string, string> metadata)
        {
            if (selections.Count == 0)
                throw new InvalidDataException("No pages selected.");
            foreach (Source src in sources)
            {
                RefuseSameFile(src.Path, output);
                if (src.Encrypted)
                    throw new InvalidDataException(
                        Path.GetFileName(src.Path) + " is encrypted. " +
                        "PDF Tools does not unlock protected PDFs.");
                if (src.Pages.Count == 0)
                    throw new InvalidDataException(
                        "No pages found in " + Path.GetFileName(src.Path) +
                        (src.HasObjectStreams
                            ? " (its pages are in compressed object streams, " +
                              "which this native engine cannot copy)."
                            : "."));
                if (src.HasObjectStreams)
                {
                    // Pages were found, but shared resources/fonts may
                    // still hide in object streams; copying would
                    // silently produce a broken file.
                    throw new InvalidDataException(
                        Path.GetFileName(src.Path) + " uses compressed object " +
                        "streams, which this native engine cannot copy safely. " +
                        "Info and text extraction still work.");
                }
            }

            var copier = new Copier(sources);
            var kids = new List<int>();
            foreach (Selection selection in selections)
            {
                Source src = sources[selection.SourceIndex];
                if (selection.PageIndex < 0 || selection.PageIndex >= src.Pages.Count)
                    throw new InvalidDataException("Page selection out of range.");
                kids.Add(copier.CopyPage(selection.SourceIndex,
                    src.Pages[selection.PageIndex], selection.RotateDelta));
            }
            int infoNum = copier.Finish(kids, metadata);
            WriteVerified(Serialize(copier.Output, Copier.CatalogNum, infoNum),
                output, kids.Count);
        }

        sealed class Copier {
            internal const int CatalogNum = 1;
            const int PagesNum = 2;
            readonly List<Source> _sources;
            readonly Dictionary<string, int> _map = new Dictionary<string, int>();
            internal readonly Dictionary<int, PdfObject> Output =
                new Dictionary<int, PdfObject>();
            int _next = 3;

            internal Copier(List<Source> sources)
            {
                _sources = sources;
                for (int i = 0; i < sources.Count; i++)
                {
                    if (sources[i].RootNum > 0) _map[Key(i, sources[i].RootNum)] = CatalogNum;
                    if (sources[i].PagesRootNum > 0)
                        _map[Key(i, sources[i].PagesRootNum)] = PagesNum;
                }
            }

            static string Key(int sourceIndex, int oldNum)
            {
                return sourceIndex + ":" + oldNum;
            }

            internal int CopyPage(int sourceIndex, PageRef page, int rotateDelta)
            {
                string key = Key(sourceIndex, page.ObjNum);
                int existing;
                bool duplicate = _map.TryGetValue(key, out existing) &&
                    Output.ContainsKey(existing);
                int newNum = _next++;
                if (!duplicate) _map[key] = newNum;
                Source src = _sources[sourceIndex];
                PdfObject original = RequireObject(src, page.ObjNum);
                List<KeyValuePair<string, string>> entries =
                    ParseDictEntries(original.Head);
                RemoveEntry(entries, "Parent");
                // Inherited page-tree attributes must travel with the
                // page, or resources/media box are lost.
                foreach (KeyValuePair<string, string> inherited in page.Inherited)
                    if (GetEntry(entries, inherited.Key) == null)
                        entries.Add(new KeyValuePair<string, string>(
                            inherited.Key, inherited.Value));
                if (GetEntry(entries, "MediaBox") == null)
                    entries.Add(new KeyValuePair<string, string>(
                        "MediaBox", "[0 0 612 792]"));
                if (rotateDelta != 0)
                {
                    int current = 0;
                    string rotate = GetEntry(entries, "Rotate");
                    if (rotate != null) int.TryParse(rotate.Trim(), out current);
                    int updated = ((current + rotateDelta) % 360 + 360) % 360;
                    SetEntry(entries, "Rotate",
                        updated.ToString(CultureInfo.InvariantCulture));
                }
                SetEntry(entries, "Parent", PagesNum + " 0 R");
                if (GetEntry(entries, "Type") == null)
                    entries.Insert(0, new KeyValuePair<string, string>("Type", "/Page"));
                string head = RewriteRefs(BuildDict(entries),
                    old => CopyObject(sourceIndex, old));
                Output[newNum] = new PdfObject {
                    Num = newNum, Head = head, Stream = original.Stream
                };
                return newNum;
            }

            int CopyObject(int sourceIndex, int oldNum)
            {
                string key = Key(sourceIndex, oldNum);
                int mapped;
                if (_map.TryGetValue(key, out mapped)) return mapped;
                int newNum = _next++;
                _map[key] = newNum; // allocate first: reference cycles
                Source src = _sources[sourceIndex];
                PdfObject original = RequireObject(src, oldNum);
                string head = original.Head;
                List<KeyValuePair<string, string>> entries = ParseDictEntries(head);
                // Only rebuild when the body IS a dict; an array or
                // scalar object containing a dict must pass through
                // with reference rewriting only.
                if (entries.Count > 0 && head.TrimStart().StartsWith("<<"))
                {
                    string type = GetEntry(entries, "Type");
                    if (type != null && (type.Trim() == "/Page" || type.Trim() == "/Pages"))
                    {
                        // A page reached as a dependency (link dest):
                        // never follow its Parent into the whole tree.
                        RemoveEntry(entries, "Parent");
                        RemoveEntry(entries, "Kids");
                        RemoveEntry(entries, "Count");
                        if (type.Trim() == "/Pages")
                            SetEntry(entries, "Type", "/Page");
                        SetEntry(entries, "Parent", PagesNum + " 0 R");
                    }
                    if (original.Stream != null)
                        SetEntry(entries, "Length",
                            original.Stream.Length.ToString(CultureInfo.InvariantCulture));
                    head = BuildDict(entries);
                }
                head = RewriteRefs(head, old => CopyObject(sourceIndex, old));
                Output[newNum] = new PdfObject {
                    Num = newNum, Head = head, Stream = original.Stream
                };
                return newNum;
            }

            internal int Finish(List<int> kids, Dictionary<string, string> metadata)
            {
                var kidsText = new StringBuilder();
                foreach (int kid in kids) kidsText.Append(kid).Append(" 0 R ");
                Output[CatalogNum] = new PdfObject {
                    Num = CatalogNum,
                    Head = "<< /Type /Catalog /Pages " + PagesNum + " 0 R >>"
                };
                Output[PagesNum] = new PdfObject {
                    Num = PagesNum,
                    Head = "<< /Type /Pages /Kids [" + kidsText + "] /Count " +
                        kids.Count + " >>"
                };
                if (metadata != null)
                {
                    int infoNum = _next++;
                    Output[infoNum] = new PdfObject {
                        Num = infoNum, Head = BuildInfoDict(metadata)
                    };
                    return infoNum;
                }
                Source first = _sources[0];
                if (first.InfoNum > 0 && first.Objects.ContainsKey(first.InfoNum))
                    return CopyObject(0, first.InfoNum);
                int minimal = _next++;
                Output[minimal] = new PdfObject {
                    Num = minimal,
                    Head = BuildInfoDict(new Dictionary<string, string> {
                        { "Producer", "AIO_PC_Doctor PDF Tools" } })
                };
                return minimal;
            }
        }

        static PdfObject RequireObject(Source src, int num)
        {
            PdfObject obj;
            if (!src.Objects.TryGetValue(num, out obj))
                throw new InvalidDataException(
                    "Object " + num + " is missing from " +
                    Path.GetFileName(src.Path) +
                    " (it may live in a compressed object stream). " +
                    "Refusing to write a broken PDF.");
            return obj;
        }

        static byte[] Serialize(Dictionary<int, PdfObject> objects,
            int catalogNum, int infoNum)
        {
            var nums = new List<int>(objects.Keys);
            nums.Sort();
            int size = nums.Count == 0 ? 1 : nums[nums.Count - 1] + 1;
            using (var ms = new MemoryStream())
            {
                WriteLatin1(ms, "%PDF-1.7\n%\xE2\xE3\xCF\xD3\n");
                var offsets = new Dictionary<int, long>();
                foreach (int num in nums)
                {
                    PdfObject obj = objects[num];
                    offsets[num] = ms.Position;
                    WriteLatin1(ms, num + " 0 obj\n" + obj.Head + "\n");
                    if (obj.Stream != null)
                    {
                        WriteLatin1(ms, "stream\n");
                        ms.Write(obj.Stream, 0, obj.Stream.Length);
                        WriteLatin1(ms, "\nendstream\n");
                    }
                    WriteLatin1(ms, "endobj\n");
                }
                long xref = ms.Position;
                var sb = new StringBuilder();
                sb.Append("xref\n0 ").Append(size).Append('\n');
                sb.Append("0000000000 65535 f \n");
                for (int i = 1; i < size; i++)
                {
                    long offset;
                    if (offsets.TryGetValue(i, out offset))
                        sb.Append(offset.ToString("D10", CultureInfo.InvariantCulture))
                          .Append(" 00000 n \n");
                    else
                        sb.Append("0000000000 65535 f \n");
                }
                sb.Append("trailer\n<< /Size ").Append(size)
                  .Append(" /Root ").Append(catalogNum).Append(" 0 R");
                if (infoNum > 0)
                    sb.Append(" /Info ").Append(infoNum).Append(" 0 R");
                sb.Append(" >>\nstartxref\n").Append(xref).Append("\n%%EOF\n");
                WriteLatin1(ms, sb.ToString());
                return ms.ToArray();
            }
        }

        static void WriteLatin1(Stream stream, string text)
        {
            byte[] bytes = Latin1.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }

        static string BuildInfoDict(Dictionary<string, string> metadata)
        {
            var sb = new StringBuilder("<<");
            foreach (KeyValuePair<string, string> kv in metadata)
            {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                sb.Append(" /").Append(kv.Key).Append(' ')
                  .Append(EncodePdfString(kv.Value));
            }
            sb.Append(" /ModDate ").Append(EncodePdfString(
                "D:" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)));
            sb.Append(" >>");
            return sb.ToString();
        }

        static void WriteVerified(byte[] bytes, string output, int expectedPages)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(output));
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string temp = Path.Combine(directory,
                ".aio-pdf-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temp, bytes);
                PdfInfo check = Inspect(temp);
                if (check.PageCount != expectedPages)
                    throw new InvalidDataException(
                        "Verification failed: wrote " + check.PageCount +
                        " page(s), expected " + expectedPages +
                        ". The output was not kept.");
                if (File.Exists(output)) File.Delete(output);
                File.Move(temp, output);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch { /* best-effort temp cleanup */ }
            }
        }

        static void RefuseSameFile(string source, string output)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(output)) return;
            string a = Path.GetFullPath(source);
            string b = Path.GetFullPath(output);
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(
                    "Output must be a new file; the original is never overwritten: " +
                    Path.GetFileName(source));
        }

        static string UniquePath(string path)
        {
            if (!File.Exists(path)) return path;
            string directory = Path.GetDirectoryName(path);
            string name = Path.GetFileNameWithoutExtension(path);
            string ext = Path.GetExtension(path);
            for (int i = 2; ; i++)
            {
                string candidate = Path.Combine(directory, name + " (" + i + ")" + ext);
                if (!File.Exists(candidate)) return candidate;
            }
        }

        // ---------------------------------------------------- parsing

        static Source Parse(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new InvalidDataException("PDF file not found: " + (path ?? "(none)"));
            var file = new FileInfo(path);
            if (file.Length > MaxPdfBytes)
                throw new InvalidDataException(
                    "PDF is larger than 512 MB; PDF Tools refuses it to avoid " +
                    "loading it fully into memory.");
            byte[] bytes = File.ReadAllBytes(path);
            string text = Latin1.GetString(bytes);
            int header = text.IndexOf("%PDF-", StringComparison.Ordinal);
            if (header < 0 || header > 1024)
                throw new InvalidDataException(
                    Path.GetFileName(path) + " is not a PDF (no %PDF- header).");
            var src = new Source { Path = path, Bytes = bytes, Text = text };
            Match version = Regex.Match(text.Substring(header, Math.Min(16, text.Length - header)),
                @"%PDF-(\d+\.\d+)");
            src.Version = version.Success ? version.Groups[1].Value : string.Empty;

            // Simple integer objects first, for indirect /Length.
            var intObjects = new Dictionary<int, int>();
            foreach (Match m in Regex.Matches(text,
                @"(?m)(?:^|[\r\n])(\d+)[ \t]+\d+[ \t]+obj[ \t\r\n]*(\d+)[ \t\r\n]*endobj"))
            {
                int num, value;
                if (int.TryParse(m.Groups[1].Value, out num) &&
                    int.TryParse(m.Groups[2].Value, out value))
                    intObjects[num] = value;
            }

            int pos = 0;
            foreach (Match m in Regex.Matches(text,
                @"(?m)(?:^|[\r\n])(\d+)[ \t]+(\d+)[ \t]+obj\b"))
            {
                if (m.Index < pos) continue; // inside a stream already skipped
                int num;
                if (!int.TryParse(m.Groups[1].Value, out num)) continue;
                int bodyStart = m.Index + m.Length;
                int streamIdx = FindStreamKeyword(text, bodyStart);
                int endObjIdx = text.IndexOf("endobj", bodyStart, StringComparison.Ordinal);
                if (endObjIdx < 0) break;
                if (streamIdx >= 0 && streamIdx < endObjIdx + 6)
                {
                    string head = text.Substring(bodyStart, streamIdx - bodyStart).Trim();
                    int dataStart = streamIdx + "stream".Length;
                    if (dataStart < text.Length && text[dataStart] == '\r') dataStart++;
                    if (dataStart < text.Length && text[dataStart] == '\n') dataStart++;
                    int length = StreamLength(head, intObjects);
                    byte[] stream;
                    if (length >= 0 && dataStart + length <= bytes.Length)
                    {
                        stream = new byte[length];
                        Array.Copy(bytes, dataStart, stream, 0, length);
                        pos = dataStart + length;
                    }
                    else
                    {
                        int endStream = text.IndexOf("endstream", dataStart,
                            StringComparison.Ordinal);
                        if (endStream < 0) break;
                        int dataEnd = endStream;
                        if (dataEnd > dataStart && text[dataEnd - 1] == '\n') dataEnd--;
                        if (dataEnd > dataStart && text[dataEnd - 1] == '\r') dataEnd--;
                        stream = new byte[Math.Max(0, dataEnd - dataStart)];
                        Array.Copy(bytes, dataStart, stream, 0, stream.Length);
                        pos = endStream + "endstream".Length;
                    }
                    src.Objects[num] = new PdfObject {
                        Num = num, Head = head, Stream = stream
                    };
                }
                else
                {
                    string head = text.Substring(bodyStart, endObjIdx - bodyStart).Trim();
                    src.Objects[num] = new PdfObject { Num = num, Head = head };
                    pos = endObjIdx + "endobj".Length;
                }
            }

            // Trailer (classic) and xref-stream dicts carry Root/Info/Encrypt.
            int trailerIdx = text.LastIndexOf("trailer", StringComparison.Ordinal);
            if (trailerIdx >= 0)
                ReadTrailerDict(src, text.Substring(trailerIdx,
                    Math.Min(4096, text.Length - trailerIdx)));
            foreach (KeyValuePair<int, PdfObject> kv in src.Objects)
            {
                if (Regex.IsMatch(kv.Value.Head, @"/Type\s*/XRef\b"))
                    ReadTrailerDict(src, kv.Value.Head);
                if (Regex.IsMatch(kv.Value.Head, @"/Type\s*/ObjStm\b"))
                    src.HasObjectStreams = true;
            }
            if (src.RootNum == 0)
            {
                foreach (KeyValuePair<int, PdfObject> kv in src.Objects)
                    if (Regex.IsMatch(kv.Value.Head, @"/Type\s*/Catalog\b"))
                    {
                        src.RootNum = kv.Key;
                        break;
                    }
            }
            CollectPages(src);
            return src;
        }

        static int FindStreamKeyword(string text, int from)
        {
            int idx = from;
            while (idx < text.Length)
            {
                idx = text.IndexOf("stream", idx, StringComparison.Ordinal);
                if (idx < 0) return -1;
                bool beforeOk = idx == 0 || text[idx - 1] == '\n' ||
                    text[idx - 1] == '\r' || text[idx - 1] == '>' || text[idx - 1] == ' ';
                int after = idx + "stream".Length;
                bool afterOk = after >= text.Length || text[after] == '\n' ||
                    text[after] == '\r';
                // "endstream" contains "stream"; never match inside it.
                bool notEnd = idx < 3 || text.Substring(idx - 3, 3) != "end";
                if (beforeOk && afterOk && notEnd) return idx;
                idx = after;
            }
            return -1;
        }

        static int StreamLength(string head, Dictionary<int, int> intObjects)
        {
            string length = GetEntry(ParseDictEntries(head), "Length");
            if (length == null) return -1;
            length = length.Trim();
            int direct;
            if (int.TryParse(length, out direct)) return direct;
            List<int> refs = CollectRefs(length);
            int value;
            if (refs.Count == 1 && intObjects.TryGetValue(refs[0], out value))
                return value;
            return -1;
        }

        static void ReadTrailerDict(Source src, string dictText)
        {
            List<KeyValuePair<string, string>> entries = ParseDictEntries(dictText);
            string root = GetEntry(entries, "Root");
            if (root != null)
            {
                List<int> refs = CollectRefs(root);
                if (refs.Count > 0) src.RootNum = refs[0];
            }
            string info = GetEntry(entries, "Info");
            if (info != null)
            {
                List<int> refs = CollectRefs(info);
                if (refs.Count > 0) src.InfoNum = refs[0];
            }
            if (GetEntry(entries, "Encrypt") != null) src.Encrypted = true;
        }

        static void CollectPages(Source src)
        {
            PdfObject catalog;
            if (src.RootNum == 0 ||
                !src.Objects.TryGetValue(src.RootNum, out catalog)) return;
            string pages = GetEntry(ParseDictEntries(catalog.Head), "Pages");
            if (pages == null) return;
            List<int> refs = CollectRefs(pages);
            if (refs.Count == 0) return;
            src.PagesRootNum = refs[0];
            var visited = new HashSet<int>();
            WalkPageTree(src, refs[0],
                new Dictionary<string, string>(), visited, 0);
        }

        static void WalkPageTree(Source src, int num,
            Dictionary<string, string> inherited, HashSet<int> visited, int depth)
        {
            if (depth > 64 || !visited.Add(num)) return;
            PdfObject obj;
            if (!src.Objects.TryGetValue(num, out obj)) return;
            List<KeyValuePair<string, string>> entries = ParseDictEntries(obj.Head);
            var effective = new Dictionary<string, string>(inherited);
            foreach (string key in new[] { "Resources", "MediaBox", "CropBox", "Rotate" })
            {
                string value = GetEntry(entries, key);
                if (value != null) effective[key] = value;
            }
            string kids = GetEntry(entries, "Kids");
            string type = GetEntry(entries, "Type");
            bool isPage = type != null && type.Trim() == "/Page";
            if (isPage || kids == null)
            {
                var page = new PageRef { ObjNum = num };
                foreach (KeyValuePair<string, string> kv in inherited)
                    page.Inherited[kv.Key] = kv.Value;
                string mediaBox;
                page.MediaBox = effective.TryGetValue("MediaBox", out mediaBox)
                    ? mediaBox : string.Empty;
                src.Pages.Add(page);
                return;
            }
            foreach (int kid in CollectRefs(kids))
                WalkPageTree(src, kid, effective, visited, depth + 1);
        }

        static string FormatMediaBox(string mediaBox)
        {
            if (string.IsNullOrEmpty(mediaBox)) return "unknown size";
            var numbers = new List<double>();
            foreach (Match m in Regex.Matches(mediaBox, @"-?\d+(?:\.\d+)?"))
            {
                double value;
                if (double.TryParse(m.Value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out value))
                    numbers.Add(value);
            }
            if (numbers.Count < 4) return mediaBox.Trim();
            double w = Math.Abs(numbers[2] - numbers[0]);
            double h = Math.Abs(numbers[3] - numbers[1]);
            return F(w) + " x " + F(h) + " pt (" +
                F(w / 72.0 * 25.4) + " x " + F(h / 72.0 * 25.4) + " mm)";
        }

        // ---------------------------------------------------- dict handling

        /// <summary>Top-level entries of the first &lt;&lt;...&gt;&gt; dict
        /// in text. Values are raw PDF text, references included.</summary>
        internal static List<KeyValuePair<string, string>> ParseDictEntries(string text)
        {
            var entries = new List<KeyValuePair<string, string>>();
            if (string.IsNullOrEmpty(text)) return entries;
            int start = text.IndexOf("<<", StringComparison.Ordinal);
            if (start < 0) return entries;
            int end = DictEnd(text, start);
            if (end < 0) end = text.Length;
            int i = start + 2;
            while (i < end)
            {
                i = SkipSpaceAndComments(text, i, end);
                if (i >= end || text[i] != '/') break;
                int nameStart = ++i;
                while (i < end && !IsDelimiter(text[i])) i++;
                string name = text.Substring(nameStart, i - nameStart);
                int valueStart = SkipSpaceAndComments(text, i, end);
                int valueEnd = ValueEnd(text, valueStart, end);
                string value = text.Substring(valueStart,
                    Math.Max(0, valueEnd - valueStart)).Trim();
                entries.Add(new KeyValuePair<string, string>(name, value));
                i = valueEnd;
            }
            return entries;
        }

        static int DictEnd(string text, int start)
        {
            int depth = 0, i = start;
            while (i < text.Length - 1)
            {
                char c = text[i];
                if (c == '(') { i = LiteralStringEnd(text, i); continue; }
                if (c == '<' && text[i + 1] == '<') { depth++; i += 2; continue; }
                if (c == '>' && text[i + 1] == '>')
                {
                    depth--;
                    i += 2;
                    if (depth == 0) return i - 2;
                    continue;
                }
                i++;
            }
            return -1;
        }

        static int ValueEnd(string text, int start, int limit)
        {
            int i = start, depth = 0;
            while (i < limit)
            {
                char c = text[i];
                if (c == '(') { i = Math.Min(limit, LiteralStringEnd(text, i)); continue; }
                if (c == '<' && i + 1 < limit && text[i + 1] == '<') { depth++; i += 2; continue; }
                if (c == '>' && i + 1 < limit && text[i + 1] == '>')
                {
                    if (depth == 0) return i;
                    depth--; i += 2; continue;
                }
                if (c == '[') { depth++; i++; continue; }
                if (c == ']') { if (depth > 0) depth--; i++; continue; }
                if (c == '<')
                {
                    int close = text.IndexOf('>', i);
                    i = close < 0 || close > limit ? limit : close + 1;
                    continue;
                }
                if (c == '/' && depth == 0 && i > start) return i;
                i++;
            }
            return limit;
        }

        static int LiteralStringEnd(string text, int start)
        {
            int depth = 0, i = start;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '\\') { i += 2; continue; }
                if (c == '(') depth++;
                else if (c == ')')
                {
                    depth--;
                    if (depth == 0) return i + 1;
                }
                i++;
            }
            return text.Length;
        }

        static int SkipSpaceAndComments(string text, int i, int limit)
        {
            while (i < limit)
            {
                if (char.IsWhiteSpace(text[i])) { i++; continue; }
                if (text[i] == '%')
                {
                    while (i < limit && text[i] != '\n' && text[i] != '\r') i++;
                    continue;
                }
                break;
            }
            return i;
        }

        static bool IsDelimiter(char c)
        {
            return char.IsWhiteSpace(c) || c == '/' || c == '<' || c == '>' ||
                c == '[' || c == ']' || c == '(' || c == ')' || c == '{' ||
                c == '}' || c == '%';
        }

        static string GetEntry(List<KeyValuePair<string, string>> entries, string key)
        {
            foreach (KeyValuePair<string, string> kv in entries)
                if (kv.Key == key) return kv.Value;
            return null;
        }

        static void SetEntry(List<KeyValuePair<string, string>> entries,
            string key, string value)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Key == key)
                {
                    entries[i] = new KeyValuePair<string, string>(key, value);
                    return;
                }
            entries.Add(new KeyValuePair<string, string>(key, value));
        }

        static void RemoveEntry(List<KeyValuePair<string, string>> entries, string key)
        {
            entries.RemoveAll(kv => kv.Key == key);
        }

        static string BuildDict(List<KeyValuePair<string, string>> entries)
        {
            var sb = new StringBuilder("<<");
            foreach (KeyValuePair<string, string> kv in entries)
                sb.Append(" /").Append(kv.Key).Append(' ').Append(kv.Value);
            sb.Append(" >>");
            return sb.ToString();
        }

        // ---------------------------------------------------- references

        internal static List<int> CollectRefs(string text)
        {
            var refs = new List<int>();
            if (string.IsNullOrEmpty(text)) return refs;
            RewriteRefs(text, old => { refs.Add(old); return old; });
            return refs;
        }

        /// <summary>Rewrite "N G R" references, never inside literal
        /// or hex strings (a text string containing "1 0 R" is data).</summary>
        static string RewriteRefs(string text, Func<int, int> map)
        {
            var sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '(')
                {
                    int end = LiteralStringEnd(text, i);
                    sb.Append(text, i, end - i);
                    i = end;
                    continue;
                }
                if (c == '<' && (i + 1 >= text.Length || text[i + 1] != '<'))
                {
                    int close = text.IndexOf('>', i);
                    if (close > i)
                    {
                        sb.Append(text, i, close - i + 1);
                        i = close + 1;
                        continue;
                    }
                }
                if (char.IsDigit(c) && (i == 0 || IsDelimiter(text[i - 1])))
                {
                    Match m = Regex.Match(text.Substring(i,
                        Math.Min(32, text.Length - i)), @"^(\d+)[ \t\r\n]+(\d+)[ \t\r\n]+R\b");
                    if (m.Success)
                    {
                        int old;
                        if (int.TryParse(m.Groups[1].Value, out old))
                        {
                            sb.Append(map(old)).Append(" 0 R");
                            i += m.Length;
                            continue;
                        }
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        // ---------------------------------------------------- strings

        internal static string DecodePdfString(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            raw = raw.Trim();
            byte[] bytes;
            if (raw.StartsWith("(", StringComparison.Ordinal))
                bytes = LiteralStringBytes(raw);
            else if (raw.StartsWith("<", StringComparison.Ordinal) &&
                     !raw.StartsWith("<<", StringComparison.Ordinal))
                bytes = HexStringBytes(raw);
            else
                return raw;
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            // PDFDocEncoding / WinAnsi approximated with Latin-1;
            // exact for the ASCII range that metadata usually uses.
            return Latin1.GetString(bytes);
        }

        static byte[] LiteralStringBytes(string raw)
        {
            var bytes = new List<byte>();
            int i = 1, depth = 1;
            while (i < raw.Length && depth > 0)
            {
                char c = raw[i++];
                if (c == '\\' && i < raw.Length)
                {
                    char esc = raw[i++];
                    switch (esc)
                    {
                        case 'n': bytes.Add((byte)'\n'); break;
                        case 'r': bytes.Add((byte)'\r'); break;
                        case 't': bytes.Add((byte)'\t'); break;
                        case 'b': bytes.Add(8); break;
                        case 'f': bytes.Add(12); break;
                        case '(': case ')': case '\\':
                            bytes.Add((byte)esc); break;
                        case '\r':
                            if (i < raw.Length && raw[i] == '\n') i++;
                            break;
                        case '\n': break;
                        default:
                            if (esc >= '0' && esc <= '7')
                            {
                                int value = esc - '0';
                                for (int k = 0; k < 2 && i < raw.Length &&
                                     raw[i] >= '0' && raw[i] <= '7'; k++)
                                    value = value * 8 + (raw[i++] - '0');
                                bytes.Add((byte)value);
                            }
                            else bytes.Add((byte)esc);
                            break;
                    }
                }
                else if (c == '(') { depth++; bytes.Add((byte)c); }
                else if (c == ')')
                {
                    depth--;
                    if (depth > 0) bytes.Add((byte)c);
                }
                else bytes.Add((byte)c);
            }
            return bytes.ToArray();
        }

        static byte[] HexStringBytes(string raw)
        {
            var hex = new StringBuilder();
            foreach (char c in raw)
                if (Uri.IsHexDigit(c)) hex.Append(c);
            if (hex.Length % 2 == 1) hex.Append('0');
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.ToString(i * 2, 2), 16);
            return bytes;
        }

        static string EncodePdfString(string value)
        {
            bool ascii = true;
            foreach (char c in value)
                if (c < 32 || c > 126) { ascii = false; break; }
            if (ascii)
            {
                return "(" + value.Replace("\\", "\\\\")
                    .Replace("(", "\\(").Replace(")", "\\)") + ")";
            }
            byte[] bytes = Encoding.BigEndianUnicode.GetBytes(value);
            var sb = new StringBuilder("<FEFF");
            foreach (byte b in bytes) sb.Append(b.ToString("X2", CultureInfo.InvariantCulture));
            sb.Append('>');
            return sb.ToString();
        }

        // ---------------------------------------------------- text extraction

        static byte[] DecodeStream(PdfObject obj)
        {
            if (obj.Stream == null) return null;
            if (!Regex.IsMatch(obj.Head, @"/FlateDecode\b")) return obj.Stream;
            // PDF FlateDecode is zlib; DeflateStream wants raw deflate,
            // so skip the 2-byte zlib header. Some producers write raw.
            foreach (int skip in new[] { 2, 0 })
            {
                try
                {
                    using (var input = new MemoryStream(obj.Stream, skip,
                        obj.Stream.Length - skip))
                    using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
                    using (var output = new MemoryStream())
                    {
                        byte[] buffer = new byte[65536];
                        int read;
                        while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            output.Write(buffer, 0, read);
                            if (output.Length > 64 * 1024 * 1024) return null;
                        }
                        if (output.Length > 0) return output.ToArray();
                    }
                }
                catch { /* try the other framing */ }
            }
            return null;
        }

        static void ExtractTextFromContent(string content, StringBuilder sb)
        {
            string lastString = null;
            var arrayStrings = new List<string>();
            bool inArray = false;
            int i = 0;
            while (i < content.Length)
            {
                char c = content[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (c == '%')
                {
                    while (i < content.Length && content[i] != '\n') i++;
                    continue;
                }
                if (c == '(')
                {
                    int end = LiteralStringEnd(content, i);
                    string value = DecodePdfString(content.Substring(i, end - i));
                    if (inArray) arrayStrings.Add(value); else lastString = value;
                    i = end;
                    continue;
                }
                if (c == '<' && (i + 1 >= content.Length || content[i + 1] != '<'))
                {
                    int close = content.IndexOf('>', i);
                    if (close < 0) break;
                    string value = DecodePdfString(content.Substring(i, close - i + 1));
                    if (inArray) arrayStrings.Add(value); else lastString = value;
                    i = close + 1;
                    continue;
                }
                if (c == '[') { inArray = true; arrayStrings.Clear(); i++; continue; }
                if (c == ']') { inArray = false; i++; continue; }
                if (c == '/')
                {
                    i++;
                    while (i < content.Length && !IsDelimiter(content[i])) i++;
                    continue;
                }
                int start = i;
                while (i < content.Length && !IsDelimiter(content[i])) i++;
                if (i == start) { i++; continue; }
                string token = content.Substring(start, i - start);
                if (token == "Tj" && lastString != null)
                {
                    sb.Append(lastString);
                    lastString = null;
                }
                else if (token == "TJ")
                {
                    foreach (string part in arrayStrings) sb.Append(part);
                    arrayStrings.Clear();
                    sb.Append('\n');
                }
                else if ((token == "'" || token == "\"") && lastString != null)
                {
                    sb.Append('\n').Append(lastString).Append('\n');
                    lastString = null;
                }
                else if (token == "Td" || token == "TD" || token == "T*" ||
                         token == "ET")
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.Append('\n');
                }
            }
            if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.Append('\n');
        }
    }
}
