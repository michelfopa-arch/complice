namespace Complice.Core.Storage;

public enum LogoCheck { Ok, Empty, TooLarge, WrongType }

/// <summary>
/// Rules for a business's logo (roadmap #33): a PNG or JPEG of at most 1 MB. As for proofs, the type comes from the
/// file's first bytes. No SVG: it can carry script, and the logo is shown on pages employees open without an account.
/// </summary>
public static class LogoFile
{
    public const long MaxBytes = 1024 * 1024;
    public const string Accept = ".png,.jpg,.jpeg,image/png,image/jpeg";
    public const string Folder = "logo";

    /// <param name="header">The first bytes of the file (8 are enough).</param>
    public static (LogoCheck Check, string? Extension, string? ContentType) Inspect(long length, ReadOnlySpan<byte> header)
    {
        if (length <= 0) return (LogoCheck.Empty, null, null);
        if (length > MaxBytes) return (LogoCheck.TooLarge, null, null);
        var (check, extension, contentType) = ProofFile.Inspect(length, header);
        return check == ProofCheck.Ok && contentType is "image/png" or "image/jpeg"
            ? (LogoCheck.Ok, extension, contentType)
            : (LogoCheck.WrongType, null, null);
    }

    /// <summary>The logo as a data: URL for an &lt;img&gt;, so pages need no public file link; null when there is none.</summary>
    public static async Task<string?> DataUrlAsync(IFileStore files, string? fileKey, string? contentType, CancellationToken cancellationToken = default)
    {
        var bytes = await BytesAsync(files, fileKey, cancellationToken);
        return bytes is null || contentType is null ? null : $"data:{contentType};base64,{Convert.ToBase64String(bytes)}";
    }

    /// <summary>The logo's bytes, for the binder PDF; null when there is none or the file is missing.</summary>
    public static async Task<byte[]?> BytesAsync(IFileStore files, string? fileKey, CancellationToken cancellationToken = default)
    {
        if (fileKey is null) return null;
        await using var stream = await files.OpenReadAsync(fileKey, cancellationToken);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return buffer.Length is > 0 and <= MaxBytes ? buffer.ToArray() : null;
    }
}
