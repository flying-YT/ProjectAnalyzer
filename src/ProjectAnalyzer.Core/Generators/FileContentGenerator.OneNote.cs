using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OfficeIMO.OneNote;
using OfficeIMO.OneNote.Markdown;

namespace ProjectAnalyzer.Core.Generators;

/// <summary>
/// OneNoteファイル(.one, .onepkg)の読み込み処理です。
/// Reads OneNote files (.one, .onepkg).
/// </summary>
public partial class FileContentGenerator
{
    /// <summary>
    /// OneNoteのセクション・グループ・ページの階層をつなぐ区切り文字です。
    /// The separator that joins the OneNote section group, section and page hierarchy.
    /// </summary>
    private const string OneNotePathSeparator = " > ";

    /// <summary>
    /// 埋め込み画像のバイト列を読み出すときの上限です。これを超える画像はOCRせずエラーとして扱います。
    /// The upper bound when reading embedded image bytes. Larger images are reported as an OCR error.
    /// </summary>
    private const long MaxOneNoteImageBytes = 64L * 1024 * 1024;

    /// <summary>
    /// 段落スタイルIDから見出しレベルを取り出す正規表現です（OneNoteの見出しは "h1"〜"h6"）。
    /// Extracts the heading level from a paragraph style ID (OneNote headings are "h1" to "h6").
    /// </summary>
    private static readonly Regex OneNoteHeadingStyleRegex = new Regex(@"^h([1-6])$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Markdownのリスト項目の行頭記号を取り出す正規表現です。入れ子の字下げ幅を決めるために使います。
    /// Extracts the marker of a Markdown list item, used to determine the indent for nested items.
    /// </summary>
    private static readonly Regex MarkdownListMarkerRegex = new Regex(@"^([-*+]|\d+[.)])[ \t]+");

    /// <summary>
    /// OneNoteとして読み込む拡張子かどうかを判定します。
    /// 目次ファイル(.onetoc2)は本文を持たないため、対象に含めません。
    /// Determines whether the extension is read as a OneNote file.
    /// The table of contents (.onetoc2) holds no content, so it is not included.
    /// </summary>
    private static bool IsOneNoteExtension(string extension)
        => extension is ".one" or ".onepkg";

    /// <summary>
    /// OneNoteファイルを読み込み、ページ単位のセクションに分けて返します。
    /// ファイルから読み取れる内容だけを使い、ノートブックの目次ファイル(.onetoc2)は参照しません。
    /// .one はファイル名をセクション名とし、.onepkg は内部のセクショングループ・セクションの階層を使います。
    /// Reads a OneNote file and returns it split into one section per page.
    /// Only the content of the file itself is used; the notebook table of contents (.onetoc2) is not consulted.
    /// A .one file takes its file name as the section name, while a .onepkg uses its internal
    /// section group and section hierarchy.
    /// </summary>
    /// <param name="filePath">読み込むOneNoteファイルのパス / The path of the OneNote file to read.</param>
    /// <returns>ページごとのセクション一覧 / The sections, one per page.</returns>
    private List<string> ReadOneNoteFile(string filePath)
    {
        var sections = new List<string>();
        var imageContext = new OneNoteImageContext();
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if (extension == ".onepkg")
        {
            // パスワード保護されたセクションなど、読めないセクションがあっても他のセクションは出力する。
            // ごみ箱(OneNote_RecycleBin)は削除済みのページのため含めない。
            // Keep going when a section cannot be read (e.g. a password-protected one), so the rest is still emitted.
            // The recycle bin (OneNote_RecycleBin) holds deleted pages, so it is excluded.
            var options = new OneNoteNotebookReaderOptions
            {
                ContinueOnSectionError = true,
                IncludeRecycleBin = false,
            };
            OneNoteNotebook notebook;
            using (var packageStream = new MemoryStream(ReadOneNotePackageBytes(filePath), writable: false))
            {
                notebook = OneNotePackageReader.Read(packageStream, Path.GetFileName(filePath), options);
            }

            // 読めなかったセクションは、ページ0件のセクションとして残り、理由は警告(Warning)の診断情報として返される。
            // 警告を表示し、そのセクションの位置に読めなかった旨を残すため、セクションの取得元ごとに理由を控える。
            // A section that could not be read stays as a section with no pages, and the reason comes back as a
            // Warning diagnostic. Report it, and record the reason per section source so the output can say so
            // where the section would have been.
            var unreadableSections = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var diagnostic in notebook.Diagnostics.Where(d => d.Severity >= OneNoteDiagnosticSeverity.Warning))
            {
                string reason = DescribeOneNoteReadFailure(diagnostic.Code, diagnostic.Message);
                string entryName = GetOneNotePackageEntryName(diagnostic.SourcePath);
                Console.WriteLine(entryName.Length > 0
                    ? $"   [Warning] OneNote '{Path.GetFileName(filePath)}': section '{entryName}' was skipped. {reason}"
                    : $"   [Warning] OneNote '{Path.GetFileName(filePath)}': {reason}");

                if (!string.IsNullOrEmpty(diagnostic.SourcePath)) unreadableSections[diagnostic.SourcePath] = reason;
            }

            AppendOneNoteSections(sections, notebook.Sections, notebook.SectionGroups, new List<string>(), imageContext, unreadableSections);
        }
        else
        {
            // .one 単体にはセクション名が記録されていないため、OneNote本体と同じくファイル名をセクション名とする
            // A standalone .one carries no section name, so the file name is used, as OneNote itself does.
            OneNoteSection section;
            try
            {
                section = OneNoteSection.Load(filePath);
            }
            catch (OneNoteFormatException ex) when (ex.Code == OneNoteEncryptedRevisionCode)
            {
                // ライブラリのメッセージは内部構造の説明で原因が分かりにくいため、パスワード保護と分かる文に置き換える
                // The library's message describes internal structures, so replace it with one that names the cause.
                throw new InvalidOperationException(DescribeOneNoteReadFailure(ex.Code, ex.Message), ex);
            }

            using (section)
            {
                AppendOneNotePages(sections, section, new List<string> { Path.GetFileNameWithoutExtension(filePath) }, imageContext);
            }
        }

        return sections;
    }

