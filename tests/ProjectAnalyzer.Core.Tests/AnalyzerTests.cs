using ProjectAnalyzer.Core;
using ProjectAnalyzer.Core.Utils;
using Xunit;
using System;
using System.IO;

namespace ProjectAnalyzer.Core.Tests;

public class AnalyzerTests : IDisposable
{
    private readonly string _tempProjectDir;
    private readonly string _tempOutputDir;

    public AnalyzerTests()
    {
        _tempProjectDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _tempOutputDir = Path.Combine(_tempProjectDir, "output");
        Directory.CreateDirectory(_tempProjectDir);

        File.WriteAllText(Path.Combine(_tempProjectDir, "TestFile.cs"), "public class Test {}");
        
        var subDir = Path.Combine(_tempProjectDir, "SubDir");
        Directory.CreateDirectory(subDir);
        File.WriteAllText(Path.Combine(subDir, "Readme.md"), "# Hello");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempProjectDir))
        {
            Directory.Delete(_tempProjectDir, true);
        }
    }

    [Fact]
    public void Analyze_GeneratesCorrectResultInMemory_WhenOutputToFileIsFalse()
    {
        // Arrange
        var settings = SettingsLoader.Load(_tempProjectDir, _tempOutputDir, outputToFile: false, omitCodeBlockTicks: false);
        using var analyzer = new Analyzer(settings);

        // Act
        var result = analyzer.Analyze();

        // Assert
        Assert.NotNull(result);
        Assert.Contains("TestFile.cs", result.ProjectTree);
        Assert.Single(result.ProjectContexts);
        Assert.Contains("public class Test {}", result.ProjectContexts[0]);
        
        // OutputToFileがfalseなので、出力先フォルダは作られない
        Assert.False(Directory.Exists(_tempOutputDir));
    }

    [Fact]
    public void Analyze_AppliesIgnorePatternsConsistently_AcrossTreeContextAndSkippedFiles()
    {
        // Arrange: ワイルドカード・パス指定・否定パターンを含む除外設定
        var lib = Path.Combine(_tempProjectDir, "wwwroot", "lib");
        Directory.CreateDirectory(lib);
        File.WriteAllText(Path.Combine(lib, "jquery.js"), "var jq;");
        var otherLib = Path.Combine(_tempProjectDir, "src", "lib");
        Directory.CreateDirectory(otherLib);
        File.WriteAllText(Path.Combine(otherLib, "Keep.cs"), "class Keep {}");
        File.WriteAllText(Path.Combine(_tempProjectDir, "debug.LOG"), "log");
        File.WriteAllText(Path.Combine(_tempProjectDir, "~$設計書.txt"), "lock");
        File.WriteAllBytes(Path.Combine(_tempProjectDir, "old.zip"), new byte[] { 0x50, 0x4B, 0x03, 0x04 });
        File.WriteAllBytes(Path.Combine(_tempProjectDir, "latest.zip"), new byte[] { 0x50, 0x4B, 0x03, 0x04 });
        File.WriteAllText(Path.Combine(_tempProjectDir, ".projectanalyzerignore"),
            "wwwroot/lib\n*.log\n~$*\n*.zip\n!latest.zip\n");

        var settings = SettingsLoader.Load(_tempProjectDir, _tempOutputDir, outputToFile: false, omitCodeBlockTicks: false);
        using var analyzer = new Analyzer(settings);

        // Act
        var result = analyzer.Analyze();
        string context = string.Join("\n", result.ProjectContexts);

        // Assert: 除外対象はツリー・内容・スキップ一覧のいずれにも出ない
        foreach (var excluded in new[] { "jquery.js", "debug.LOG", "~$設計書.txt", "old.zip" })
        {
            Assert.DoesNotContain(excluded, result.ProjectTree);
            Assert.DoesNotContain(excluded, context);
            Assert.DoesNotContain(result.SkippedFiles, f => f.Contains(excluded));
        }

        // パス指定なので src/lib は残る
        Assert.Contains("Keep.cs", result.ProjectTree);
        Assert.Contains("class Keep {}", context);

        // 否定パターンで戻した latest.zip はツリーとスキップ一覧に出る
        Assert.Contains("latest.zip", result.ProjectTree);
        Assert.Contains("latest.zip", result.SkippedFiles);
    }

    // ↓↓↓ ここから追加 ↓↓↓
    [Fact]
    public void Analyze_CreatesMarkdownFiles_WhenOutputToFileIsTrue()
    {
        // Arrange
        // OutputToFileをtrueにして実行
        var settings = SettingsLoader.Load(_tempProjectDir, _tempOutputDir, outputToFile: true, omitCodeBlockTicks: false);
        using var analyzer = new Analyzer(settings);

        // Act
        var result = analyzer.Analyze();

        // Assert
        Assert.True(Directory.Exists(_tempOutputDir)); // 出力フォルダが作成されたか

        string treeFilePath = Path.Combine(_tempOutputDir, "00_ProjectTree.md");
        string contextFilePath = Path.Combine(_tempOutputDir, "01_ProjectContext.md");

        Assert.True(File.Exists(treeFilePath)); // ツリーファイルが生成されたか
        Assert.True(File.Exists(contextFilePath)); // コンテキストファイルが生成されたか

        // 生成されたファイルの中身の検証
        string treeContent = File.ReadAllText(treeFilePath);
        Assert.Contains("TestFile.cs", treeContent);

        string contextContent = File.ReadAllText(contextFilePath);
        Assert.Contains("public class Test {}", contextContent);
    }
}