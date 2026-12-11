namespace Complice.Core.Storage;

public enum ProofCheck { Ok, Empty, TooLarge, WrongType }

/// <summary>
/// Rules for an uploaded proof (a training certificate, a photo of a poster): a PDF, PNG or JPEG of at most 5 MB. The type comes from the file's
/// first bytes, never from its name or the browser's claim, so a renamed file cannot pass as a PDF.
/// </summary>
public static class ProofFile
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const string Accept = ".pdf,.png,.jpg,.jpeg,application/pdf,image/png,image/jpeg";

    /// <param name="header">The first bytes of the file (8 are enough).</param>
    public static (ProofCheck Check, string? Extension, string? ContentType) Inspect(long length, ReadOnlySpan<byte> header)
    {
        if (length <= 0) return (ProofCheck.Empty, null, null);
        if (length > MaxBytes) return (ProofCheck.TooLarge, null, null);
        if (header.StartsWith("%PDF-"u8)) return (ProofCheck.Ok, ".pdf", "application/pdf");
        if (header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return (ProofCheck.Ok, ".png", "image/png");
        if (header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return (ProofCheck.Ok, ".jpg", "image/jpeg");
        return (ProofCheck.WrongType, null, null);
    }

    /// <summary>The name shown to the owner: no folders, no control characters, at most 200 characters.</summary>
    public static string DisplayName(string? uploadedName, string extension)
    {
        var name = Path.GetFileName((uploadedName ?? "").Replace('\\', '/').Split('/').Last());
        name = new string(name.Where(c => !char.IsControl(c) && c != '"').ToArray()).Trim();
        if (name.Length == 0) name = "file" + extension;
        return name.Length > 200 ? name[..(200 - extension.Length)] + extension : name;
    }

    /// <summary>Where the file is kept: under the business's private id, in <paramref name="folder"/> (training, posters), with a random name (AD-8).</summary>
    public static string NewKey(Guid tenantPublicId, string folder, string extension) =>
        $"tenants/{tenantPublicId:N}/{folder}/{Guid.NewGuid():N}{extension}";
}