    /// <summary>
    /// .onepkg（CAB形式）を読み込み、UTF-8のファイル名に「名前はUTF-8」の属性を補ったバイト列を返します。
    /// OneNoteがエクスポートした .onepkg は、日本語などのセクション名をUTF-8で書き込みながら、この属性(0x80)を
    /// 付けていません。ライブラリは属性の無い非ASCIIの名前を文字コード不明として拒否するため、UTF-8として正しく
    /// 読める名前に限って属性を補います。CABのファイル一覧にはチェックサムが無いため、書き換えても整合性は保たれます。
    /// Reads a .onepkg (a Cabinet archive) and returns its bytes with the "name is UTF-8" attribute set on UTF-8 names.
    /// A .onepkg exported by OneNote writes non-ASCII section names (e.g. Japanese) in UTF-8 without setting this
    /// attribute (0x80). The library rejects non-ASCII names lacking it as being in an unknown encoding, so the
    /// attribute is added to names that decode as valid UTF-8. The Cabinet file list carries no checksum, so the
    /// archive stays consistent.
    /// ライブラリ側で対応されたら、この処理は不要になる（https://github.com/EvotecIT/OfficeIMO/issues/4384）。
    /// Once the library handles this, the workaround can be removed (https://github.com/EvotecIT/OfficeIMO/issues/4384).
    /// </summary>
    /// <param name="filePath">.onepkg のパス / The path of the .onepkg file.</param>
    /// <returns>属性を補ったバイト列 / The bytes with the attribute added.</returns>
    private static byte[] ReadOneNotePackageBytes(string filePath)
    {
        byte[] bytes = File.ReadAllBytes(filePath);
        AddUtf8NameAttributeToCabinet(bytes);
        return bytes;
    }

