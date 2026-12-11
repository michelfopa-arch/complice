namespace Complice.Core.Training;

public enum CertificateCheck { Ok, Empty, TooLarge, WrongType }

/// <summary>
/// Rules for an uploaded certificate: a PDF, PNG or JPEG of at most 5 MB. The type comes from the file's
/// first bytes, never from its name or the browser's claim, so a renamed file cannot pass as a PDF.
/// </summary>
public static class CertificateFile
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const string Accept = ".pdf,.png,.jpg,.jpeg,application/pdf,image/png,image/jpeg";

    /// <param name="header">The first bytes of the file (8 are enough).</param>
    public static (CertificateCheck Check, string? Extension, string? ContentType) Inspect(long length, ReadOnlySpan<byte> header)
    {
        if (length <= 0) return (CertificateCheck.Empty, null, null);
        if (length > MaxBytes) return (CertificateCheck.TooLarge, null, null);
        if (header.StartsWith("%PDF-"u8)) return (CertificateCheck.Ok, ".pdf", "application/pdf");
        if (header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return (CertificateCheck.Ok, ".png", "image/png");
        if (header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return (CertificateCheck.Ok, ".jpg", "image/jpeg");
        return (CertificateCheck.WrongType, null, null);
    }

    /// <summary>The name shown to the owner: no folders, no control characters, at most 200 characters.</summary>
    public static string DisplayName(string? uploadedName, string extension)
    {
        var name = Path.GetFileName((uploadedName ?? "").Replace('\\', '/').Split('/').Last());
        name = new string(name.Where(c => !char.IsControl(c) && c != '"').ToArray()).Trim();
        if (name.Length == 0) name = "certificate" + extension;
        return name.Length > 200 ? name[..(200 - extension.Length)] + extension : name;
    }

    /// <summary>Where the file is kept: under the business's private id, with a random name (AD-8).</summary>
    public static string NewKey(Guid tenantPublicId, string extension) =>
        $"tenants/{tenantPublicId:N}/training/{Guid.NewGuid():N}{extension}";
}
