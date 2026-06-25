using System.Collections.Generic;
using System.Text;

namespace BridgerBallistics.Transfer;

/// <summary>
/// Builds the <c>bridgerwatch://import-ballistics?slot=&amp;filename=&amp;data=</c> URL.
/// Every query value is percent-escaped down to the RFC 3986 <i>unreserved</i> set so
/// a base64 payload's <c>+</c>, <c>/</c>, <c>=</c> survive both percent- and
/// form-decoding intact (they become <c>%2B</c>, <c>%2F</c>, <c>%3D</c>).
/// </summary>
internal static class ImportUrlBuilder
{
    public const string Scheme = "bridgerwatch";
    public const string Host = "import-ballistics";

    /// <summary>The conventional file name for a pinned slot, or null for Auto.</summary>
    public static string? DefaultFilename(BridgerSlot slot)
    {
        var idx = slot.Index();
        return idx.HasValue ? $"bdata{idx.Value}.json" : null;
    }

    public static string Url(string dataValue, BridgerSlot slot, string? filename)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        var idx = slot.Index();
        if (idx.HasValue) pairs.Add(new KeyValuePair<string, string>("slot", idx.Value.ToString()));
        if (filename is not null) pairs.Add(new KeyValuePair<string, string>("filename", filename));
        pairs.Add(new KeyValuePair<string, string>("data", dataValue));

        var sb = new StringBuilder();
        sb.Append(Scheme).Append("://").Append(Host).Append('?');
        for (var i = 0; i < pairs.Count; i++)
        {
            if (i > 0) sb.Append('&');
            sb.Append(Escape(pairs[i].Key)).Append('=').Append(Escape(pairs[i].Value));
        }
        return sb.ToString();
    }

    /// <summary>Percent-encode every UTF-8 byte not in the RFC 3986 unreserved set (uppercase hex).</summary>
    public static string Escape(string value)
    {
        var sb = new StringBuilder();
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            var c = (char)b;
            var unreserved = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')
                             || c == '-' || c == '.' || c == '_' || c == '~';
            if (unreserved) sb.Append(c);
            else sb.Append('%').Append(b.ToString("X2"));
        }
        return sb.ToString();
    }
}