    /// <summary>
    /// CABのファイル一覧(CFFILE)を走査し、UTF-8として正しく読める非ASCIIの名前に属性 0x80 (_A_NAME_IS_UTF) を付けます。
    /// CAB形式でない場合や、構造が想定外の場合は何もしません（その後の読み込みでライブラリがエラーを報告します）。
    /// Walks the Cabinet file list (CFFILE) and sets the 0x80 attribute (_A_NAME_IS_UTF) on non-ASCII names that
    /// decode as valid UTF-8. Nothing is changed when the data is not a Cabinet or its structure is unexpected
    /// (the library then reports the error when reading).
    /// </summary>
    /// <param name="bytes">CABのバイト列。その場で書き換えます / The Cabinet bytes, modified in place.</param>
    private static void AddUtf8NameAttributeToCabinet(byte[] bytes)
    {
        const int CabinetHeaderSize = 36;
        const int FileEntryFixedSize = 16;
        const int AttributeOffset = 14;
        const ushort NameIsUtf8 = 0x80;

        if (bytes.Length < CabinetHeaderSize || bytes[0] != (byte)'M' || bytes[1] != (byte)'S' || bytes[2] != (byte)'C' || bytes[3] != (byte)'F') return;

        // CFHEADER: coffFiles（最初のCFFILEの絶対位置）はオフセット16、cFiles（ファイル数）はオフセット28
        // CFHEADER: coffFiles (absolute offset of the first CFFILE) is at offset 16, cFiles (file count) at offset 28.
        long position = BitConverter.ToUInt32(bytes, 16);
        int fileCount = BitConverter.ToUInt16(bytes, 28);
        var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        for (int i = 0; i < fileCount; i++)
        {
            if (position + FileEntryFixedSize >= bytes.Length) return;

            int attributePosition = (int)position + AttributeOffset;
            int nameStart = (int)position + FileEntryFixedSize;
            int nameEnd = Array.IndexOf(bytes, (byte)0, nameStart);
            if (nameEnd < 0) return;

            ushort attributes = BitConverter.ToUInt16(bytes, attributePosition);
            bool hasNonAscii = false;
            for (int j = nameStart; j < nameEnd; j++)
            {
                if (bytes[j] >= 0x80) { hasNonAscii = true; break; }
            }

            if (hasNonAscii && (attributes & NameIsUtf8) == 0)
            {
                try
                {
                    strictUtf8.GetString(bytes, nameStart, nameEnd - nameStart);
                    attributes |= NameIsUtf8;
                    bytes[attributePosition] = (byte)(attributes & 0xFF);
                    bytes[attributePosition + 1] = (byte)(attributes >> 8);
                }
                catch (DecoderFallbackException)
                {
                    // UTF-8として読めない名前（Shift_JISなど）は推測せず、そのままにする
                    // Names that are not valid UTF-8 (e.g. Shift_JIS) are left as they are rather than guessed.
                }
            }

            position = nameEnd + 1;
        }
    }

