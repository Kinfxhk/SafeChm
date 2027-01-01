using System.IO;
using System.Security.Cryptography;
using SevenZipExtractor;

namespace SafeChm;

public static class ChmCache
{
    public static string Root =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SafeChm");
    public static string CacheRoot => Path.Combine(Root, "cache");
    public static string WebView2Data => Path.Combine(Root, "webview2");

    public static string DirFor(string chmPath)
    {
        using var stream = File.OpenRead(chmPath);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        return Path.Combine(CacheRoot, hash);
    }

    // Extract the CHM into cache/<sha256>, reusing an existing extraction.
    public static string Extract(string chmPath) =>
        GetOrExtract(DirFor(chmPath), root =>
        {
            using var archive = new ArchiveFile(chmPath);
            archive.Extract(entry => SafeTarget(root, entry.FileName));
        });

    internal static string GetOrExtract(string dir, Action<string> extract)
    {
        if (Directory.Exists(dir)) return dir;
        var tmp = Path.Combine(Path.GetDirectoryName(dir)!, $"{Guid.NewGuid():N}.tmp");
        Directory.CreateDirectory(tmp);
        try
        {
            extract(Path.GetFullPath(tmp) + Path.DirectorySeparatorChar);
            try { Directory.Move(tmp, dir); }
            catch (IOException) when (Directory.Exists(dir)) { } // Another viewer finished first.
            return dir;
        }
        finally
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    // CHM is untrusted input: refuse entries that would land outside the cache dir (zip-slip).
    public static string? SafeTarget(string root, string entryName)
    {
        if (string.IsNullOrEmpty(entryName) || Path.IsPathRooted(entryName)) return null;
        var full = Path.GetFullPath(Path.Combine(root, entryName));
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    public static void Cleanup(int maxAgeDays = 7)
    {
        try
        {
            if (!Directory.Exists(CacheRoot)) return;
            var cutoff = DateTime.Now.AddDays(-maxAgeDays);
            foreach (var d in Directory.EnumerateDirectories(CacheRoot))
            {
                try { if (Directory.GetLastWriteTime(d) < cutoff) Directory.Delete(d, true); }
                catch { }
            }
        }
        catch { }
    }
}
