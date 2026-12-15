using Complice.Core.Storage;

namespace Complice.Web.Storage;

/// <summary>A proof file the owner uploaded and that passed <see cref="ProofFile"/>'s checks. <paramref name="Sha256"/>: the
/// fingerprint of its bytes as uploaded (roadmap #93), kept with a paper signature so a swapped file shows.</summary>
public sealed record CheckedUpload(IFormFile File, string Extension, string ContentType, byte[] Sha256);

/// <summary>Checks and saves an uploaded proof (training certificate, poster photo) the same way everywhere.</summary>
public static class ProofUpload
{
    /// <summary>
    /// Null with no error when nothing was uploaded. When the file is refused, returns null and the reason as
    /// the text key to show (<c>CertificateTooLarge</c> or <c>CertificateWrongType</c>).
    /// </summary>
    public static async Task<(CheckedUpload? Upload, string? ErrorKey)> CheckAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is not { Length: > 0 }) return (null, null);
        var header = new byte[8];
        await using (var peek = file.OpenReadStream())
            await peek.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        var (check, extension, contentType) = ProofFile.Inspect(file.Length, header);
        return check switch
        {
            ProofCheck.Ok => (new CheckedUpload(file, extension!, contentType!, await Sha256Async(file, cancellationToken)), null),
            ProofCheck.TooLarge => (null, "CertificateTooLarge"),
            _ => (null, "CertificateWrongType"),
        };
    }

    private static async Task<byte[]> Sha256Async(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return await System.Security.Cryptography.SHA256.HashDataAsync(content, cancellationToken);
    }

    /// <summary>Saves the file under the business's folder and returns its key, the name to show and its type.</summary>
    public static async Task<(string Key, string Name, string ContentType)> SaveAsync(
        CheckedUpload upload, IFileStore files, Guid tenantPublicId, string folder, CancellationToken cancellationToken)
    {
        var key = ProofFile.NewKey(tenantPublicId, folder, upload.Extension);
        await using (var content = upload.File.OpenReadStream())
            await files.SaveAsync(key, content, upload.ContentType, cancellationToken);
        return (key, ProofFile.DisplayName(upload.File.FileName, upload.Extension), upload.ContentType);
    }
}