    /// <summary>
    /// ノートブック内のセクションと、その下のセクショングループを順に出力します。
    /// OneNoteの表示順に合わせて、同じ階層のセクションを先に、セクショングループを後に並べます。
    /// Emits the sections of a notebook level followed by its section groups.
    /// Following the OneNote display order, sections come before section groups at the same level.
    /// </summary>
    private void AppendOneNoteSections(List<string> output, IEnumerable<OneNoteSection> sections, IEnumerable<OneNoteSectionGroup> groups, List<string> parentPath, OneNoteImageContext imageContext, IReadOnlyDictionary<string, string> unreadableSections)
    {
        foreach (var section in sections)
        {
            try
            {
                var sectionPath = new List<string>(parentPath) { NormalizeOneNoteName(section.Name, "(Untitled Section)") };

                // 読めなかったセクションは、存在が分かるよう見出しと理由だけを出力する（非対応ファイルのプレースホルダと同じ考え方）
                // For a section that could not be read, emit only its heading and the reason, so its existence is
                // visible (the same idea as the placeholder for unsupported files).
                if (section.Pages.Count == 0 && section.SourcePath != null && unreadableSections.TryGetValue(section.SourcePath, out var reason))
                {
                    output.Add($"### {string.Join(OneNotePathSeparator, sectionPath)}\n\n[Skipped: {reason}]\n\n");
                    continue;
                }

                AppendOneNotePages(output, section, sectionPath, imageContext);
            }
            finally
            {
                section.Dispose();
            }
        }

        foreach (var group in groups)
        {
            if (group.IsRecycleBin) continue;

            var groupPath = new List<string>(parentPath) { NormalizeOneNoteName(group.Name, "(Untitled Section Group)") };
            AppendOneNoteSections(output, group.Sections, group.SectionGroups, groupPath, imageContext, unreadableSections);
        }
    }

    /// <summary>
    /// 現在の版が暗号化されている（パスワードで保護されている）ことを示すライブラリの診断コードです。
    /// The library diagnostic code indicating that the current revision is encrypted (password-protected).
    /// </summary>
    private const string OneNoteEncryptedRevisionCode = "ONENOTE_ENCRYPTED_CURRENT_REVISION";

    /// <summary>
    /// セクションを読めなかった理由を、利用者に分かる文で返します。パスワード保護以外はライブラリのメッセージをそのまま使います。
    /// Returns the reason a section could not be read in user-facing terms. Anything other than password
    /// protection uses the library's message as-is.
    /// </summary>
    private static string DescribeOneNoteReadFailure(string? code, string message)
        => code == OneNoteEncryptedRevisionCode
            ? "The section is password-protected and cannot be read."
            : $"The section could not be read: {message}";

    /// <summary>
    /// ライブラリの取得元表記 "パッケージ名::エントリ名" からエントリ名（セクションのファイル名）を取り出します。
    /// Extracts the entry name (the section file name) from the library's "package::entry" source notation.
    /// </summary>
    private static string GetOneNotePackageEntryName(string? sourcePath)
    {
        if (string.IsNullOrEmpty(sourcePath)) return "";
        int separator = sourcePath.LastIndexOf("::", StringComparison.Ordinal);
        return separator >= 0 ? sourcePath[(separator + 2)..] : "";
    }

    /// <summary>
    /// セクション内のページを、1ページ1セクションとして出力します。
    /// サブページは親ページのタイトルを " > " でつないだ見出しにします。
    /// 競合コピー・変更履歴・削除済みのページは、内容が重複したり古かったりするため出力しません。
    /// Emits the pages of a section, one output section per page.
    /// A subpage is headed by its parent page titles joined with " > ".
    /// Conflict copies, version history and deleted pages are skipped, as they duplicate or predate the content.
    /// </summary>
    private void AppendOneNotePages(List<string> output, OneNoteSection section, List<string> sectionPath, OneNoteImageContext imageContext)
    {
        // ページのレベル(0=ページ、1以上=サブページ)ごとに、直近のタイトルを保持する
        // Track the most recent title at each page level (0 = page, 1 or more = subpage).
        var titlesByLevel = new List<string>();

        foreach (var page in section.Pages)
        {
            if (page.IsConflictPage || page.IsVersionHistoryPage || page.IsDeleted) continue;

            // 親の無いサブページ（先頭ページがサブページの場合など）は、存在する階層までに切り詰める
            // A subpage without a parent (e.g. the first page is a subpage) is clamped to the levels that exist.
            int level = Math.Clamp(page.Level, 0, titlesByLevel.Count);
            if (titlesByLevel.Count > level) titlesByLevel.RemoveRange(level, titlesByLevel.Count - level);
            titlesByLevel.Add(NormalizeOneNoteName(page.Title, "(Untitled Page)"));

            var sb = new StringBuilder();
            sb.AppendLine($"### {string.Join(OneNotePathSeparator, sectionPath.Concat(titlesByLevel))}");
            sb.AppendLine();

            string body = RenderOneNotePageBody(page, imageContext);
            if (body.Length > 0)
            {
                sb.AppendLine(body);
                sb.AppendLine();
            }

            output.Add(sb.ToString());
        }
    }

