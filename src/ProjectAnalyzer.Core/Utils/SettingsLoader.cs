using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProjectAnalyzer.Core.Models;

namespace ProjectAnalyzer.Core.Utils;
/// <summary>
/// アナライザーの設定を読み込むクラスです。
/// A class for loading analyzer settings.
/// </summary>
public static class SettingsLoader
{
    private const string IgnoreFileName = ".projectanalyzerignore";

    /// <summary>
    /// 設定を読み込み、`AnalyzerSettings` オブジェクトを生成します。
    /// デフォルトの除外リストと `.projectanalyzerignore` ファイルの内容をマージします。
    /// Loads the settings and creates an `AnalyzerSettings` object.
    /// It merges the default ignore list with the contents of the `.projectanalyzerignore` file.
    /// </summary>
    /// <param name="projectPath">分析対象のプロジェクトのパス。/ The path to the project to be analyzed.</param>
    /// <param name="outputPath">分析結果を出力するディレクトリのパス。/ The path to the directory where the analysis results will be output.</param>
    /// <param name="outputToFile">ファイル出力を行うかどうかのフラグ。/ A flag indicating whether to perform file output.</param>
    /// <param name="omitCodeBlockTicks">Markdownのコードブロック(```)を省略するかどうかのフラグ。/ A flag indicating whether to omit Markdown code blocks (```).</param>
    /// <param name="outputPerFile">個別にファイルを出力するかどうかのフラグ。/ A flag indicating whether to output files individually.</param>
    /// <param name="sanitizeHtmlTags">HTMLタグを置換するかどうかのフラグ。/ A flag indicating whether to sanitize HTML tags.</param>
    /// <param name="removeIndent">インデントを削除するかどうかのフラグ。/ A flag indicating whether to remove indents.</param>
    /// <param name="enableOcr">画像のOCRを有効にするかどうかのフラグ。/ A flag indicating whether to enable OCR for images.</param>
    /// <param name="maxOutputSize">出力Markdown 1ファイルあたりのサイズのしきい値（バイト）。/ The size threshold per output Markdown file, in bytes.</param>
    /// <returns>読み込まれた設定情報を含む `AnalyzerSettings` インスタンス。/ An `AnalyzerSettings` instance containing the loaded configuration.</returns>
    public static AnalyzerSettings Load(string projectPath, string outputPath, bool outputToFile = true, bool omitCodeBlockTicks = false, bool outputPerFile = false, bool sanitizeHtmlTags = false, bool removeIndent = false, bool enableOcr = false, long maxOutputSize = AnalyzerSettings.DefaultMaxOutputSize)
    {
        string targetPath = projectPath;
        string? tempCloneDir = null;
        string? tempCloneRoot = null;

        // URLの場合は Git Clone を実行する
        // Execute Git Clone if it is a URL.
        if (GitRepositoryCloner.IsGitHubUrl(projectPath))
        {
            // 分析対象のパスをクローンした一時フォルダに差し替える
            // Replace the analysis target path with the cloned temporary folder.
            tempCloneDir = GitRepositoryCloner.CloneToTemporaryDirectory(projectPath, out string cloneRoot);
            tempCloneRoot = cloneRoot;
            targetPath = tempCloneDir;
        }

        try
        {
            var settings = LoadSettings(targetPath, outputPath, tempCloneDir, outputToFile, omitCodeBlockTicks, outputPerFile, sanitizeHtmlTags, removeIndent, enableOcr, maxOutputSize);
            settings.TempCloneRoot = tempCloneRoot;
            return settings;
        }
        catch
        {
            // 設定の読み込みに失敗すると Analyzer が作られず後始末も行われないため、ここで一時フォルダを削除する
            // When loading fails no Analyzer is created to clean up, so the temporary folder is deleted here.
            if (tempCloneRoot != null) TemporaryDirectory.TryDelete(tempCloneRoot);
            throw;
        }
    }

    /// <summary>
    /// 分析対象のフォルダから除外設定を読み込み、`AnalyzerSettings` オブジェクトを生成します。
    /// Loads the ignore settings from the folder to analyze and creates an `AnalyzerSettings` object.
    /// </summary>
    private static AnalyzerSettings LoadSettings(string targetPath, string outputPath, string? tempCloneDir, bool outputToFile, bool omitCodeBlockTicks, bool outputPerFile, bool sanitizeHtmlTags, bool removeIndent, bool enableOcr, long maxOutputSize)
    {
        // 除外パターンは記述順に意味がある（否定パターン ! は、それより前の行で除外したものを戻す）ため、リストで保持する。
        // 既定の除外を先頭に置くことで、利用者が ! で対象に戻すこともできる。
        // Ignore patterns are kept in a list because order matters (a ! pattern re-includes what earlier lines excluded).
        // The defaults come first, so users can bring them back with !.
        // OneNote_RecycleBin は OneNote のノートブックフォルダ内にある、削除済みページの置き場所。
        // OneNote_RecycleBin is where a OneNote notebook folder keeps its deleted pages.
        var ignorePatterns = new List<string>
        {
            "bin", "obj", ".vs", ".git", "OneNote_RecycleBin"
        };

        if (!string.IsNullOrWhiteSpace(outputPath))
        {
            string outputName = Path.GetFileName(Path.GetFullPath(outputPath));
            // 出力フォルダ名が ! で始まる場合に否定パターンと解釈されないようエスケープする
            // Escape an output folder name starting with ! so it is not read as a negation pattern.
            ignorePatterns.Add(outputName.StartsWith('!') ? @"\" + outputName : outputName);
        }
        ignorePatterns.Add(IgnoreFileName);

        string ignoreFilePath = Path.Combine(Path.GetFullPath(targetPath), IgnoreFileName);
        if (File.Exists(ignoreFilePath))
        {
            foreach (var line in File.ReadAllLines(ignoreFilePath))
            {
                // 行頭に空白があるコメント行も読み飛ばせるよう、Trim してから判定する
                // Trim before checking, so comment lines with leading spaces are skipped too.
                string pattern = line.Trim();
                if (pattern.Length > 0 && !pattern.StartsWith('#'))
                {
                    ignorePatterns.Add(pattern);
                }
            }
        }

        return new AnalyzerSettings(targetPath, outputPath, ignorePatterns, outputToFile, omitCodeBlockTicks, outputPerFile, tempCloneDir, sanitizeHtmlTags, removeIndent, enableOcr, maxOutputSize);
    }
}