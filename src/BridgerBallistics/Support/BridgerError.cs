using System;
using System.Linq;
using BridgerBallistics.Validation;

namespace BridgerBallistics;

/// <summary>Base type for all errors thrown by <see cref="Bridger"/>.</summary>
public abstract class BridgerException : Exception
{
    protected BridgerException(string message) : base(message) { }
}

/// <summary>
/// Pre-flight validation found one or more blocking errors. <see cref="Result"/>
/// lists every issue (errors and warnings).
/// </summary>
public sealed class ValidationFailedException : BridgerException
{
    public ValidationResult Result { get; }

    public ValidationFailedException(ValidationResult result)
        : base("The ballistic profile failed validation:\n" +
               string.Join("\n", result.Errors.Select(e => "• " + e.Message)))
    {
        Result = result;
    }
}

/// <summary>
/// The generated <c>bridgerwatch://</c> URL exceeded the configured length limit.
/// For payloads this large, use the share-file path instead.
/// </summary>
public sealed class PayloadTooLargeException : BridgerException
{
    public int UrlLength { get; }
    public int Limit { get; }

    public PayloadTooLargeException(int urlLength, int limit)
        : base($"The import URL is {urlLength} characters, which exceeds the limit of {limit}. " +
               "Use the share-file path (Bridger.PrepareShareFile) for payloads this large.")
    {
        UrlLength = urlLength;
        Limit = limit;
    }
}

/// <summary>The profile could not be turned into the requested wire bytes.</summary>
public sealed class EncodingFailedException : BridgerException
{
    public EncodingFailedException(string reason)
        : base("Failed to encode the ballistic profile: " + reason) { }
}

/// <summary>Writing the profile to disk failed (share file / file export).</summary>
public sealed class FileWriteFailedException : BridgerException
{
    public FileWriteFailedException(string reason)
        : base("Could not write the ballistic profile to disk: " + reason) { }
}
