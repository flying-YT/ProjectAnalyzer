using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ProjectAnalyzer.Core.Utils;

/// <summary>
/// GitHubリポジトリを一時フォルダへクローンするクラスです。
/// Clones a GitHub repository into a temporary folder.
/// </summary>
internal static class GitRepositoryCloner
{
    /// <summary>
    /// クローンするURLとして受け付ける接頭辞 / The prefix accepted as a repository URL to clone.
    /// </summary>
    internal const string GitHubUrlPrefix = "https://github.com/";

    /// <summary>
    /// 一時フォルダ名の接頭辞 / The name prefix of the temporary folders.
    /// </summary>
    internal const string TempDirectoryPrefix = "ProjectAnalyzer-";

    /// <summary>
    /// クローンの完了を待つ時間の上限。応答の無いネットワークなどで処理が戻らなくなるのを防ぐ。
    /// How long to wait for a clone to finish, so that an unresponsive network cannot hang the process.
    /// </summary>
    internal static readonly TimeSpan CloneTimeout = TimeSpan.FromMinutes(10);

    /// <summary>
    /// トークンを環境変数経由の設定(GIT_CONFIG_COUNT)で渡すために必要な git の最小バージョン。
    /// The minimum git version that reads configuration from environment variables (GIT_CONFIG_COUNT), used to pass the token.
    /// </summary>
    internal static readonly Version MinimumGitVersionForToken = new Version(2, 31);

