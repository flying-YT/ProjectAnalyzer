using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ProjectAnalyzer.Core.Utils;

/// <summary>
/// `.projectanalyzerignore` の除外パターンを、.gitignore に近い規則で照合するクラスです。
/// A class that matches the ignore patterns of `.projectanalyzerignore` using rules close to .gitignore.
/// </summary>
/// <remarks>
/// <para>対応する書き方 / Supported syntax:</para>
/// <list type="bullet">
/// <item><c>/</c> を含まないパターン（例: <c>node_modules</c>, <c>*.log</c>）は、どの階層でも名前に一致します。
/// A pattern without <c>/</c> (e.g. <c>node_modules</c>, <c>*.log</c>) matches the name at any depth.</item>
/// <item>先頭または途中に <c>/</c> を含むパターン（例: <c>wwwroot/lib</c>, <c>/docs</c>）は、解析対象フォルダのルートからの相対パスに一致します。
/// A pattern with a leading or middle <c>/</c> (e.g. <c>wwwroot/lib</c>, <c>/docs</c>) matches the path relative to the analyzed folder.</item>
/// <item>末尾が <c>/</c> のパターンはフォルダにのみ一致します。
/// A pattern ending with <c>/</c> matches folders only.</item>
/// <item><c>*</c> は <c>/</c> 以外の任意の文字列、<c>?</c> は <c>/</c> 以外の任意の1文字、<c>**</c> は任意の階層に一致します。
/// <c>*</c> matches any characters except <c>/</c>, <c>?</c> matches any one character except <c>/</c>, and <c>**</c> matches any number of folders.</item>
/// <item>先頭が <c>!</c> のパターンは、それより前の行で除外されたものを対象に戻します。最後に一致した行の指定が使われます。
/// 名前が <c>!</c> や <c>#</c> で始まるものは <c>\!</c>、<c>\#</c> と書きます。
/// A pattern starting with <c>!</c> re-includes what an earlier line excluded; the last matching line wins.
/// Names that start with <c>!</c> or <c>#</c> are written as <c>\!</c> or <c>\#</c>.</item>
/// <item><c>\</c> はパスの区切りとして <c>/</c> と同じに扱います。
/// <c>\</c> is treated as a path separator, the same as <c>/</c>.</item>
/// </list>
/// <para>大文字・小文字は、OSにかかわらず常に区別しません。
/// Matching is always case-insensitive, regardless of the OS.</para>
/// <para>除外されたフォルダの中は走査されないため、その中のファイルを <c>!</c> で戻すことはできません（.gitignore と同じ）。
/// Because an excluded folder is not walked, files inside it cannot be re-included with <c>!</c> (same as .gitignore).</para>
/// </remarks>
public sealed class IgnoreMatcher
{
    private readonly List<Rule> _rules = new();

    /// <summary>
    /// IgnoreMatcher クラスの新しいインスタンスを初期化します。
    /// Initializes a new instance of the IgnoreMatcher class.
    /// </summary>
    /// <param name="patterns">除外パターン。記述順に評価されます。/ The ignore patterns, evaluated in order.</param>
    public IgnoreMatcher(IEnumerable<string> patterns)
    {
        foreach (var pattern in patterns)
        {
            var rule = Parse(pattern);
            if (rule != null) _rules.Add(rule);
        }
    }

    /// <summary>
    /// 指定されたファイルまたはフォルダが除外対象かどうかを判定します。
    /// Determines whether the specified file or folder is ignored.
    /// </summary>
    /// <param name="relativePath">解析対象フォルダのルートからの相対パス / The path relative to the analyzed folder.</param>
    /// <param name="isDirectory">フォルダであれば true / True if the entry is a folder.</param>
    /// <returns>除外対象であれば true / True if the entry is ignored.</returns>
    public bool IsIgnored(string relativePath, bool isDirectory)
    {
        string path = relativePath.Replace('\\', '/').Trim('/');
        if (path.Length == 0) return false;

        string name = path.Substring(path.LastIndexOf('/') + 1);

        // .gitignore と同じく、最後に一致した行の指定を採用する
        // As in .gitignore, the last matching line decides.
        bool ignored = false;
        foreach (var rule in _rules)
        {
            if (rule.DirectoryOnly && !isDirectory) continue;
            if (rule.Regex.IsMatch(rule.Anchored ? path : name))
            {
                ignored = !rule.Negated;
            }
        }
        return ignored;
    }

    /// <summary>
    /// 1行分のパターンを解釈します。空のパターンは null を返します。
    /// Parses one pattern line. Returns null for an empty pattern.
    /// </summary>
    private static Rule? Parse(string raw)
    {
        string pattern = raw.Trim();
        if (pattern.Length == 0) return null;

        bool negated = false;
        if (pattern.StartsWith(@"\!", StringComparison.Ordinal) || pattern.StartsWith(@"\#", StringComparison.Ordinal))
        {
            // 名前そのものが ! や # で始まる場合のエスケープ
            // Escape for names that themselves start with ! or #.
            pattern = pattern.Substring(1);
        }
        else if (pattern[0] == '!')
        {
            negated = true;
            pattern = pattern.Substring(1);
        }

        // Windows の区切り文字で書かれた指定も受け付ける
        // Accept patterns written with the Windows path separator.
        pattern = pattern.Replace('\\', '/');

        bool directoryOnly = pattern.EndsWith('/');
        pattern = pattern.TrimEnd('/');

        // 先頭または途中に / があればルートからの相対パスとして扱う
        // A leading or middle / makes the pattern relative to the root.
        bool anchored = pattern.Contains('/');
        pattern = pattern.TrimStart('/');
        if (pattern.Length == 0) return null;

        var regex = new Regex("^" + GlobToRegex(pattern) + "$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return new Rule(regex, negated, directoryOnly, anchored);
    }

    /// <summary>
    /// グロブパターンを正規表現に変換します。
    /// Converts a glob pattern into a regular expression.
    /// </summary>
    private static string GlobToRegex(string pattern)
    {
        var segments = pattern.Split('/');
        var sb = new StringBuilder();

        for (int i = 0; i < segments.Length; i++)
        {
            bool isLast = i == segments.Length - 1;

            if (segments[i] == "**")
            {
                // 末尾の ** は配下すべて、それ以外の ** は0個以上のフォルダに一致する
                // A trailing ** matches everything below; any other ** matches zero or more folders.
                sb.Append(isLast ? ".*" : "(?:.*/)?");
                continue;
            }

            foreach (char c in segments[i])
            {
                sb.Append(c switch
                {
                    '*' => "[^/]*",
                    '?' => "[^/]",
                    _ => Regex.Escape(c.ToString()),
                });
            }

            if (!isLast) sb.Append('/');
        }

        return sb.ToString();
    }

    private sealed record Rule(Regex Regex, bool Negated, bool DirectoryOnly, bool Anchored);
}
