using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using ProjectAnalyzer.Core.Models;
using ProjectAnalyzer.Core.Utils;
using Xunit;

namespace ProjectAnalyzer.Core.Tests;

public class GitRepositoryClonerTests
{
    private const string Token = "ghp_testtoken1234567890";

    [Fact]
    public void CreateCloneStartInfo_WithToken_KeepsTokenOutOfArguments()
    {
        var startInfo = GitRepositoryCloner.CreateCloneStartInfo("https://github.com/owner/repo", "main", "/tmp/dest", Token);

        // コマンドライン引数は他のユーザーからも見えるため、トークンを含めない
        // Command-line arguments are visible to other users, so the token must not appear there.
        Assert.DoesNotContain(startInfo.ArgumentList, a => a.Contains(Token, StringComparison.Ordinal));
        Assert.Contains("https://github.com/owner/repo", startInfo.ArgumentList);

        // URLにも含めない（含めるとクローン先の .git/config に保存される）
        // Nor in the URL (it would be saved in the clone's .git/config).
        Assert.DoesNotContain(startInfo.ArgumentList, a => a.Contains('@'));
    }

    [Fact]
    public void CreateCloneStartInfo_WithToken_PassesAuthorizationHeaderThroughEnvironment()
    {
        var startInfo = GitRepositoryCloner.CreateCloneStartInfo("https://github.com/owner/repo", "", "/tmp/dest", Token);

        int count = int.Parse(startInfo.Environment["GIT_CONFIG_COUNT"]!);
        int index = count - 1;
        Assert.Equal("http.https://github.com/.extraheader", startInfo.Environment[$"GIT_CONFIG_KEY_{index}"]);

        string expected = Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{Token}"));
        Assert.Equal($"Authorization: Basic {expected}", startInfo.Environment[$"GIT_CONFIG_VALUE_{index}"]);
    }

    [Fact]
    public void CreateCloneStartInfo_WithoutToken_AddsNoAuthorizationHeader()
    {
        var startInfo = GitRepositoryCloner.CreateCloneStartInfo("https://github.com/owner/repo", "", "/tmp/dest", null);

        Assert.DoesNotContain(startInfo.Environment, e => e.Value != null && e.Value.StartsWith("Authorization:", StringComparison.Ordinal));
    }

    [Fact]
    public void CreateCloneStartInfo_DisablesInteractivePrompts()
    {
        var startInfo = GitRepositoryCloner.CreateCloneStartInfo("https://github.com/owner/repo", "", "/tmp/dest", null);

        Assert.Equal("0", startInfo.Environment["GIT_TERMINAL_PROMPT"]);
        Assert.Equal("never", startInfo.Environment["GCM_INTERACTIVE"]);
    }

    [Fact]
    public void CreateCloneStartInfo_PassesBranchAsSeparateArgument()
    {
        var startInfo = GitRepositoryCloner.CreateCloneStartInfo("https://github.com/owner/repo", "feature/x", "/tmp/dest", null);

        var args = startInfo.ArgumentList.ToList();
        int branchFlag = args.IndexOf("-b");
        Assert.True(branchFlag >= 0);
        Assert.Equal("feature/x", args[branchFlag + 1]);
    }

    [Fact]
    public void AddGitConfig_AppendsAfterExistingSettings()
    {
        var environment = new Dictionary<string, string?>
        {
            ["GIT_CONFIG_COUNT"] = "2",
            ["GIT_CONFIG_KEY_0"] = "a.b",
            ["GIT_CONFIG_VALUE_0"] = "1",
            ["GIT_CONFIG_KEY_1"] = "c.d",
            ["GIT_CONFIG_VALUE_1"] = "2",
        };

        GitRepositoryCloner.AddGitConfig(environment, "e.f", "3");

        Assert.Equal("3", environment["GIT_CONFIG_COUNT"]);
        Assert.Equal("a.b", environment["GIT_CONFIG_KEY_0"]);
        Assert.Equal("c.d", environment["GIT_CONFIG_KEY_1"]);
        Assert.Equal("e.f", environment["GIT_CONFIG_KEY_2"]);
        Assert.Equal("3", environment["GIT_CONFIG_VALUE_2"]);
    }

    [Fact]
    public void AddGitConfig_StartsAtZeroWithoutExistingSettings()
    {
        var environment = new Dictionary<string, string?>();

        GitRepositoryCloner.AddGitConfig(environment, "e.f", "3");

        Assert.Equal("1", environment["GIT_CONFIG_COUNT"]);
        Assert.Equal("e.f", environment["GIT_CONFIG_KEY_0"]);
    }