    /// <summary>
    /// ページ本文をMarkdownに変換します。
    /// ページ内の見出しと画像はこのツールの出力形式に合わせて自前で変換し、それ以外（段落・リスト・表など）は
    /// ライブラリのMarkdown変換を使います。ライブラリは見出しを本文として出力し、画像のOCRテキストを画像の
    /// 代替テキストに埋め込むためです。
    /// Converts the page body to Markdown.
    /// In-page headings and images are converted here to match this tool's output format, while everything
    /// else (paragraphs, lists, tables and so on) uses the library's Markdown projection. The library emits
    /// headings as plain paragraphs and embeds image OCR text in the image alt text.
    /// </summary>
    private string RenderOneNotePageBody(OneNotePage page, OneNoteImageContext imageContext)
    {
        var blocks = new List<OneNoteBlock>();
        RenderOneNoteElements(page.DirectContent, "", blocks, imageContext);
        RenderOneNoteElements(page.Outlines, "", blocks, imageContext);

        var sb = new StringBuilder();
        for (int i = 0; i < blocks.Count; i++)
        {
            if (i > 0)
            {
                // 連続するリスト項目は1行ずつ並べ、それ以外のブロックの間には空行を入れる
                // Consecutive list items sit on adjacent lines; other blocks are separated by a blank line.
                sb.Append(blocks[i - 1].IsListItem && blocks[i].IsListItem ? "\n" : "\n\n");
            }
            sb.Append(blocks[i].Text);
        }

        return sb.ToString();
    }

    /// <summary>
    /// 要素の並びを再帰的にMarkdownのブロックへ変換します。
    /// Recursively converts a sequence of elements into Markdown blocks.
    /// </summary>
    /// <param name="elements">変換対象の要素 / The elements to convert.</param>
    /// <param name="listIndent">入れ子のリスト項目に付ける字下げ / The indent applied to nested list items.</param>
    /// <param name="blocks">変換結果の追加先 / The destination for the converted blocks.</param>
    /// <param name="imageContext">画像の通し番号などの状態 / The image numbering state.</param>
    private void RenderOneNoteElements(IEnumerable<OneNoteElement> elements, string listIndent, List<OneNoteBlock> blocks, OneNoteImageContext imageContext)
    {
        foreach (var element in elements)
        {
            switch (element)
            {
                case OneNoteOutline outline:
                    RenderOneNoteElements(outline.Children, listIndent, blocks, imageContext);
                    break;

                case OneNoteParagraph paragraph:
                    RenderOneNoteParagraph(paragraph, listIndent, blocks, imageContext);
                    break;

                case OneNoteImage image:
                    string imageText = RenderOneNoteImage(image, imageContext);
                    if (imageText.Length > 0) blocks.Add(new OneNoteBlock(imageText, false));
                    break;

                // 手書き(Ink)はライブラリが認識済みの文字を出力するため、他の埋め込みと分けて扱う
                // Ink goes through the library, which emits its recognized text, unlike other embedded objects.
                case OneNoteInk:
                    AddLibraryMarkdownBlock(element, blocks);
                    break;

                case OneNoteEmbeddedFile or OneNoteMedia:
                    var binary = (OneNoteBinaryElement)element;
                    string fileName = string.IsNullOrWhiteSpace(binary.FileName) ? "(unnamed)" : binary.FileName.Trim();
                    blocks.Add(new OneNoteBlock($"[Attached File: {fileName}]", false));
                    break;

                default:
                    // 表・数式など。表のセル内の画像は、ライブラリの出力（OCRテキストを代替テキストに含む）に任せる
                    // Tables, math and so on. Images inside table cells are left to the library output,
                    // which carries their OCR text as alt text.
                    AddLibraryMarkdownBlock(element, blocks);
                    break;
            }
        }
    }

