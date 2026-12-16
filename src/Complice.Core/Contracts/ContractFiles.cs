using System.Security.Cryptography;
using Complice.Core.Proof;
using Complice.Core.Storage;

namespace Complice.Core.Contracts;

/// <summary>
/// The files of a contract (roadmap #102) in the business's folder of the file store (AD-8): the original as uploaded,
/// each mark drawn (PNG), and the signed copy built once every party signed. Keys are relative and random:
/// "tenants/{business}/contracts/{random}.pdf".
/// </summary>
public sealed class ContractFiles(IFileStore files, ContractData contracts)
{
    public const string Folder = "contracts";

    /// <summary>Saves the original exactly as uploaded and returns its key.</summary>
    public async Task<string> SaveOriginalAsync(Guid tenantPublicId, byte[] content, CancellationToken cancellationToken = default)
    {
        var key = ProofFile.NewKey(tenantPublicId, Folder, ".pdf");
        await files.SaveAsync(key, new MemoryStream(content, writable: false), "application/pdf", cancellationToken);
        return key;
    }

    /// <summary>A mark as recorded: a drawn PNG is saved next to the contract's original; typed initials or a typed
    /// signature need no file.</summary>
    public async Task<SavedMark> SaveMarkAsync(string originalKey, CheckedMark mark, CancellationToken cancellationToken = default)
    {
        if (mark.Png is not { } png) return new SavedMark(mark.Method, null, mark.Text, mark.Hash);
        var key = $"{FolderOf(originalKey)}/marks/{Guid.NewGuid():N}.png";
        await files.SaveAsync(key, new MemoryStream(png, writable: false), "image/png", cancellationToken);
        return new SavedMark(mark.Method, key, mark.Text, mark.Hash);
    }

    /// <summary>Removes a file saved for an upload that was then refused (never a recorded one).</summary>
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default) => files.DeleteAsync(key, cancellationToken);

    /// <summary>The bytes of a stored file, or null when it is missing.</summary>
    public async Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default)
    {
        await using var stream = await files.OpenReadAsync(key, cancellationToken);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    /// <summary>
    /// The original, checked against the fingerprint recorded at upload: a file changed in storage is never shown or
    /// signed. Null when missing or changed.
    /// </summary>
    public async Task<byte[]?> OriginalAsync(string fileKey, byte[] fileHash, CancellationToken cancellationToken = default)
    {
        var bytes = await ReadAsync(fileKey, cancellationToken);
        return bytes is not null && CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), fileHash) ? bytes : null;
    }

    /// <summary>
    /// The copy as it stands: the original with the initials made so far and the signature page. Once every party signed,
    /// the copy kept at completion is returned as it is (its fingerprint is in the journal). Null when the original is
    /// missing or changed.
    /// </summary>
    public async Task<byte[]?> CopyAsync(ContractCopy copy, ProofWords t, string culture, CancellationToken cancellationToken = default)
    {
        if (copy.Head.SignedFileKey is { } kept && await ReadAsync(kept, cancellationToken) is { } stored
            && copy.Head.SignedFileHash is { } hash && CryptographicOperations.FixedTimeEquals(SHA256.HashData(stored), hash))
            return stored;
        var original = await OriginalAsync(copy.Head.FileKey, copy.Head.FileHash, cancellationToken);
        if (original is null) return null;
        return SignedCopy.Build(original, await ContentAsync(copy, t, culture, cancellationToken), t);
    }

    /// <summary>
    /// After the last party signed: builds the signed copy, keeps it, records its fingerprint in the journal. Returns
    /// the copy's bytes, or null when it was already kept by another request or the original is missing.
    /// </summary>
    public async Task<byte[]?> CompleteAsync(int tenantId, ContractCopy copy, ProofWords t, string culture, int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (copy.Status != CopyStatus.Signed || copy.Head.CompletedUtc is not null) return null;
        var original = await OriginalAsync(copy.Head.FileKey, copy.Head.FileHash, cancellationToken);
        if (original is null) return null;
        var bytes = SignedCopy.Build(original, await ContentAsync(copy, t, culture, cancellationToken), t);
        var key = $"{FolderOf(copy.Head.FileKey)}/signed/{Guid.NewGuid():N}.pdf";
        await files.SaveAsync(key, new MemoryStream(bytes, writable: false), "application/pdf", cancellationToken);
        if (await contracts.CompleteAsync(tenantId, copy.Head.ContractSignerId, key, SHA256.HashData(bytes), actorUserId, cancellationToken))
            return bytes;
        await files.DeleteAsync(key, cancellationToken);   // kept by another request first
        return null;
    }

    /// <summary>The words and marks the signed copy prints, in <paramref name="culture"/>.</summary>
    public async Task<CopyContent> ContentAsync(ContractCopy copy, ProofWords t, string culture, CancellationToken cancellationToken = default)
    {
        var parties = new List<CopyParty>();
        foreach (var party in new[] { Party.Employee, Party.Employer })
        {
            var initials = new List<PageInitial>();
            var pngs = new Dictionary<string, byte[]?>();
            foreach (var mark in copy.MarksOf(party))
            {
                byte[]? png = null;
                if (mark.MarkFileKey is { } key)
                {
                    if (!pngs.TryGetValue(key, out png)) pngs[key] = png = await ReadAsync(key, cancellationToken);
                }
                initials.Add(new PageInitial(mark.PageNumber, mark.InitialledUtc, mark.Method, png, mark.InitialsText ?? (png is null ? "—" : null)));
            }
            var signature = copy.SignatureOf(party);
            var signaturePng = signature?.MarkFileKey is { } signatureKey ? await ReadAsync(signatureKey, cancellationToken) : null;
            parties.Add(new CopyParty(
                party,
                signature?.TypedName ?? "",
                signature?.SignedUtc,
                signature?.Method,
                signaturePng,
                initials,
                signature is null ? null : How(signature, t, culture),
                signature is { JournalSeq: { } seq, JournalEntryHash: { } entry } ? t("ProofJournalValue", seq, ProofText.Hex(entry)) : null));
        }
        return new CopyContent(copy.Head.LegalName, copy.Head.Title, copy.Head.FileName, copy.Head.PageCount, copy.Head.FileHash,
            parties, culture, DateTime.UtcNow);
    }

    /// <summary>How a party signed, in words: the person's link (emailed or shown), or the employer's account.</summary>
    private static string? How(ContractPartySignature s, ProofWords t, string culture) => s.Party == Party.Employer
        ? t("ContractCertSignedInAs", s.UserName ?? (s.UserEmail is { } email ? ProofWording.MaskEmail(email) : "—"))
        : ProofWording.LinkText(t, s.LinkChannel, s.LinkSentTo, s.LinkCreatedUtc, null, mask: true, culture);

    /// <summary>"tenants/{business}/contracts": the folder of a contract's original.</summary>
    public static string FolderOf(string originalKey)
    {
        var slash = originalKey.LastIndexOf('/');
        return slash > 0 ? originalKey[..slash] : Folder;
    }
}