    /// <summary>
    /// 指定されたパスがクローン対象のGitHubリポジトリのURLかどうかを判定します。
    /// Determines whether the specified path is a GitHub repository URL to clone.
    /// </summary>
    /// <param name="path">判定対象のパス / The path to inspect.</param>
    /// <returns>GitHubのURLの場合は true / true for a GitHub URL.</returns>
    internal static bool IsGitHubUrl(string path)
        => path.StartsWith(GitHubUrlPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// リポジトリを新しい一時フォルダへクローンし、クローン先のパスを返します。
    /// 一時フォルダは実行のたびにランダムな名前で作られ、Unix系では作成したユーザーだけがアクセスできます。
    /// クローンに失敗した場合は、一時フォルダを削除してから例外を投げます。
    /// Clones the repository into a new temporary folder and returns the path of the clone.
    /// The temporary folder gets a random name on every run and, on Unix, only the creating user can access it.
    /// When the clone fails, the temporary folder is deleted before the exception is thrown.
    /// </summary>
    /// <param name="repositoryUrl">リポジトリのURL（/tree/ブランチ名 を含んでもよい） / The repository URL, optionally with /tree/branch.</param>
    /// <param name="tempRootPath">作成した一時フォルダ。後始末ではこのフォルダごと削除する / The temporary folder created; cleanup deletes this whole folder.</param>
    /// <param name="runGit">gitの実行処理。テストで差し替えるためのもの / Runs git; replaceable for tests.</param>
    /// <param name="getGitVersion">gitのバージョンの取得処理。テストで差し替えるためのもの / Gets the git version; replaceable for tests.</param>
    /// <returns>クローン先のパス / The path of the clone.</returns>
    internal static string CloneToTemporaryDirectory(string repositoryUrl, out string tempRootPath, Action<ProcessStartInfo>? runGit = null, Func<Version?>? getGitVersion = null)
    {
        var (cloneUrl, branchName) = SplitBranch(repositoryUrl);

        string? token = Environment.GetEnvironmentVariable("GITHUB_PAT");
        if (!string.IsNullOrEmpty(token))
        {
            // 古い git は環境変数経由の設定を無視するため、トークンが使われないまま認証エラーになる。
            // 原因が分かりにくいため、クローンの前に確認して分かりやすいエラーにする。
            // An older git ignores configuration from environment variables, so the token would silently go
            // unused and the clone would fail with an authentication error. Check first and say why instead.
            EnsureGitSupportsToken((getGitVersion ?? GetGitVersion)());
        }

        // リポジトリ名を抽出 (ツリー表示を見やすくするため)
        // Extract repository name (to make the tree view easier to read).
        string repoName = cloneUrl.TrimEnd('/').Split('/').Last();
        if (repoName.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            repoName = repoName.Substring(0, repoName.Length - 4);
        }

        // 共有の一時フォルダの下に固定の名前で作ると、他のユーザーに先回りして作成されたり
        // リンクに差し替えられたりするおそれがある。CreateTempSubdirectory はランダムな名前で作成し、
        // Unix系では作成者のみアクセスできる権限(700)を付ける。
        // A fixed name under the shared temp folder could be created first, or replaced with a link, by
        // another user. CreateTempSubdirectory uses a random name and, on Unix, owner-only permissions (700).
        string tempRoot = Directory.CreateTempSubdirectory(TempDirectoryPrefix).FullName;

        try
        {
            // パストラバーサル対策: repoName が一時フォルダの外に解決されないことを確認する
            // Path traversal guard: ensure repoName does not resolve outside the temporary folder.
            string cloneDir = Path.GetFullPath(Path.Combine(tempRoot, repoName));
            if (!cloneDir.StartsWith(tempRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new ArgumentException("Invalid repository name in URL: path traversal detected.");
            }

            if (!string.IsNullOrEmpty(token))
            {
                Console.WriteLine("🔒 Using Personal Access Token for authentication.");
            }

            Console.WriteLine(string.IsNullOrEmpty(branchName)
                ? $"📥 Cloning repository from {cloneUrl}..."
                : $"📥 Cloning repository from {cloneUrl} (Branch: {branchName})...");

            var startInfo = CreateCloneStartInfo(cloneUrl, branchName, cloneDir, token);

            try
            {
                (runGit ?? (info => RunGit(info, CloneTimeout)))(startInfo);
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                string safeCommand = $"git clone --depth 1{(string.IsNullOrEmpty(branchName) ? "" : $" -b {branchName}")} {cloneUrl} {cloneDir}";
                throw new Exception($"Git clone failed: {ex.Message}\nCommand Executed: {safeCommand}", ex);
            }

            tempRootPath = tempRoot;
            return cloneDir;
        }
        catch
        {
            // 失敗時に一時フォルダが残ると、途中まで取得した非公開リポジトリの内容がディスクに残る
            // A folder left behind on failure would keep a partially fetched private repository on disk.
            TemporaryDirectory.TryDelete(tempRoot);
            throw;
        }
    }

    /// <summary>
    /// トークンを使うのに必要なバージョンの git かどうかを確認し、古い場合は例外を投げます。
    /// バージョンを判定できない場合は、確認せずに続行します（クローン自体の成否で判断する）。
    /// Checks that git is recent enough to use the token, and throws when it is too old.
    /// When the version cannot be determined, it carries on (the clone itself then succeeds or fails).
    /// </summary>
    /// <param name="gitVersion">gitのバージョン。判定できない場合は null / The git version, or null when unknown.</param>
    internal static void EnsureGitSupportsToken(Version? gitVersion)
    {
        if (gitVersion == null || gitVersion >= MinimumGitVersionForToken) return;

        throw new NotSupportedException(
            $"Using GITHUB_PAT requires git {MinimumGitVersionForToken} or later, but git {gitVersion} was found. " +
            "Please update git, or clone the repository yourself and pass the local folder path instead.");
    }

    /// <summary>
    /// "git --version" の出力からバージョンを取り出します。
    /// "git version 2.39.2.windows.1" や "git version 2.30.1 (Apple Git-130)" のような形式にも対応します。
    /// Extracts the version from the output of "git --version".
    /// Also handles forms such as "git version 2.39.2.windows.1" and "git version 2.30.1 (Apple Git-130)".
    /// </summary>
    /// <param name="output">"git --version" の出力 / The output of "git --version".</param>
    /// <returns>バージョン。読み取れない場合は null / The version, or null when it cannot be read.</returns>
    internal static Version? ParseGitVersion(string output)
    {
        var match = System.Text.RegularExpressions.Regex.Match(output, @"git version (\d+)\.(\d+)(?:\.(\d+))?");
        if (!match.Success) return null;

        int major = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        int minor = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        int patch = match.Groups[3].Success ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : 0;
        return new Version(major, minor, patch);
    }

    /// <summary>
    /// インストールされている git のバージョンを取得します。取得できない場合は null を返します。
    /// git が見つからない場合も null を返し、その後のクローンで通常のエラーとして報告させます。
    /// Gets the version of the installed git, or null when it cannot be determined.
    /// A missing git also yields null, so that the clone that follows reports it as the usual error.
    /// </summary>
    /// <returns>gitのバージョン / The git version.</returns>
    private static Version? GetGitVersion()
    {
        try
        {
            var startInfo = new ProcessStartInfo("git")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("--version");

            return ParseGitVersion(RunGit(startInfo, TimeSpan.FromSeconds(30)));
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// URLに "/tree/" が含まれている場合、リポジトリURLとブランチ名に分割します。
    /// Splits the URL into the repository URL and the branch name when it contains "/tree/".
    /// </summary>
    /// <param name="repositoryUrl">リポジトリのURL / The repository URL.</param>
    /// <returns>リポジトリURLとブランチ名（指定が無い場合は空文字） / The repository URL and the branch name (empty when absent).</returns>
    private static (string CloneUrl, string BranchName) SplitBranch(string repositoryUrl)
    {
        const string treeIndicator = "/tree/";
        int treeIndex = repositoryUrl.IndexOf(treeIndicator, StringComparison.OrdinalIgnoreCase);
        if (treeIndex <= 0) return (repositoryUrl, string.Empty);

        return (repositoryUrl.Substring(0, treeIndex),
                repositoryUrl.Substring(treeIndex + treeIndicator.Length).TrimEnd('/'));
    }

    /// <summary>
    /// git clone の起動情報を作成します。
    /// トークンはURLにもコマンドライン引数にも含めず、環境変数経由の設定(GIT_CONFIG_*)で認証ヘッダーとして渡します。
    /// コマンドライン引数は同じマシンの他のユーザーからも見え、URLに含めるとクローン先の .git/config に保存されるためです。
    /// Creates the start info for git clone.
    /// The token goes neither into the URL nor into the command line; it is passed as an authorization header
    /// through configuration in environment variables (GIT_CONFIG_*). Command-line arguments are visible to
    /// other users on the same machine, and a URL with the token would be saved in the clone's .git/config.
    /// </summary>
    /// <param name="cloneUrl">リポジトリのURL / The repository URL.</param>
    /// <param name="branchName">ブランチ名。指定しない場合は空文字 / The branch name, or empty for the default branch.</param>
    /// <param name="destination">クローン先 / The clone destination.</param>
    /// <param name="token">GitHubのPersonal Access Token。使わない場合は null / The GitHub personal access token, or null.</param>
    /// <returns>起動情報 / The start info.</returns>
    internal static ProcessStartInfo CreateCloneStartInfo(string cloneUrl, string branchName, string destination, string? token)
    {
        // 引数インジェクション対策: ArgumentList を使い各引数を個別要素として渡す
        // Argument injection guard: use ArgumentList to pass each argument as a discrete element.
        var startInfo = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("clone");
        startInfo.ArgumentList.Add("--depth");
        startInfo.ArgumentList.Add("1");
        if (!string.IsNullOrEmpty(branchName))
        {
            // ブランチ指定がある場合は -b オプションを追加
            // Add -b option if a branch is specified.
            startInfo.ArgumentList.Add("-b");
            startInfo.ArgumentList.Add(branchName);
        }
        startInfo.ArgumentList.Add(cloneUrl);
        startInfo.ArgumentList.Add(destination);

        // 認証が必要なのに資格情報が無い場合、git は入力を待って止まってしまうため、対話的な入力を無効にする。
        // GCM_INTERACTIVE は Git Credential Manager がログイン画面を開くのを止める。
        // Without credentials for a repository that needs them, git would wait for input forever, so disable prompts.
        // GCM_INTERACTIVE stops Git Credential Manager from opening a sign-in window.
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        startInfo.Environment["GCM_INTERACTIVE"] = "never";

        if (!string.IsNullOrEmpty(token))
        {
            // GitHubはBasic認証のパスワードとしてトークンを受け付ける（ユーザー名は任意）。
            // ヘッダーは github.com 宛ての通信にだけ付くよう、URLを限定した設定にする。
            // GitHub accepts the token as the Basic authentication password (any user name works).
            // The setting is scoped by URL so that the header is only sent to github.com.
            string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{token}"));
            AddGitConfig(startInfo.Environment, $"http.{GitHubUrlPrefix}.extraheader", $"Authorization: Basic {credentials}");
        }

        return startInfo;
    }

    /// <summary>
    /// 環境変数(GIT_CONFIG_COUNT / GIT_CONFIG_KEY_n / GIT_CONFIG_VALUE_n)で git の設定を1件追加します。
    /// 利用者がすでにこの方法で設定を渡している場合は、その後ろに追加します。git 2.31 以降で有効です。
    /// Adds one git setting through environment variables (GIT_CONFIG_COUNT / GIT_CONFIG_KEY_n / GIT_CONFIG_VALUE_n).
    /// Settings the user already passes this way are kept, and the new one is appended. Requires git 2.31 or later.
    /// </summary>
    /// <param name="environment">プロセスの環境変数 / The process environment.</param>
    /// <param name="key">設定のキー / The setting key.</param>
    /// <param name="value">設定の値 / The setting value.</param>
    internal static void AddGitConfig(IDictionary<string, string?> environment, string key, string value)
    {
        int index = 0;
        if (environment.TryGetValue("GIT_CONFIG_COUNT", out string? existing)
            && int.TryParse(existing, NumberStyles.None, CultureInfo.InvariantCulture, out int existingCount))
        {
            index = existingCount;
        }

        environment[$"GIT_CONFIG_KEY_{index}"] = key;
        environment[$"GIT_CONFIG_VALUE_{index}"] = value;
        environment["GIT_CONFIG_COUNT"] = (index + 1).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// git を実行し、終了を待ちます。時間内に終わらない場合はプロセスを終了させて例外を投げます。
    /// 出力は終了を待つ前から非同期に読み取ります。先に終了を待つと、出力のバッファが一杯になった時点で
    /// git が書き込みを待って止まり、双方が待ち合ったままになるためです。
    /// Runs git and waits for it to exit. When it does not finish in time, the process is killed and an exception is thrown.
    /// The output is read asynchronously before waiting: waiting first would leave git blocked on a full
    /// output buffer while this side waits for it to exit.
    /// </summary>
    /// <param name="startInfo">起動情報 / The start info.</param>
    /// <param name="timeout">待つ時間の上限 / How long to wait.</param>
    /// <returns>標準出力の内容 / The standard output.</returns>
    internal static string RunGit(ProcessStartInfo startInfo, TimeSpan timeout)
    {
        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start git.");

        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(timeout))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // 終了処理の直前に自然終了した場合 / The process exited on its own just before the kill.
            }
            process.WaitForExit();
            throw new TimeoutException($"git did not finish within {timeout.TotalMinutes:0.##} minutes.");
        }

        // 時間指定の WaitForExit は出力の読み取り完了を待たないため、引数なしで改めて待つ
        // The timed WaitForExit does not wait for the output to be drained, so wait again without a timeout.
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(standardError.Result.Trim());
        }

        return standardOutput.Result;
    }
}
