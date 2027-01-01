using System.Text;
using System.Text.RegularExpressions;

namespace SafeChm;

public static class EncodingDetector
{
    static EncodingDetector()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    // Detect charset from <meta charset>, else strict UTF-8, then Big5 (950), then GBK (936).
    public static Encoding Detect(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble)) return Encoding.UTF8;

        var head = Encoding.Latin1.GetString(bytes, 0, Math.Min(bytes.Length, 4096));
        var m = Regex.Match(head, @"<meta\s+[^>]*?\bcharset\s*=\s*[""']?\s*([A-Za-z0-9_-]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (m.Success)
        {
            try { return Encoding.GetEncoding(m.Groups[1].Value); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { }
        }

        try
        {
            new UTF8Encoding(false, true).GetCharCount(bytes);
            return new UTF8Encoding(false);
        }
        catch (DecoderFallbackException) { }

        try
        {
            // The provider supports Big5 even when the input is not valid Big5.
            var big5 = Encoding.GetEncoding(950, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            big5.GetCharCount(bytes);
            return big5;
        }
        catch (DecoderFallbackException) { }
        return Encoding.GetEncoding(936); // GBK
    }
}
