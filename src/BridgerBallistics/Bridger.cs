using System;
using System.IO;
using System.Linq;
using BridgerBallistics.Model;
using BridgerBallistics.Transfer;
using BridgerBallistics.Validation;

namespace BridgerBallistics;

/// <summary>
/// The single entry point for preparing a ballistic profile for the Bridger app
/// (iOS or Android), which forwards it to the Bridger Watch.
///
/// This SDK is platform-agnostic (net8.0) so it works under .NET MAUI and
/// Xamarin. It produces the exact wire bytes and the import URL / share file;
/// the one platform call that actually launches Bridger or opens the share sheet
/// is left to your app (see the README and Examples):
/// <list type="bullet">
/// <item><b>Deep link (Path 1):</b> <c>await Launcher.OpenAsync(Bridger.ImportUrl(profile))</c></item>
/// <item><b>Share sheet (Path 2):</b> <c>Share.RequestAsync(new ShareFileRequest { File = new ShareFile(Bridger.PrepareShareFile(profile)) })</c></item>
/// <item><b>File export (Path 3):</b> <c>Bridger.ExportFile(profile, dir)</c></item>
/// </list>
/// </summary>
public static class Bridger
{
    /// <summary>The SDK version.</summary>
    public const string Version = "1.0.0";

    /// <summary>Default soft cap on the generated URL length. Over it, throws <see cref="PayloadTooLargeException"/>.</summary>
    public const int DefaultMaxUrlLength = 100_000;

    // ── JSON ─────────────────────────────────────────────────────────────────────

    /// <summary>Serializes a profile to the exact JSON bytes Bridger consumes.</summary>
    public static byte[] MakeJson(BallisticProfile profile, bool pretty = false) => profile.ToJson(pretty);

    /// <summary>Decodes Bridger profile JSON back into a <see cref="BallisticProfile"/>.</summary>
    public static BallisticProfile MakeProfile(byte[] json) => BallisticProfile.FromJson(json);

    // ── Validation ───────────────────────────────────────────────────────────────

    /// <summary>Validates a profile against the rules Bridger applies on import.</summary>
    public static ValidationResult Validate(BallisticProfile profile) => ProfileValidator.Validate(profile);

    /// <summary>Validates raw profile JSON the way Bridger does on import.</summary>
    public static ValidationResult Validate(byte[] json) => ProfileValidator.Validate(json);

    // ── Path 1: build the import URL ──────────────────────────────────────────────

    /// <summary>Builds the <c>bridgerwatch://import-ballistics</c> URL for a profile.</summary>
    public static string ImportUrl(
        BallisticProfile profile,
        BridgerSlot slot = BridgerSlot.Auto,
        PayloadEncoding encoding = PayloadEncoding.Base64Json,
        string? filename = null,
        bool validate = true,
        int maxUrlLength = DefaultMaxUrlLength)
    {
        if (validate)
        {
            var result = ProfileValidator.Validate(profile);
            if (!result.IsValid) throw new ValidationFailedException(result);
        }
        return BuildImportUrl(profile.ToJson(false), slot, encoding, filename, maxUrlLength);
    }

    /// <summary>Builds the import URL from JSON bytes you already have (used verbatim).</summary>
    public static string ImportUrl(
        byte[] json,
        BridgerSlot slot = BridgerSlot.Auto,
        PayloadEncoding encoding = PayloadEncoding.Base64Json,
        string? filename = null,
        bool validate = true,
        int maxUrlLength = DefaultMaxUrlLength)
    {
        if (validate)
        {
            var result = ProfileValidator.Validate(json);
            if (!result.IsValid) throw new ValidationFailedException(result);
        }
        return BuildImportUrl(json, slot, encoding, filename, maxUrlLength);
    }

    private static string BuildImportUrl(byte[] jsonData, BridgerSlot slot, PayloadEncoding encoding,
        string? filename, int maxUrlLength)
    {
        var resolvedFilename = filename ?? ImportUrlBuilder.DefaultFilename(slot);
        var zipName = resolvedFilename ?? "bdata0.json";
        var dataValue = PayloadCodec.Encode(jsonData, encoding, zipName);
        var url = ImportUrlBuilder.Url(dataValue, slot, resolvedFilename);
        if (url.Length > maxUrlLength) throw new PayloadTooLargeException(url.Length, maxUrlLength);
        return url;
    }

    // ── Path 2: prepare a shareable file ──────────────────────────────────────────

    /// <summary>
    /// Writes the profile to a temporary <c>.json</c> file (in the OS temp dir) for the
    /// share sheet, and returns its path. Pass it to your platform's share API.
    /// </summary>
    public static string PrepareShareFile(BallisticProfile profile, string? filename = null, bool validate = true)
    {
        if (validate)
        {
            var result = ProfileValidator.Validate(profile);
            if (!result.IsValid) throw new ValidationFailedException(result);
        }
        var dir = Path.Combine(Path.GetTempPath(), "BridgerBallistics");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, SanitizedFilename(filename ?? profile.ChartId));
        WriteBytes(path, profile.ToJson(true));
        return path;
    }

    // ── Path 3: write a file ──────────────────────────────────────────────────────

    /// <summary>Writes a profile as pretty-printed <c>.json</c> into <paramref name="directory"/>.</summary>
    public static string ExportFile(BallisticProfile profile, string directory, string? filename = null, bool validate = true)
    {
        if (validate)
        {
            var result = ProfileValidator.Validate(profile);
            if (!result.IsValid) throw new ValidationFailedException(result);
        }
        return ExportFile(profile.ToJson(true), directory, SanitizedFilename(filename ?? profile.ChartId), validate: false);
    }

    /// <summary>Writes JSON bytes you already have as <c>.json</c> into <paramref name="directory"/>.</summary>
    public static string ExportFile(byte[] json, string directory, string filename, bool validate = true)
    {
        if (validate)
        {
            var result = ProfileValidator.Validate(json);
            if (!result.IsValid) throw new ValidationFailedException(result);
        }
        var path = Path.Combine(directory, SanitizedFilename(filename));
        WriteBytes(path, json);
        return path;
    }

    // ── File helpers ──────────────────────────────────────────────────────────────

    internal static string SanitizedFilename(string? proposed)
    {
        const string fallback = "ballistic_profile.json";
        var trimmed = (proposed ?? "").Trim();
        if (trimmed.Length == 0) return fallback;
        const string illegal = "/\\:?%*|\"<>";
        var name = new string(trimmed.Where(c => illegal.IndexOf(c) < 0).ToArray()).Trim();
        if (name.Length == 0) return fallback;
        if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) name += ".json";
        return name;
    }

    private static void WriteBytes(string path, byte[] data)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, data);
        }
        catch (Exception e)
        {
            throw new FileWriteFailedException(e.Message);
        }
    }
}