    /// <summary>
    /// 段落を変換します。見出しスタイルの段落はMarkdownの見出しに、それ以外はライブラリの変換結果にします。
    /// 子要素（字下げされた段落や入れ子のリスト）は段落と分けて変換し、リストの入れ子は字下げで表します。
    /// Converts a paragraph. A heading-styled paragraph becomes a Markdown heading; anything else uses the
    /// library projection. Children (indented paragraphs and nested lists) are converted separately, and
    /// list nesting is expressed with indentation.
    /// </summary>
    private void RenderOneNoteParagraph(OneNoteParagraph paragraph, string listIndent, List<OneNoteBlock> blocks, OneNoteImageContext imageContext)
    {
        // ライブラリは段落を子要素ごと変換してしまうため、段落自身の分だけを変換するよう一時的に子要素を外す
        // The library converts a paragraph together with its children, so detach them temporarily to
        // convert the paragraph on its own.
        var children = paragraph.Children.ToList();
        string text;
        string? plainText = null;
        paragraph.Children.Clear();
        try
        {
            text = OneNoteMarkdownProjection.ToMarkdown(paragraph, _ => "").Trim();
            if (GetOneNoteHeadingLevel(paragraph) != null)
            {
                plainText = OneNoteMarkdownProjection.ToText(paragraph);
            }
        }
        finally
        {
            foreach (var child in children) paragraph.Children.Add(child);
        }

        string childIndent = listIndent;
        int? headingLevel = GetOneNoteHeadingLevel(paragraph);
        string headingText = plainText == null ? "" : Regex.Replace(plainText, @"\s+", " ").Trim();

        if (headingLevel != null && headingText.Length > 0)
        {
            // "##" はファイル名、"###" はページの見出しに使っているため、ページ内の見出し1は "####" から始める
            // "##" is the file name and "###" the page heading, so an in-page heading 1 starts at "####".
            string hashes = new string('#', Math.Min(headingLevel.Value + 3, 6));
            blocks.Add(new OneNoteBlock($"{hashes} {headingText}", false));
        }
        else if (text.Length > 0)
        {
            if (paragraph.List != null)
            {
                // リスト項目は親の字下げを引き継ぎ、子要素は行頭記号の幅だけさらに字下げする
                // A list item inherits its parent's indent, and its children are indented by the marker width.
                blocks.Add(new OneNoteBlock(IndentLines(text, listIndent), true));
                var marker = MarkdownListMarkerRegex.Match(text);
                childIndent = listIndent + new string(' ', marker.Success ? marker.Length : 2);
            }
            else
            {
                blocks.Add(new OneNoteBlock(text, false));
            }
        }

        RenderOneNoteElements(children, childIndent, blocks, imageContext);
    }

    /// <summary>
    /// 段落の見出しレベル(1〜6)を返します。見出しでない場合は null を返します。
    /// Returns the heading level (1 to 6) of a paragraph, or null when it is not a heading.
    /// </summary>
    private static int? GetOneNoteHeadingLevel(OneNoteParagraph paragraph)
    {
        var match = OneNoteHeadingStyleRegex.Match(paragraph.Style?.StyleId ?? "");
        return match.Success ? int.Parse(match.Groups[1].Value) : null;
    }

