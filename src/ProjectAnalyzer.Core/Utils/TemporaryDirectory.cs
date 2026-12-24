using System;
using System.IO;

namespace ProjectAnalyzer.Core.Utils;

/// <summary>
/// GitHubリポジトリのクローンに使う一時フォルダの後始末を行うクラスです。
/// Cleans up the temporary folders used to clone GitHub repositories.
/// </summary>
internal static class TemporaryDirectory
{
    /// <summary>
    /// 指定されたフォルダを、読み取り専用属性を外したうえで中身ごと削除します。
    /// Gitのオブジェクトファイルは読み取り専用で作られ、Windowsではそのままでは削除できないためです。
    /// Deletes the specified folder and its contents after clearing read-only attributes.
    /// Git creates its object files as read-only, which Windows refuses to delete as they are.
    /// </summary>
    /// <param name="path">削除するフォルダ / The folder to delete.</param>
    internal static void Delete(string path)
    {
        if (!Directory.Exists(path)) return;

        RemoveReadOnlyAttributes(new DirectoryInfo(path));
        Directory.Delete(path, true);
    }

    /// <summary>
    /// 指定されたフォルダを削除します。失敗した場合は例外を投げず、警告を表示します。
    /// 別の例外を処理している途中で呼ばれるため、元の例外を後始末の失敗で上書きしないようにしています。
    /// Deletes the specified folder, printing a warning instead of throwing when it fails.
    /// It is called while another exception is being handled, so a failed cleanup must not replace that exception.
    /// </summary>
    /// <param name="path">削除するフォルダ / The folder to delete.</param>
    internal static void TryDelete(string path)
    {
        try
        {
            Delete(path);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Failed to clean up temporary directory: {ex.Message}");
        }
    }

    /// <summary>
    /// 指定されたディレクトリ内のすべてのファイルの読み取り専用属性を削除します。
    /// シンボリックリンクは辿りません。SearchOption.AllDirectories はディレクトリのリンクも辿るため、
    /// リンクを含む一時フォルダを後始末すると、フォルダ外のファイルの属性まで変更してしまうためです。
    /// Removes read-only attributes from all files in the specified directory.
    /// Symbolic links are not followed: SearchOption.AllDirectories walks into directory links, so
    /// cleaning up a temporary folder containing one would alter files outside that folder.
    /// </summary>
    /// <param name="directory">処理対象のディレクトリ / The directory to process.</param>
    private static void RemoveReadOnlyAttributes(DirectoryInfo directory)
    {
        foreach (var file in directory.GetFiles())
        {
            if (SymbolicLinkDetector.IsSymbolicLink(file)) continue;

            file.Attributes &= ~FileAttributes.ReadOnly;
        }

        foreach (var subDirectory in directory.GetDirectories())
        {
            if (SymbolicLinkDetector.IsSymbolicLink(subDirectory)) continue;

            RemoveReadOnlyAttributes(subDirectory);
        }
    }
}
