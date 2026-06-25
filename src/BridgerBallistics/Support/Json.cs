using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BridgerBallistics.Support;

/// <summary>
/// An insertion-ordered JSON object node. Built by the model's <c>Encode()</c>
/// methods and serialized by <see cref="Json"/>.
/// </summary>
internal sealed class JsonObj : List<KeyValuePair<string, object?>>
{
    public void Add(string key, object? value) => Add(new KeyValuePair<string, object?>(key, value));
}

/// <summary>
/// A tiny, dependency-free JSON writer that produces the exact bytes Bridger
/// consumes. Serializes a tree of <see cref="JsonObj"/>, <c>List&lt;object?&gt;</c>,
/// string, bool, integer, double and null.
///
/// - Compact output preserves insertion order (Bridger parses by key, not order).
/// - Pretty output sorts keys at every level and indents two spaces, matching the
///   Swift/Kotlin SDK output.
/// - Numbers are canonical: an integral double becomes <c>0</c>, not <c>0.0</c>.
/// - Slashes are not escaped and non-ASCII is emitted as literal UTF-8.
/// </summary>
internal static class Json
{
    public static string Serialize(object? value, bool pretty)
    {
        var sb = new StringBuilder();
        Write(sb, value, pretty, 0);
        return sb.ToString();
    }

    private static void Write(StringBuilder sb, object? value, bool pretty, int indent)
    {
        switch (value)
        {
            case null: sb.Append("null"); break;
            case string s: WriteString(sb, s); break;
            case bool b: sb.Append(b ? "true" : "false"); break;
            case JsonObj obj: WriteObject(sb, obj, pretty, indent); break;
            case IEnumerable<object?> list: WriteArray(sb, list, pretty, indent); break;
            case double d: sb.Append(FormatDouble(d)); break;
            case float f: sb.Append(FormatDouble(f)); break;
            case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
            case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
            default: WriteString(sb, value.ToString() ?? ""); break;
        }
    }

    private static void WriteObject(StringBuilder sb, JsonObj obj, bool pretty, int indent)
    {
        if (obj.Count == 0) { sb.Append("{}"); return; }
        IEnumerable<KeyValuePair<string, object?>> entries =
            pretty ? obj.OrderBy(e => e.Key, System.StringComparer.Ordinal) : obj;
        sb.Append('{');
        var first = true;
        foreach (var e in entries)
        {
            if (!first) sb.Append(',');
            first = false;
            if (pretty) { sb.Append('\n'); sb.Append(' ', (indent + 1) * 2); }
            WriteString(sb, e.Key);
            sb.Append(pretty ? " : " : ":");
            Write(sb, e.Value, pretty, indent + 1);
        }
        if (pretty) { sb.Append('\n'); sb.Append(' ', indent * 2); }
        sb.Append('}');
    }

    private static void WriteArray(StringBuilder sb, IEnumerable<object?> list, bool pretty, int indent)
    {
        var items = list as IList<object?> ?? list.ToList();
        if (items.Count == 0) { sb.Append("[]"); return; }
        sb.Append('[');
        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0) sb.Append(',');
            if (pretty) { sb.Append('\n'); sb.Append(' ', (indent + 1) * 2); }
            Write(sb, items[i], pretty, indent + 1);
        }
        if (pretty) { sb.Append('\n'); sb.Append(' ', indent * 2); }
        sb.Append(']');
    }

    private static void WriteString(StringBuilder sb, string s)
    {
        sb.Append('"');
        foreach (var c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                default:
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
    }

    /// <summary>Canonical JSON number: integral doubles print without a decimal point.</summary>
    internal static string FormatDouble(double d)
    {
        if (double.IsNaN(d) || double.IsInfinity(d))
            throw new System.ArgumentException($"Non-finite number cannot be serialized to JSON: {d}");
        if (d == System.Math.Floor(d) && System.Math.Abs(d) < 1e15)
            return ((long)d).ToString(CultureInfo.InvariantCulture);
        return d.ToString("R", CultureInfo.InvariantCulture);
    }
}
