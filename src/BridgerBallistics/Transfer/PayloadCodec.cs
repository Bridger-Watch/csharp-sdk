using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace BridgerBallistics.Transfer;

/// <summary>
/// Produces the <c>data</c> query value in any of the four formats Bridger accepts.
/// The gzip and zip writers emit sizes in the local header (no streaming data
/// descriptor), which is exactly what the Bridger receiver requires. Uses only the
/// BCL (<c>System.IO.Compression</c>) — no third-party dependencies.
/// </summary>
internal static class PayloadCodec
{
    public static string Encode(byte[] jsonData, PayloadEncoding encoding, string zipEntryName = "bdata0.json") =>
        encoding switch
        {
            PayloadEncoding.RawJson => Encoding.UTF8.GetString(jsonData),
            PayloadEncoding.Base64Json => Convert.ToBase64String(jsonData),
            PayloadEncoding.GzipBase64 => Convert.ToBase64String(Gzip(jsonData)),
            PayloadEncoding.ZipBase64 => Convert.ToBase64String(Zip(jsonData, zipEntryName)),
            _ => Convert.ToBase64String(jsonData),
        };

    // ── gzip (Format 3) ────────────────────────────────────────────────────────

    public static byte[] Gzip(byte[] json)
    {
        var deflated = RawDeflate(json);
        using var ms = new MemoryStream();
        // Header: ID1 ID2 CM FLG MTIME(4) XFL OS(0xff = unknown)
        ms.Write(new byte[] { 0x1f, 0x8b, 0x08, 0x00, 0, 0, 0, 0, 0x00, 0xff }, 0, 10);
        ms.Write(deflated, 0, deflated.Length);
        WriteLe32(ms, Crc32(json));                       // CRC-32 of uncompressed data
        WriteLe32(ms, (uint)json.Length);                 // ISIZE (mod 2^32)
        return ms.ToArray();
    }

    // ── zip (Format 4, single entry, sizes in local header) ──────────────────────

    public static byte[] Zip(byte[] json, string entryName)
    {
        var name = Encoding.UTF8.GetBytes(entryName);
        var comp = RawDeflate(json);
        var crc = Crc32(json);
        using var ms = new MemoryStream();

        // Local file header
        ms.Write(new byte[] { 0x50, 0x4b, 0x03, 0x04 }, 0, 4);
        WriteLe16(ms, 20); WriteLe16(ms, 0); WriteLe16(ms, 8); WriteLe16(ms, 0); WriteLe16(ms, 0);
        WriteLe32(ms, crc); WriteLe32(ms, (uint)comp.Length); WriteLe32(ms, (uint)json.Length);
        WriteLe16(ms, name.Length); WriteLe16(ms, 0);
        ms.Write(name, 0, name.Length);
        ms.Write(comp, 0, comp.Length);

        // Central directory
        var cdOffset = ms.Length;
        ms.Write(new byte[] { 0x50, 0x4b, 0x01, 0x02 }, 0, 4);
        WriteLe16(ms, 20); WriteLe16(ms, 20); WriteLe16(ms, 0); WriteLe16(ms, 8); WriteLe16(ms, 0); WriteLe16(ms, 0);
        WriteLe32(ms, crc); WriteLe32(ms, (uint)comp.Length); WriteLe32(ms, (uint)json.Length);
        WriteLe16(ms, name.Length); WriteLe16(ms, 0); WriteLe16(ms, 0); WriteLe16(ms, 0); WriteLe16(ms, 0);
        WriteLe32(ms, 0); WriteLe32(ms, 0);
        ms.Write(name, 0, name.Length);
        var cdSize = ms.Length - cdOffset;

        // End of central directory
        ms.Write(new byte[] { 0x50, 0x4b, 0x05, 0x06 }, 0, 4);
        WriteLe16(ms, 0); WriteLe16(ms, 0); WriteLe16(ms, 1); WriteLe16(ms, 1);
        WriteLe32(ms, (uint)cdSize); WriteLe32(ms, (uint)cdOffset); WriteLe16(ms, 0);
        return ms.ToArray();
    }

    // ── DEFLATE ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Raw DEFLATE (RFC 1951) of <paramref name="src"/>. .NET's <see cref="DeflateStream"/>
    /// emits a raw stream (no zlib header/trailer) — exactly what gzip and zip wrap.
    /// </summary>
    public static byte[] RawDeflate(byte[] src)
    {
        if (src.Length == 0) return Array.Empty<byte>();
        using var ms = new MemoryStream();
        using (var ds = new DeflateStream(ms, CompressionLevel.Optimal, leaveOpen: true))
            ds.Write(src, 0, src.Length);
        return ms.ToArray();
    }

    // ── CRC-32 ───────────────────────────────────────────────────────────────────

    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            var c = i;
            for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
            table[i] = c;
        }
        return table;
    }

    public static uint Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc ^ 0xFFFFFFFFu;
    }

    // ── Little-endian helpers ────────────────────────────────────────────────────

    private static void WriteLe16(Stream s, int v)
    {
        s.WriteByte((byte)(v & 0xff));
        s.WriteByte((byte)((v >> 8) & 0xff));
    }

    private static void WriteLe32(Stream s, uint v)
    {
        s.WriteByte((byte)(v & 0xff));
        s.WriteByte((byte)((v >> 8) & 0xff));
        s.WriteByte((byte)((v >> 16) & 0xff));
        s.WriteByte((byte)((v >> 24) & 0xff));
    }
}
