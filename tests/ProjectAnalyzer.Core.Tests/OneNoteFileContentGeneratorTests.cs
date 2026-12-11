using ProjectAnalyzer.Core.Generators;
using ProjectAnalyzer.Core.Models;
using ProjectAnalyzer.Core.Utils;
using Xunit;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OfficeIMO.OneNote;

namespace ProjectAnalyzer.Core.Tests;

/// <summary>
/// OneNoteファイル(.one, .onepkg)の読み込みに関するテストです。
/// テスト用のOneNoteファイルは OfficeIMO.OneNote の書き込み機能で生成します。
/// Tests for reading OneNote files (.one, .onepkg).
/// The OneNote files under test are generated with the OfficeIMO.OneNote writer.
/// </summary>
public class OneNoteFileContentGeneratorTests : IDisposable
{
    private readonly string _tempDir;

    public OneNoteFileContentGeneratorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
    }

    [Fact]
    public void Generate_ReadsOneNoteFile_WithSectionAndPageHeadingsInOrder()
    {
        // Arrange: ページ・サブページ・ページの順に持つセクションを作成する
        // Create a section holding a page, its subpage and another page.
        var sectionPath = Path.Combine(_tempDir, "議事録.one");
        CreateSection(sectionPath,
            Page("定例会 12/1", 0, Paragraph("12/1の本文")),
            Page("宿題事項", 1, Paragraph("宿題の本文")),
            Page("定例会 12/8", 0, Paragraph("12/8の本文")));

        // Act
        var content = GenerateContent();

        // Assert: セクション名（ファイル名）> ページ名の見出しが付き、サブページは親ページとつながること
        // Pages are headed "section (file name) > page", and a subpage is joined to its parent page.
        int first = content.IndexOf("### 議事録 > 定例会 12/1\n", StringComparison.Ordinal);
        int sub = content.IndexOf("### 議事録 > 定例会 12/1 > 宿題事項\n", StringComparison.Ordinal);
        int second = content.IndexOf("### 議事録 > 定例会 12/8\n", StringComparison.Ordinal);

        Assert.True(first >= 0, "ページの見出しが出力されていません。");
        Assert.True(first < sub && sub < second, "ページの順序または見出しが正しくありません。");
        Assert.True(first < content.IndexOf("12/1の本文", StringComparison.Ordinal));
        Assert.True(sub < content.IndexOf("宿題の本文", StringComparison.Ordinal));
        Assert.True(second < content.IndexOf("12/8の本文", StringComparison.Ordinal));
    }

    [Fact]
    public void Generate_ShiftsInPageHeadings_BelowThePageHeading()
    {
        // Arrange: ページ内に見出し1・2・4を持つセクションを作成する
        // Create a section whose page holds headings 1, 2 and 4.
        var sectionPath = Path.Combine(_tempDir, "設計.one");
        CreateSection(sectionPath,
            Page("設計メモ", 0,
                Paragraph("決定事項", style: "h1"),
                Paragraph("本文A"),
                Paragraph("担当者別", style: "h2"),
                Paragraph("詳細", style: "h4")));

        // Act
        var content = GenerateContent();

        // Assert: ページの見出し(###)より下の階層に下げて出力されること（Markdownの上限は6段）
        // Headings are shifted below the page heading (###), capped at Markdown's six levels.
        Assert.Contains("### 設計 > 設計メモ\n", content);
        Assert.Contains("\n#### 決定事項\n", content);
        Assert.Contains("\n##### 担当者別\n", content);
        Assert.Contains("\n###### 詳細\n", content);
        Assert.Contains("本文A", content);
    }

    [Fact]
    public void Generate_IndentsNestedListItems()
    {
        // Arrange: 入れ子の箇条書きを持つセクションを作成する
        // Create a section with a nested bulleted list.
        var parent = Paragraph("親の項目", ordered: false);
        parent.Children.Add(Paragraph("子の項目", ordered: false));
        var sectionPath = Path.Combine(_tempDir, "リスト.one");
        CreateSection(sectionPath, Page("箇条書き", 0, parent, Paragraph("次の項目", ordered: false)));

        // Act
        var content = GenerateContent();

        // Assert: 子の項目が字下げされ、連続するリスト項目が1行ずつ並ぶこと
        // The child item is indented, and consecutive list items sit on adjacent lines.
        Assert.Contains("- 親の項目\n  - 子の項目\n- 次の項目", content);
    }

    [Fact]
    public void Generate_UsesFirstTableRowAsHeader_WithoutPlaceholderColumns()
    {
        // Arrange: 見出し行の区別が無いOneNoteの表を持つセクションを作成する
        // Create a section with a OneNote table, which has no distinct header row.
        var table = new OneNoteTable();
        table.Rows.Add(Row("", "12/1", "12/2"));
        table.Rows.Add(Row("飛田", "〇", "×"));
        table.Rows.Add(Row("田中", "〇", "〇"));
        var sectionPath = Path.Combine(_tempDir, "出欠.one");
        CreateSection(sectionPath, Page("出欠表", 0, table));

        // Act
        var content = GenerateContent();

        // Assert: 仮の見出し行 "Column 1" は出力されず、表の1行目が見出し行になること
        // The placeholder "Column 1" header is not emitted, and the first table row becomes the header.
        Assert.DoesNotContain("Column 1", content);
        Assert.Contains("|  | 12/1 | 12/2 |\n| --- | --- | --- |\n| 飛田 | 〇 | × |\n| 田中 | 〇 | 〇 |", content);
    }

    [Fact]
    public void Generate_ReadsOneNotePackage_WithSectionGroupsInHeadings()
    {
        // Arrange: ルートのセクションと、セクショングループ内のセクションを持つ .onepkg を作成する
        // Create a .onepkg with a root section and a section inside a section group.
        var notebook = new OneNoteNotebook { Name = "研究ノート" };
        notebook.Sections.Add(NewSection("会議メモ", Page("定例会", 0, Paragraph("会議の本文"))));
        var group = new OneNoteSectionGroup { Name = "開発" };
        group.Sections.Add(NewSection("API仕様", Page("認証", 0, Paragraph("認証の本文"))));
        notebook.SectionGroups.Add(group);

        var packagePath = Path.Combine(_tempDir, "研究ノート.onepkg");
        OneNotePackageWriter.Write(notebook, packagePath);

        // Act
        var content = GenerateContent();

        // Assert: グループ > セクション > ページ の見出しになり、ノートブック名は見出しに含めないこと
        // Pages are headed "group > section > page", without the notebook name.
        Assert.Contains("## 研究ノート.onepkg", content);
        Assert.Contains("### 会議メモ > 定例会\n", content);
        Assert.Contains("### 開発 > API仕様 > 認証\n", content);
        Assert.Contains("会議の本文", content);
        Assert.Contains("認証の本文", content);
        Assert.DoesNotContain("### 研究ノート >", content);
    }

    [Fact]
    public void Generate_ReadsOneNotePackage_WithUtf8NamesLackingTheUtf8Attribute()
    {
        // Arrange: OneNoteがエクスポートした .onepkg と同じく、日本語のファイル名をUTF-8で持ちながら
        // 「名前はUTF-8」の属性(0x80)が付いていない .onepkg を作る
        // Build a .onepkg that, like one exported by OneNote, stores Japanese names in UTF-8 without
        // the "name is UTF-8" attribute (0x80).
        var notebook = new OneNoteNotebook { Name = "ノート" };
        notebook.Sections.Add(NewSection("セクション1", Page("テストページ", 0, Paragraph("日本語の本文"))));

        var packagePath = Path.Combine(_tempDir, "ノート.onepkg");
        OneNotePackageWriter.Write(notebook, packagePath);
        int cleared = ClearCabinetUtf8NameAttributes(packagePath);
        Assert.True(cleared > 0, "テストの前提として、日本語のファイル名に属性が付いている必要があります。");

        // Act
        var content = GenerateContent();

        // Assert: 属性が無くてもUTF-8の名前として読み込まれること
        // The names are read as UTF-8 even without the attribute.
        Assert.Contains("### セクション1 > テストページ\n", content);
        Assert.Contains("日本語の本文", content);
    }

    [Fact]
    public void Generate_MarksUnreadableSectionInPackage_AndKeepsTheOthers()
    {
        // Arrange: 読めるセクションと読めないセクションを持つ .onepkg を作る。
        // パスワード保護されたセクションはライブラリでは作れないため、中身が壊れたセクションで代用する
        // （どちらも、ライブラリはページ0件のセクションと警告の診断情報を返す）。
        // Build a .onepkg with a readable section and an unreadable one. The library cannot create a
        // password-protected section, so a corrupt one stands in (for both, the library returns a section
        // with no pages plus a warning diagnostic).
        var notebook = new OneNoteNotebook { Name = "ノート" };
        notebook.Sections.Add(NewSection("読める", Page("ページ", 0, Paragraph("読める本文"))));
        notebook.Sections.Add(NewSection("壊れた", Page("ページ", 0, Paragraph("壊れた本文"))));

        var notebookDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            OneNoteNotebookWriter.Write(notebook, notebookDir);
            var entries = Directory.GetFiles(notebookDir)
                .Select(path => (Name: Path.GetFileName(path), Data: Path.GetFileName(path) == "壊れた.one"
                    ? Encoding.ASCII.GetBytes("this is not a OneNote section")
                    : File.ReadAllBytes(path)))
                .ToArray();
            File.WriteAllBytes(Path.Combine(_tempDir, "ノート.onepkg"), BuildCabinet(entries));
        }
        finally
        {
            if (Directory.Exists(notebookDir)) Directory.Delete(notebookDir, true);
        }

        // Act
        var content = GenerateContent();

        // Assert: 読めるセクションは出力され、読めないセクションは見出しと理由だけが残ること
        // The readable section is emitted, and only a heading and the reason remain for the unreadable one.
        Assert.Contains("### 読める > ページ\n", content);
        Assert.Contains("読める本文", content);
        Assert.Contains("### 壊れた\n\n[Skipped: The section could not be read:", content);
        Assert.DoesNotContain("壊れた本文", content);
    }

    [Fact]
    public void Generate_EmitsOneNoteOcrText_EvenWhenOcrIsDisabled()
    {
        // Arrange: OneNote側のOCRテキストを持つ画像を含むセクションを作成する（OCRは無効）
        // Create a section with an image that carries OneNote's own OCR text (OCR disabled).
        var image = new OneNoteImage
        {
            FileName = "whiteboard.png",
            Payload = OneNoteBinaryPayload.FromBytes(TestImages.RenderTextPng("IGNORED")),
            OcrText = "ホワイトボードの文字\r\n2行目",
        };
        var sectionPath = Path.Combine(_tempDir, "画像.one");
        CreateSection(sectionPath, Page("写真", 0, Paragraph("前の段落"), image));

        // Act
        var content = GenerateContent();

        // Assert: ファイル内のOCRテキストが、他のOffice形式と同じ形式で出力されること
        // The OCR text in the file is emitted in the same format as the other Office formats.
        Assert.Contains("--- Embedded Image 1 (OneNote OCR) ---\nホワイトボードの文字\n2行目", content);
        Assert.DoesNotContain("IGNORED", content);
    }

    [Fact]
    public void Generate_RecognizesImageWithPaddleOcr_WhenOneNoteHasNoOcrText()
    {
        // Arrange: OneNote側のOCRテキストが無い画像を含むセクションを作成し、OCRを有効にする
        // Create a section with an image lacking OneNote's OCR text, with OCR enabled.
        var image = new OneNoteImage
        {
            FileName = "chart.png",
            Payload = OneNoteBinaryPayload.FromBytes(TestImages.RenderTextPng("Roadmap Q3 Release 24680")),
        };
        var sectionPath = Path.Combine(_tempDir, "OCR.one");
        CreateSection(sectionPath, Page("図", 0, image), Page("次のページ", 0, Paragraph("次の本文")));

        // Act
        var content = GenerateContent(enableOcr: true);

        // Assert: PaddleOCRで認識した文字列が、画像を含むページのセクション内に出力されること
        // The text recognized by PaddleOCR is emitted inside the section of the page holding the image.
        int pageIndex = content.IndexOf("### OCR > 図\n", StringComparison.Ordinal);
        int imageIndex = content.IndexOf("--- Embedded Image 1", StringComparison.Ordinal);
        int ocrIndex = content.IndexOf("24680", StringComparison.Ordinal);
        int nextPageIndex = content.IndexOf("### OCR > 次のページ\n", StringComparison.Ordinal);

        Assert.True(ocrIndex >= 0, "画像内の文字列がOCRで抽出されていません。");
        Assert.True(pageIndex < imageIndex && imageIndex < ocrIndex && ocrIndex < nextPageIndex, "OCR結果がページのセクション内にありません。");
    }

    [Fact]
    public void Generate_OmitsImageWithoutOcrText_WhenOcrIsDisabled()
    {
        // Arrange: OneNote側のOCRテキストが無い画像を含むセクションを作成する（OCRは無効）
        // Create a section with an image lacking OneNote's OCR text (OCR disabled).
        var image = new OneNoteImage
        {
            FileName = "photo.png",
            Payload = OneNoteBinaryPayload.FromBytes(TestImages.RenderTextPng("24680")),
        };
        var sectionPath = Path.Combine(_tempDir, "写真.one");
        CreateSection(sectionPath, Page("写真", 0, Paragraph("本文"), image));

        // Act
        var content = GenerateContent();

        // Assert: Wordと同様、OCRが無効なら画像は出力しないこと
        // As with Word, the image is not emitted when OCR is disabled.
        Assert.Contains("本文", content);
        Assert.DoesNotContain("Embedded Image", content);
    }

    [Fact]
    public void Generate_ShowsAttachedFileName()
    {
        // Arrange: 埋め込みファイルを含むセクションを作成する
        // Create a section with an embedded file.
        var attachment = new OneNoteEmbeddedFile
        {
            FileName = "仕様書.docx",
            Payload = OneNoteBinaryPayload.FromBytes(new byte[] { 1, 2, 3 }),
        };
        var sectionPath = Path.Combine(_tempDir, "添付.one");
        CreateSection(sectionPath, Page("添付ページ", 0, attachment));

        // Act
        var content = GenerateContent();

        // Assert
        Assert.Contains("[Attached File: 仕様書.docx]", content);
    }

    [Fact]
    public void Generate_SplitsOneNoteIntoParts_PerPage_WhenExceedingMaxOutputSize()
    {
        // Arrange: それぞれ単体でしきい値を超えるページを2つ持つセクションを作成する
        // Create a section with two pages that each exceed the threshold on their own.
        var sectionPath = Path.Combine(_tempDir, "大きなノート.one");
        CreateSection(sectionPath,
            Page("ページA", 0, Paragraph(new string('a', 2000))),
            Page("ページB", 0, Paragraph(new string('b', 2000))));

        var settings = new AnalyzerSettings(_tempDir, "", new HashSet<string>(), outputToFile: false, maxOutputSize: 1000);
        var generator = new FileContentGenerator(settings);

        // Act
        var results = generator.Generate();

        // Assert: ページ単位で別のパートへ分割されること
        // The output is split into parts at page boundaries.
        Assert.Equal(2, results.Count);
        Assert.Contains("### 大きなノート > ページA", results[0]);
        Assert.DoesNotContain("### 大きなノート > ページB", results[0]);
        Assert.Contains("### 大きなノート > ページB", results[1]);
        Assert.Contains("**Part:** 1/2", results[0]);
        Assert.Contains("**Part:** 2/2", results[1]);
    }

    [Fact]
    public void Generate_SkipsCorruptOneNoteFile_WithoutThrowing()
    {
        // Arrange: 正常なセクションと、壊れた .one を並べる
        // Place a valid section next to a corrupt .one file.
        CreateSection(Path.Combine(_tempDir, "正常.one"), Page("ページ", 0, Paragraph("正常な本文")));
        File.WriteAllBytes(Path.Combine(_tempDir, "壊れた.one"), new byte[] { 0xE4, 0x52, 0x5C, 0x7B, 0x00, 0x01, 0x02, 0x03 });

        // Act
        var content = GenerateContent();

        // Assert: 壊れたファイルは出力されず、他のファイルの処理は続くこと
        // The corrupt file is left out, and the other file is still processed.
        Assert.Contains("正常な本文", content);
        Assert.DoesNotContain("## 壊れた.one", content);
    }

    [Fact]
    public void Generate_TreatsNotebookTableOfContents_AsSkippedBinary()
    {
        // Arrange: ノートブックの目次ファイル(.onetoc2)を置く
        // Place a notebook table of contents (.onetoc2).
        var tocPath = Path.Combine(_tempDir, "Open Notebook.onetoc2");
        File.WriteAllBytes(tocPath, new byte[] { 0xA1, 0x2F, 0xFF, 0x43, 0x00, 0x00, 0x00, 0x00 });

        var settings = new AnalyzerSettings(_tempDir, "", new HashSet<string>(), outputToFile: false);
        var generator = new FileContentGenerator(settings);

        // Act
        generator.Generate();

        // Assert: 本文を持たないため、内容を抽出しないファイルとして扱われること
        // It holds no content, so it is treated as a file whose content is not extracted.
        Assert.Contains(generator.SkippedBinaryFiles, path => path.EndsWith("Open Notebook.onetoc2", StringComparison.Ordinal));
    }

    [Fact]
    public void Load_ExcludesOneNoteRecycleBin_ByDefault()
    {
        // Act
        var settings = SettingsLoader.Load(_tempDir, "output", false, false);

        // Assert: OneNoteのごみ箱フォルダ（削除済みページ）が既定で除外されること
        // The OneNote recycle bin folder (deleted pages) is excluded by default.
        Assert.Contains("OneNote_RecycleBin", settings.IgnorePatterns);
    }

    private string GenerateContent(bool enableOcr = false)
    {
        var settings = new AnalyzerSettings(_tempDir, "", new HashSet<string>(), outputToFile: false, enableOcr: enableOcr);
        var generator = new FileContentGenerator(settings);
        return string.Concat(generator.Generate()).Replace("\r\n", "\n");
    }

    private static void CreateSection(string path, params OneNotePage[] pages)
    {
        using var section = OneNoteSection.Create(path);
        section.Name = Path.GetFileNameWithoutExtension(path);
        foreach (var page in pages) section.Pages.Add(page);
        section.Save();
    }

    /// <summary>
    /// CABのファイル一覧(CFFILE)から、非ASCIIの名前に付いた属性 0x80 (_A_NAME_IS_UTF) を取り除きます。
    /// Removes the 0x80 attribute (_A_NAME_IS_UTF) from non-ASCII names in the Cabinet file list (CFFILE).
    /// </summary>
    /// <returns>属性を取り除いた件数 / The number of entries whose attribute was removed.</returns>
    private static int ClearCabinetUtf8NameAttributes(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        int position = (int)BitConverter.ToUInt32(bytes, 16);
        int fileCount = BitConverter.ToUInt16(bytes, 28);
        int cleared = 0;

        for (int i = 0; i < fileCount; i++)
        {
            int attributePosition = position + 14;
            int nameStart = position + 16;
            int nameEnd = Array.IndexOf(bytes, (byte)0, nameStart);
            bool hasNonAscii = bytes.Skip(nameStart).Take(nameEnd - nameStart).Any(b => b >= 0x80);

            if (hasNonAscii && (bytes[attributePosition] & 0x80) != 0)
            {
                bytes[attributePosition] &= 0x7F;
                cleared++;
            }

            position = nameEnd + 1;
        }

        File.WriteAllBytes(path, bytes);
        return cleared;
    }

    /// <summary>
    /// 非圧縮のCAB（.onepkg の入れ物）を組み立てます。名前には「名前はUTF-8」の属性(0x80)を付けます。
    /// Builds an uncompressed Cabinet (the container of a .onepkg). Names carry the "name is UTF-8" attribute (0x80).
    /// </summary>
    private static byte[] BuildCabinet((string Name, byte[] Data)[] files)
    {
        const int HeaderSize = 36;
        const int FolderSize = 8;
        var names = files.Select(f => Encoding.UTF8.GetBytes(f.Name)).ToArray();
        var blocks = files.SelectMany(f => f.Data).Chunk(32768).ToArray();
        int dataStart = HeaderSize + FolderSize + names.Sum(n => 16 + n.Length + 1);
        int totalSize = dataStart + blocks.Sum(b => 8 + b.Length);

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        // CFHEADER
        writer.Write(Encoding.ASCII.GetBytes("MSCF"));
        writer.Write(0u);                                   // reserved1
        writer.Write((uint)totalSize);                      // cbCabinet
        writer.Write(0u);                                   // reserved2
        writer.Write((uint)(HeaderSize + FolderSize));      // coffFiles
        writer.Write(0u);                                   // reserved3
        writer.Write((byte)3);                              // versionMinor
        writer.Write((byte)1);                              // versionMajor
        writer.Write((ushort)1);                            // cFolders
        writer.Write((ushort)files.Length);                 // cFiles
        writer.Write((ushort)0);                            // flags
        writer.Write((ushort)0);                            // setID
        writer.Write((ushort)0);                            // iCabinet

        // CFFOLDER（非圧縮）/ CFFOLDER (uncompressed)
        writer.Write((uint)dataStart);
        writer.Write((ushort)blocks.Length);
        writer.Write((ushort)0);

        // CFFILE
        uint offset = 0;
        for (int i = 0; i < files.Length; i++)
        {
            writer.Write((uint)files[i].Data.Length);       // cbFile
            writer.Write(offset);                           // uoffFolderStart
            writer.Write((ushort)0);                        // iFolder
            writer.Write((ushort)0x5A21);                   // date (2025-01-01)
            writer.Write((ushort)0);                        // time
            writer.Write((ushort)0x80);                     // attribs: _A_NAME_IS_UTF
            writer.Write(names[i]);
            writer.Write((byte)0);
            offset += (uint)files[i].Data.Length;
        }

        // CFDATA（チェックサム0は「計算していない」の意味）/ CFDATA (a zero checksum means "not computed")
        foreach (var block in blocks)
        {
            writer.Write(0u);
            writer.Write((ushort)block.Length);
            writer.Write((ushort)block.Length);
            writer.Write(block);
        }

        return stream.ToArray();
    }

    private static OneNoteSection NewSection(string name, params OneNotePage[] pages)
    {
        var section = new OneNoteSection { Name = name };
        foreach (var page in pages) section.Pages.Add(page);
        return section;
    }

    private static OneNotePage Page(string title, int level, params OneNoteElement[] content)
    {
        var page = new OneNotePage { Title = title, Level = level };
        foreach (var element in content) page.DirectContent.Add(element);
        return page;
    }

    private static OneNoteTableRow Row(params string[] cellTexts)
    {
        var row = new OneNoteTableRow();
        foreach (var text in cellTexts)
        {
            var cell = new OneNoteTableCell();
            cell.Content.Add(Paragraph(text));
            row.Cells.Add(cell);
        }
        return row;
    }

    private static OneNoteParagraph Paragraph(string text, string? style = null, bool? ordered = null)
    {
        var paragraph = new OneNoteParagraph();
        if (style != null) paragraph.Style.StyleId = style;
        if (ordered != null) paragraph.List = new OneNoteListInfo { Ordered = ordered.Value, Level = 0 };
        paragraph.Runs.Add(new OneNoteTextRun { Text = text });
        return paragraph;
    }
}
