using ProjectAnalyzer.Core.Utils;
using Xunit;

namespace ProjectAnalyzer.Core.Tests;

public class IgnoreMatcherTests
{
    private static bool IsIgnored(string[] patterns, string path, bool isDirectory = false)
        => new IgnoreMatcher(patterns).IsIgnored(path, isDirectory);

    // --- 後方互換: 名前の完全一致はどの階層でも効く / Backward compatibility: exact names match at any depth ---

    [Theory]
    [InlineData("node_modules", true)]
    [InlineData("src/web/node_modules", true)]
    [InlineData("node_modules_old", false)]
    [InlineData("my_node_modules", false)]
    public void ExactName_MatchesAtAnyDepth(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "node_modules" }, path, isDirectory: true));
    }

    // --- ワイルドカード / Wildcards ---

    [Theory]
    [InlineData("app.log", true)]
    [InlineData("logs/2026/app.log", true)]
    [InlineData("app.log.txt", false)]
    [InlineData("applog", false)]
    public void Star_MatchesWithinName(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "*.log" }, path));
    }

    [Theory]
    [InlineData("~$設計書.xlsx", true)]
    [InlineData("docs/~$仕様書.docx", true)]
    [InlineData("設計書.xlsx", false)]
    public void OfficeLockFile_IsMatchedByTildeDollarStar(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "~$*" }, path));
    }

    [Theory]
    [InlineData("file1.txt", true)]
    [InlineData("file12.txt", false)]
    [InlineData("file.txt", false)]
    public void Question_MatchesExactlyOneCharacter(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "file?.txt" }, path));
    }

    [Fact]
    public void Star_DoesNotCrossFolderBoundary()
    {
        Assert.False(IsIgnored(new[] { "docs/*.md" }, "docs/sub/readme.md"));
        Assert.True(IsIgnored(new[] { "docs/*.md" }, "docs/readme.md"));
    }

    [Fact]
    public void RegexMetaCharacters_AreTreatedLiterally()
    {
        Assert.True(IsIgnored(new[] { "[旧]設計書(v1).xlsx" }, "[旧]設計書(v1).xlsx"));
        Assert.False(IsIgnored(new[] { "a+b.txt" }, "aab.txt"));
        Assert.False(IsIgnored(new[] { "a.txt" }, "abtxt"));
    }

    // --- パス指定 / Path patterns ---

    [Theory]
    [InlineData("wwwroot/lib", true)]
    [InlineData("lib", false)]
    [InlineData("src/lib", false)]
    [InlineData("src/wwwroot/lib", false)]
    public void PathWithSlash_IsRelativeToRoot(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "wwwroot/lib" }, path, isDirectory: true));
    }

    [Theory]
    [InlineData("docs", true)]
    [InlineData("src/docs", false)]
    public void LeadingSlash_AnchorsToRoot(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "/docs" }, path, isDirectory: true));
    }

    [Theory]
    [InlineData("node_modules", true)]
    [InlineData("a/b/node_modules", true)]
    public void LeadingDoubleStar_MatchesAtAnyDepth(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "**/node_modules" }, path, isDirectory: true));
    }

    [Theory]
    [InlineData("a/b", true)]
    [InlineData("a/x/b", true)]
    [InlineData("a/x/y/b", true)]
    [InlineData("c/a/b", false)]
    public void MiddleDoubleStar_MatchesZeroOrMoreFolders(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "a/**/b" }, path));
    }

    [Theory]
    [InlineData("logs/app.txt", true)]
    [InlineData("logs/2026/app.txt", true)]
    [InlineData("logs", false)]
    public void TrailingDoubleStar_MatchesEverythingInside(string path, bool expected)
    {
        Assert.Equal(expected, IsIgnored(new[] { "logs/**" }, path));
    }

    [Fact]
    public void TrailingSlash_MatchesFoldersOnly()
    {
        Assert.True(IsIgnored(new[] { "build/" }, "build", isDirectory: true));
        Assert.False(IsIgnored(new[] { "build/" }, "build", isDirectory: false));
    }

    [Fact]
    public void BackslashSeparator_IsAccepted()
    {
        Assert.True(IsIgnored(new[] { @"wwwroot\lib" }, "wwwroot/lib", isDirectory: true));
        Assert.True(IsIgnored(new[] { "wwwroot/lib" }, @"wwwroot\lib", isDirectory: true));
    }

    // --- 大文字・小文字 / Case ---

    [Theory]
    [InlineData("App.LOG")]
    [InlineData("NODE_MODULES")]
    [InlineData("WWWRoot/Lib")]
    public void Matching_IsCaseInsensitive(string path)
    {
        Assert.True(IsIgnored(new[] { "*.log", "node_modules", "wwwroot/lib" }, path, isDirectory: true));
    }

    // --- 否定パターン / Negation ---

    [Fact]
    public void Negation_ReincludesEarlierExclusion()
    {
        var patterns = new[] { "*.xlsx", "!設計書_最新.xlsx" };
        Assert.True(IsIgnored(patterns, "設計書_旧.xlsx"));
        Assert.False(IsIgnored(patterns, "設計書_最新.xlsx"));
        Assert.False(IsIgnored(patterns, "sub/設計書_最新.xlsx"));
    }

    [Fact]
    public void LastMatchingLine_Wins()
    {
        Assert.True(IsIgnored(new[] { "!a.log", "*.log" }, "a.log"));
        Assert.True(IsIgnored(new[] { "*.log", "!a.log", "a.log" }, "a.log"));
    }

    [Fact]
    public void Negation_WithFolderContentsPattern()
    {
        var patterns = new[] { "old/*", "!old/変更履歴.docx" };
        Assert.True(IsIgnored(patterns, "old/設計書.docx"));
        Assert.False(IsIgnored(patterns, "old/変更履歴.docx"));
        Assert.False(IsIgnored(patterns, "old", isDirectory: true));
    }

    [Fact]
    public void Negation_CanBringBackDefaultExclusion()
    {
        Assert.False(IsIgnored(new[] { "bin", "!bin" }, "bin", isDirectory: true));
    }

    [Fact]
    public void EscapedExclamationAndHash_AreLiteralNames()
    {
        Assert.True(IsIgnored(new[] { @"\!important.txt" }, "!important.txt"));
        Assert.True(IsIgnored(new[] { @"\#memo.txt" }, "#memo.txt"));
    }

    [Fact]
    public void NoMatch_IsNotIgnored()
    {
        Assert.False(IsIgnored(new[] { "*.log", "" , "   ", "!" }, "readme.md"));
    }
}
