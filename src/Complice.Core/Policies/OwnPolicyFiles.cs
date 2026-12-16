using System.Security.Cryptography;
using Complice.Core.Storage;

namespace Complice.Core.Policies;

/// <summary>
/// The PDFs of the business's own policies (roadmap #109) in its folder of the file store (AD-8):
/// "tenants/{business}/own-policies/{random}.pdf", saved byte-identical. A file is shown or served only when it still
/// has the fingerprint recorded at upload: a file changed in storage is never shown or signed.
/// </summary>
public sealed class OwnPolicyFiles(IFileStore files)
{
    /// <summary>Saves the PDF exactly as uploaded and returns its key.</summary>
    public async Task<string> SaveAsync(Guid tenantPublicId, byte[] content, CancellationToken cancellationToken = default)
    {
        var key = ProofFile.NewKey(tenantPublicId, OwnPolicies.FileFolder, ".pdf");
        await files.SaveAsync(key, new MemoryStream(content, writable: false), "application/pdf", cancellationToken);
        return key;
    }

    /// <summary>Removes the file of a draft (never the file of an adopted policy).</summary>
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) => files.DeleteAsync(key, cancellationToken);

    /// <summary>The bytes, checked against <paramref name="fileHash"/>; null when missing or changed.</summary>
    public async Task<byte[]?> ReadAsync(string fileKey, byte[] fileHash, CancellationToken cancellationToken = default)
    {
        await using var stream = await files.OpenReadAsync(fileKey, cancellationToken);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        return CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), fileHash) ? bytes : null;
    }

    public Task<byte[]?> ReadAsync(PolicyPdf pdf, CancellationToken cancellationToken = default) =>
        ReadAsync(pdf.FileKey, pdf.FileHash, cancellationToken);
}
