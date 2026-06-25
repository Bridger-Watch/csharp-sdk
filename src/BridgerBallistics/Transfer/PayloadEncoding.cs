namespace BridgerBallistics.Transfer;

/// <summary>
/// How the profile bytes are encoded into the <c>data</c> query value of the
/// <c>bridgerwatch://import-ballistics</c> URL. Bridger accepts all four and
/// auto-detects which one was used (by content + magic bytes).
/// </summary>
public enum PayloadEncoding
{
    /// <summary>Format 1 — the raw JSON text.</summary>
    RawJson,

    /// <summary>Format 2 — base64 of the JSON. Recommended.</summary>
    Base64Json,

    /// <summary>Format 3 — base64 of a gzip archive of the JSON. Smaller URL.</summary>
    GzipBase64,

    /// <summary>Format 4 — base64 of a single-entry zip archive of the JSON. Smaller URL.</summary>
    ZipBase64,
}
