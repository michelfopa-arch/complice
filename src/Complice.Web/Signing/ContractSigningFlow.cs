using System.Security.Cryptography;
using System.Text;
using Complice.Core.Contracts;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>A mark posted by the signing page: drawn (PNG and strokes from signature_pad) or typed.</summary>
public sealed record MarkInput(string? Method, string? DataUrl, string? Strokes, string? Text)
{
    public bool IsTyped => Method == MarkMethod.Typed;
}

/// <summary>What the signing page shows for one party (roadmap #102): the person through their link, or the employer
/// countersigning from the app. The same partial renders both.</summary>
public sealed record ContractSigningView(
    ContractCopy Copy, string Party, string Culture, string FileUrl, string InitialUrl, string SignAction, string? CopyUrl,
    string SignerName)
{
    public IReadOnlySet<int> Initialled => Copy.MarksOf(Party).Select(m => m.PageNumber).ToHashSet();
    public bool AllInitialled => Initialled.Count >= Copy.Head.PageCount;
    public string DocumentHash => Convert.ToHexString(Copy.Head.FileHash);
    /// <summary>Set after a refused try: the message and the part of the form to show it in ("signature", "confirm", "name", "pages").</summary>
    public string? Error { get; init; }
    public string? ErrorOn { get; init; }
    public string? TypedName { get; init; }
    public string Method { get; init; } = MarkMethod.Drawn;
}

/// <summary>
/// Initialling a page and signing (roadmap #102), for the person's link page and the employer's countersignature: checks
/// the drawing or the typed mark, keeps the drawing as a PNG in the business's storage (with its SHA-256), records it,
/// and once the employer signed, completes the copy (signed copy kept and emailed to the two parties).
/// </summary>
public sealed class ContractSigningFlow(ContractData contracts, ContractFiles files, ContractCompletion completion, IStringLocalizer<SharedResource> t)
{
    /// <summary>The mark checked; for a typed signature, the typed name is the mark.</summary>
    public static (MarkStatus Status, CheckedMark? Mark) Check(MarkInput input, bool initials, string? typedName = null)
    {
        if (input.IsTyped)
        {
            if (initials) return SignatureMark.CheckTypedInitials(input.Text);
            var name = (typedName ?? "").Trim();
            return name.Length == 0 ? (MarkStatus.Empty, null)
                : (MarkStatus.Ok, new CheckedMark(MarkMethod.Typed, null, name, SHA256.HashData(Encoding.UTF8.GetBytes(name))));
        }
        return SignatureMark.CheckDrawn(input.DataUrl, input.Strokes, initials);
    }

    /// <summary>"ContractMark_Empty_initials", "ContractMark_TooSmall_signature"...: the message for a refused mark.</summary>
    public static string MarkMessageKey(MarkStatus status, bool initials, bool typed) =>
        typed && initials ? "ContractMark_TypedInitials" : $"ContractMark_{status}_{(initials ? "initials" : "signature")}";

    /// <summary>Saves a drawn mark (or reuses the file of the same drawing this party already made); typed marks have no file.</summary>
    public async Task<SavedMark> SaveAsync(ContractCopy copy, string party, CheckedMark mark, CancellationToken cancellationToken)
    {
        if (mark.Png is null) return new SavedMark(mark.Method, null, mark.Text, mark.Hash);
        var same = copy.MarksOf(party).FirstOrDefault(m => m.MarkFileKey is not null && m.MarkHash.AsSpan().SequenceEqual(mark.Hash));
        return same is not null
            ? new SavedMark(mark.Method, same.MarkFileKey, null, mark.Hash)
            : await files.SaveMarkAsync(copy.Head.FileKey, mark, cancellationToken);
    }

    /// <summary>A party initials one page. Returns the error message, or null and the time recorded.</summary>
    public async Task<(string? Error, DateTime? InitialledUtc)> InitialAsync(
        int tenantId, ContractCopy copy, string party, int? employeeId, int? userId, int page, MarkInput input, int? tokenId,
        CancellationToken cancellationToken)
    {
        if (copy.Turn != party) return (t["ContractResult_NotYourTurn"], null);
        if (page < 1 || page > copy.Head.PageCount) return (t["ContractResult_PageInvalid"], null);
        var (status, mark) = Check(input, initials: true);
        if (status != MarkStatus.Ok || mark is null) return (t[MarkMessageKey(status, true, input.IsTyped)], null);
        var saved = await SaveAsync(copy, party, mark, cancellationToken);
        var (result, utc) = await contracts.InitialAsync(tenantId, copy.Head.ContractSignerId, party, employeeId, userId, page, saved, tokenId, cancellationToken);
        return result == ContractResult.Ok ? (null, utc) : (t["ContractResult_" + result], null);
    }

    /// <summary>
    /// A party signs. Returns null when signed, else the message and the part of the form it belongs to. After the
    /// employer's signature the copy is completed and emailed (<paramref name="origin"/>: the business's province site).
    /// </summary>
    public async Task<(string Message, string On)?> SignAsync(
        int tenantId, ContractCopy copy, string party, int? employeeId, int? userId, string? typedName, bool confirmed, string? shownHash,
        MarkInput input, string culture, string? ip, string? userAgent, int? tokenId, bool? employerSignedIn, string origin,
        CancellationToken cancellationToken)
    {
        var name = string.Join(' ', (typedName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (name.Length > 200) name = name[..200];
        if (copy.Turn != party) return (t["ContractResult_NotYourTurn"], "pages");
        if (!string.Equals(shownHash, Convert.ToHexString(copy.Head.FileHash), StringComparison.OrdinalIgnoreCase))
            return (t["ContractResult_FileChanged"], "pages");
        if (copy.MarksOf(party).Count < copy.Head.PageCount) return (t["ContractResult_PagesNotInitialled"], "pages");
        var (status, mark) = Check(input, initials: false, name);
        if (!input.IsTyped && (status != MarkStatus.Ok || mark is null)) return (t[MarkMessageKey(status, false, false)], "signature");
        if (!confirmed) return (t["ContractConfirmRequired"], "confirm");
        if (name.Length == 0 || mark is null) return (t["SignNameRequired"], "name");

        var saved = await SaveAsync(copy, party, mark, cancellationToken);
        var (result, _) = await contracts.SignAsync(tenantId, copy.Head.ContractSignerId, party, employeeId, userId, name, culture, copy.Head.FileHash,
            saved, ip, userAgent, tokenId, employerSignedIn, cancellationToken);
        if (result != ContractResult.Ok)
            return (t["ContractResult_" + result], result == ContractResult.NameRequired ? "name" : "pages");
        if (party == Core.Contracts.Party.Employer) await completion.CompleteAsync(tenantId, copy.Head.ContractSignerId, userId, origin, cancellationToken);
        return null;
    }
}
