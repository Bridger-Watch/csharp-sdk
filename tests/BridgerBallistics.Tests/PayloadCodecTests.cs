using System;
using System.IO;
using System.IO.Compression;
using BridgerBallistics.Transfer;
using Xunit;

namespace BridgerBallistics.Tests;

public class PayloadCodecTests
{
    private readonly byte[] _json = TestSupport.SampleProfile().ToJson(false);

    [Fact]
    public void RawJsonIsTheJsonText()
    {
        var outValue = PayloadCodec.Encode(_json, PayloadEncoding.RawJson);
        Assert.Equal(System.Text.Encoding.UTF8.GetString(_json), outValue);
    }

    [Fact]
    public void Base64RoundTrips()
    {
        var outValue = PayloadCodec.Encode(_json, PayloadEncoding.Base64Json);
        Assert.Equal(_json, Convert.FromBase64String(outValue));
    }

    [Fact]
    public void GzipPayloadDecodesBackToTheJson()
    {
        var outValue = PayloadCodec.Encode(_json, PayloadEncoding.GzipBase64);
        var gz = Convert.FromBase64String(outValue);
        Assert.Equal(0x1f, gz[0]);
        Assert.Equal(0x8b, gz[1]);

        using var input = new MemoryStream(gz);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        Assert.Equal(_json, output.ToArray());
    }

    [Fact]
    public void ZipPayloadHasSizesInLocalHeaderAndDecodes()
    {
        var outValue = PayloadCodec.Encode(_json, PayloadEncoding.ZipBase64);
        var zipBytes = Convert.FromBase64String(outValue);
        Assert.Equal(0x50, zipBytes[0]); // PK
        Assert.Equal(0x4b, zipBytes[1]);

        // General-purpose flags are bytes 6-7 of the local header; bit 3 (data
        // descriptor) must be clear for the Bridger iOS receiver to accept it.
        var flags = zipBytes[6] | (zipBytes[7] << 8);
        Assert.Equal(0, flags & 0x08);

        using var input = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        var entry = Assert.Single(archive.Entries);
        using var entryStream = entry.Open();
        using var output = new MemoryStream();
        entryStream.CopyTo(output);
        Assert.Equal(_json, output.ToArray());
    }
}