    /// <summary>
    /// 画像を、他のOffice形式と同じ "--- Embedded Image N ---" 形式で出力します。
    /// OneNote自身が付けたOCRテキストがあればそれを使い（ファイルから読み取れる内容のため、OCR設定に関わらず出力）、
    /// 無ければOCRが有効な場合に限り PaddleOCR で認識します。
    /// Emits an image in the same "--- Embedded Image N ---" format as the other Office formats.
    /// The OCR text stored by OneNote itself is used when present (it is part of the file, so it is emitted
    /// regardless of the OCR setting); otherwise PaddleOCR runs only when OCR is enabled.
    /// </summary>
    /// <returns>画像のMarkdown。出力するものが無ければ空文字 / The image Markdown, or an empty string when there is nothing to emit.</returns>
    private string RenderOneNoteImage(OneNoteImage image, OneNoteImageContext imageContext)
    {
        string oneNoteOcr = NormalizeOneNoteOcrText(image.OcrText);
        if (oneNoteOcr.Length > 0)
        {
            string result = $"--- Embedded Image {imageContext.ImageCount} (OneNote OCR) ---\n{oneNoteOcr}";
            imageContext.ImageCount++;
            return result;
        }

        if (!_settings.EnableOcr || image.Payload == null) return "";

        string contentType = string.IsNullOrWhiteSpace(image.MediaType) ? "" : image.MediaType.Trim();
        return ProcessImageOcr(() => image.Payload.ToArray(MaxOneNoteImageBytes), contentType, ref imageContext.ImageCount).Trim();
    }

