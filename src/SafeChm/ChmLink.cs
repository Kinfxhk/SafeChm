using System.IO;

namespace SafeChm;

internal static class ChmLink
{
    private static readonly Uri Root = new("https://chm.local/");
    private const string MsIts = "ms-its:";
    private const string MsStore = "mk:@MSITStore:";

    internal static bool IsArchiveLink(string link) =>
        link.StartsWith(MsIts, StringComparison.OrdinalIgnoreCase) ||
        link.StartsWith(MsStore, StringComparison.OrdinalIgnoreCase);

    // Sitemap targets are URLs. Keep their escapes, query strings and anchors intact.
    internal static string? Resolve(string link, string? chmFile)
    {
        link = link.Trim().Replace('\\', '/');
        if (IsArchiveLink(link))
        {
            var prefix = link.StartsWith(MsIts, StringComparison.OrdinalIgnoreCase) ? MsIts : MsStore;
            var separator = link.IndexOf("::", prefix.Length, StringComparison.Ordinal);
            if (separator < 0) return null;
            var archive = Uri.UnescapeDataString(link[prefix.Length..separator]).Replace('\\', '/');
            if (archive.Length > 0 &&
                !string.Equals(Path.GetFileName(archive), Path.GetFileName(chmFile), StringComparison.OrdinalIgnoreCase))
                return null;
            link = link[(separator + 2)..];
        }

        if (link.Length == 0 || !Uri.TryCreate(Root, link, out var target) ||
            target.GetLeftPart(UriPartial.Authority) != Root.GetLeftPart(UriPartial.Authority))
            return null;
        return target.AbsoluteUri;
    }

    // Search results and fallback pages are actual filenames, including literal # and %.
    internal static string FromFile(string path) =>
        Root.AbsoluteUri + string.Join("/", path.Replace('\\', '/').Split('/').Select(Uri.EscapeDataString));
}