    [Fact]
    public void CloneToTemporaryDirectory_CreatesPrivateRandomFolder()
    {
        string? observedDestination = null;

        string cloneDir = GitRepositoryCloner.CloneToTemporaryDirectory(
            "https://github.com/owner/repo.git",
            out string tempRoot,
            info =>
            {
                observedDestination = info.ArgumentList.Last();
                Directory.CreateDirectory(observedDestination);
            });

        try
        {
            Assert.Equal(cloneDir, observedDestination);
            Assert.Equal("repo", Path.GetFileName(cloneDir));
            Assert.Equal(tempRoot, Path.GetDirectoryName(cloneDir));
            Assert.StartsWith(GitRepositoryCloner.TempDirectoryPrefix, Path.GetFileName(tempRoot));

            if (!OperatingSystem.IsWindows())
            {
                // 他のユーザーからクローンの内容を読まれないよう、作成者のみアクセスできる
                // Only the owner can access it, so other users cannot read the clone.
                var mode = File.GetUnixFileMode(tempRoot);
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, mode);
            }
        }
        finally
        {
            TemporaryDirectory.Delete(tempRoot);
        }
    }

    [Fact]
    public void CloneToTemporaryDirectory_DeletesTemporaryFolderWhenCloneFails()
    {
        string? observedDestination = null;

        var ex = Assert.Throws<Exception>(() => GitRepositoryCloner.CloneToTemporaryDirectory(
            "https://github.com/owner/repo",
            out _,
            info =>
            {
                observedDestination = info.ArgumentList.Last();
                Directory.CreateDirectory(observedDestination);
                File.WriteAllText(Path.Combine(observedDestination, "partial.txt"), "partial");
                throw new InvalidOperationException("fatal: repository not found");
            }));

        Assert.Contains("Git clone failed: fatal: repository not found", ex.Message);
        Assert.NotNull(observedDestination);
        Assert.False(Directory.Exists(Path.GetDirectoryName(observedDestination)));
    }

    [Fact]
    public void CloneToTemporaryDirectory_RejectsTraversalInRepositoryName()
    {
        bool gitRan = false;

        Assert.Throws<ArgumentException>(() => GitRepositoryCloner.CloneToTemporaryDirectory(
            "https://github.com/owner/..",
            out _,
            _ => gitRan = true));

        Assert.False(gitRan);
    }

    [Fact]
    public void RunGit_KillsProcessThatExceedsTimeout()
    {
        if (OperatingSystem.IsWindows()) return;

        var startInfo = new ProcessStartInfo("sleep")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("30");

        var stopwatch = Stopwatch.StartNew();
        Assert.Throws<TimeoutException>(() => GitRepositoryCloner.RunGit(startInfo, TimeSpan.FromMilliseconds(300)));
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Dispose_DeletesWholeTemporaryCloneFolder()
    {
        string root = Directory.CreateTempSubdirectory(GitRepositoryCloner.TempDirectoryPrefix).FullName;
        string cloneDir = Path.Combine(root, "repo");
        Directory.CreateDirectory(Path.Combine(cloneDir, ".git"));
        string readOnlyFile = Path.Combine(cloneDir, ".git", "pack.idx");
        File.WriteAllText(readOnlyFile, "x");
        File.SetAttributes(readOnlyFile, FileAttributes.ReadOnly);

        var settings = new AnalyzerSettings(cloneDir, "", new List<string>(), outputToFile: false, tempClonePath: cloneDir)
        {
            TempCloneRoot = root,
        };

        new Analyzer(settings).Dispose();

        Assert.False(Directory.Exists(root));
    }

    [Theory]
    [InlineData("git version 2.34.1", "2.34.1")]
    [InlineData("git version 2.39.2.windows.1", "2.39.2")]
    [InlineData("git version 2.30.1 (Apple Git-130)", "2.30.1")]
    [InlineData("git version 2.31", "2.31.0")]
    public void ParseGitVersion_ReadsCommonFormats(string output, string expected)
    {
        Assert.Equal(Version.Parse(expected), GitRepositoryCloner.ParseGitVersion(output));
    }

    [Fact]
    public void ParseGitVersion_ReturnsNullForUnexpectedOutput()
    {
        Assert.Null(GitRepositoryCloner.ParseGitVersion("command not found"));
    }

    [Fact]
    public void EnsureGitSupportsToken_RejectsGitOlderThan231()
    {
        var ex = Assert.Throws<NotSupportedException>(() => GitRepositoryCloner.EnsureGitSupportsToken(new Version(2, 30, 2)));

        Assert.Contains("git 2.31 or later", ex.Message);
        Assert.Contains("2.30.2", ex.Message);
    }

    [Theory]
    [InlineData("2.31.0")]
    [InlineData("2.34.1")]
    [InlineData("3.0.0")]
    public void EnsureGitSupportsToken_AcceptsGit231OrLater(string version)
    {
        GitRepositoryCloner.EnsureGitSupportsToken(Version.Parse(version));
    }

    [Fact]
    public void EnsureGitSupportsToken_AcceptsUnknownVersion()
    {
        // バージョンを判定できない場合は止めず、クローン自体の成否に任せる
        // An unknown version does not block; the clone itself decides.
        GitRepositoryCloner.EnsureGitSupportsToken(null);
    }
}