    /// <summary>
    /// OneNoteが付けたOCRテキストの改行をそろえ、空行を取り除きます。
    /// Normalizes line breaks in the OCR text stored by OneNote and drops blank lines.
    /// </summary>
    private static string NormalizeOneNoteOcrText(string? ocrText)
    {
        if (string.IsNullOrWhiteSpace(ocrText)) return "";

        var lines = ocrText.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\v', '\n')
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);
        return string.Join("\n", lines);
    }

    /// <summary>
    /// 要素をライブラリのMarkdown変換で出力します。空の結果は追加しません。
    /// Emits an element with the library's Markdown projection. Empty results are not added.
    /// </summary>
    private static void AddLibraryMarkdownBlock(OneNoteElement element, List<OneNoteBlock> blocks)
    {
        string text = OneNoteMarkdownProjection.ToMarkdown(element, _ => "").Trim();

        // 文字認識されていない手書きは "[Ink]" とだけ出力され、内容の手がかりにならないため出力しない
        // Ink without recognized text comes out as a bare "[Ink]", which says nothing about the content, so drop it.
        if (text == "[Ink]") return;

        // 表のセル内の画像は、リンク先の無い "![OCRテキスト]()" として出力されるため、画像であることが分かる表記に置き換える
        // An image inside a table cell comes out as "![OCR text]()" with no link target, so rewrite it to
        // a notation that reads as an image.
        text = EmptyImageLinkRegex.Replace(text, match =>
        {
            string alt = match.Groups[1].Value.Trim();
            alt = Regex.Replace(alt, @"^(<br>|\s)+|(<br>|\s)+$", "");
            return alt.Length > 0 ? $"[Image: {alt}]" : "[Image]";
        });

        if (element is OneNoteTable) text = PromoteFirstTableRowToHeader(text);

        if (text.Length > 0) blocks.Add(new OneNoteBlock(text, false));
    }

    /// <summary>
    /// OneNoteの表には見出し行の区別が無いため、ライブラリは "| Column 1 | Column 2 |" という仮の見出し行を付けます。
    /// この仮の見出し行を取り除き、表の1行目を見出し行にします。1行しか無い表は、その行だけの表になります。
    /// OneNote tables have no header row, so the library adds a placeholder "| Column 1 | Column 2 |" header.
    /// This removes the placeholder and makes the table's first row the header. A single-row table becomes
    /// a table consisting of that row alone.
    /// </summary>
    /// <param name="markdown">ライブラリが出力した表のMarkdown / The table Markdown emitted by the library.</param>
    /// <returns>1行目を見出し行にした表のMarkdown / The table Markdown with its first row as the header.</returns>
    private static string PromoteFirstTableRowToHeader(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n').ToList();
        var result = new List<string>(lines.Count);

        for (int i = 0; i < lines.Count; i++)
        {
            bool isPlaceholderHeader = i + 1 < lines.Count
                && PlaceholderTableHeaderRegex.IsMatch(lines[i])
                && TableSeparatorRegex.IsMatch(lines[i + 1]);

            if (!isPlaceholderHeader)
            {
                result.Add(lines[i]);
                continue;
            }

            string separator = lines[i + 1];
            if (i + 2 < lines.Count && lines[i + 2].StartsWith('|'))
            {
                // 1行目のデータ行を見出し行に繰り上げ、その直後に区切り行を置く
                // Promote the first data row to the header and place the separator right after it.
                result.Add(lines[i + 2]);
                result.Add(separator);
                i += 2;
            }
            else
            {
                // データ行の無い表は、仮の見出し行ごと出力しない
                // A table with no data rows is dropped together with its placeholder header.
                i += 1;
            }
        }

        return string.Join("\n", result).Trim();
    }

    /// <summary>
    /// ライブラリが付ける仮の見出し行 "| Column 1 | Column 2 |" に一致する正規表現です。
    /// Matches the placeholder header row "| Column 1 | Column 2 |" added by the library.
    /// </summary>
    private static readonly Regex PlaceholderTableHeaderRegex = new Regex(@"^\|(\s*Column \d+\s*\|)+$");

    /// <summary>
    /// Markdownの表の区切り行 "| --- | --- |" に一致する正規表現です。
    /// Matches a Markdown table separator row, "| --- | --- |".
    /// </summary>
    private static readonly Regex TableSeparatorRegex = new Regex(@"^\|(\s*:?-{3,}:?\s*\|)+$");

    /// <summary>
    /// リンク先が空の画像記法 "![代替テキスト]()" に一致する正規表現です。
    /// Matches the image notation with an empty link target, "![alt text]()".
    /// </summary>
    private static readonly Regex EmptyImageLinkRegex = new Regex(@"!\[((?:\\.|[^\]\\])*)\]\(\)");

    /// <summary>
    /// 見出しに使う名前（セクション名・ページタイトル）の空白を1つにまとめます。空の場合は既定の名前を返します。
    /// Collapses whitespace in a name used in a heading (a section name or page title), or returns the
    /// fallback when it is empty.
    /// </summary>
    private static string NormalizeOneNoteName(string? name, string fallback)
    {
        string normalized = Regex.Replace(name ?? "", @"\s+", " ").Trim();
        return normalized.Length > 0 ? normalized : fallback;
    }

    /// <summary>
    /// 複数行のテキストの各行に字下げを付けます。
    /// Prefixes every line of a multi-line text with the indent.
    /// </summary>
    private static string IndentLines(string text, string indent)
    {
        if (indent.Length == 0) return text;
        return string.Join("\n", text.Replace("\r\n", "\n").Split('\n').Select(line => line.Length > 0 ? indent + line : line));
    }

    /// <summary>
    /// 変換したMarkdownの1ブロックです。リスト項目かどうかで、前後のブロックとの区切り方を変えます。
    /// A converted Markdown block. Whether it is a list item decides how it is separated from its neighbors.
    /// </summary>
    private readonly record struct OneNoteBlock(string Text, bool IsListItem);

    /// <summary>
    /// OneNoteファイル1つ分の画像の処理状態です。画像番号はファイル全体で通し番号にします。
    /// The image processing state for one OneNote file. Images are numbered across the whole file.
    /// </summary>
    private sealed class OneNoteImageContext
    {
        public int ImageCount = 1;
    }
}
