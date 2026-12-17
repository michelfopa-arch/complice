using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Policies;

/// <summary>One of the business's own policies in force (roadmap #40), with the title of its latest adoption.</summary>
public sealed record OwnPolicySummary
{
    public int OwnPolicyId { get; init; }
    public string? ObligationCode { get; init; }
    public int AdoptedPolicyId { get; init; }
    public DateTime AdoptedOn { get; init; }
    public string? TitleEn { get; init; }
    public string? TitleFr { get; init; }
    /// <summary>Roadmap #108: the review the owner chose (12, 24, or 0 for no reminder).</summary>
    public int ReviewMonths { get; init; } = OwnPolicies.DefaultReviewMonths;
    /// <summary>The latest adoption's date plus <see cref="ReviewMonths"/>; null when the owner chose no reminder.</summary>
    public DateTime? NextReviewOn { get; init; }
    /// <summary>Roadmap #109: set when the policy is a PDF.</summary>
    public string? FileName { get; init; }
    public int? PageCount { get; init; }

    public string Code => OwnPolicies.Code(OwnPolicyId);
    public string Title(string culture) => OwnPolicies.InLanguage(TitleEn, TitleFr, culture);
    public bool IsPdf => FileName is not null;

    /// <summary>The review the owner chose is due (its date has passed or is today).</summary>
    public bool IsReviewDue(DateOnly today) => NextReviewOn is { } next && DateOnly.FromDateTime(next) <= today;

    /// <summary>The review is due, or comes within <paramref name="days"/> days.</summary>
    public bool IsReviewSoon(DateOnly today, int days) => NextReviewOn is { } next && DateOnly.FromDateTime(next) <= today.AddDays(days);
}

/// <summary>What the owner typed for their own policy. A language counts when it has a title and a body (for a PDF policy,
/// a title alone). <paramref name="ReviewMonths"/> (roadmap #108): 12, 24 or 0 (no reminder); null keeps the current one.</summary>
public sealed record OwnPolicyInput(
    string? TitleEn, string? TitleFr, string? BodyEn, string? BodyFr, string? ObligationCode, DateOnly AdoptedOn, int? ReviewMonths = null);

public enum OwnPolicySaveStatus { Saved, InvalidDate, TextMissing, NotFound, ObligationInvalid, PlanRequired, ReviewInvalid }

/// <summary>
/// The PDF of an own policy (roadmap #109): where it is stored, its name, its pages and the SHA-256 of its bytes, which
/// every signature of it records.
/// </summary>
public sealed record PolicyPdf(string FileKey, string FileName, int PageCount, byte[] FileHash)
{
    public static PolicyPdf? Of(string? fileKey, string? fileName, int? pageCount, byte[]? fileHash) =>
        fileKey is not null && fileName is not null && pageCount is { } pages && fileHash is { Length: 32 }
            ? new PolicyPdf(fileKey, fileName, pages, fileHash)
            : null;

    /// <summary>The fingerprint as 64 lower-case hex characters.</summary>
    public string Sha256 => Convert.ToHexString(FileHash).ToLowerInvariant();

    /// <summary>
    /// The short text that stands for the file where a text is printed (binder, export, sign-off sheet): its name, its
    /// pages and its fingerprint. Names the business's document only, never the software.
    /// </summary>
    public string Body(string culture)
    {
        // A file name never becomes a blank, a heading or a list item of the renderer.
        var name = FileName.Replace("{", "(").Replace("}", ")").Replace('\n', ' ').Replace('\r', ' ').Trim();
        var pages = PageCount == 1 ? "1 page" : $"{PageCount} pages";
        return culture == "fr"
            ? $"Cette politique est le document PDF « {name} » ({pages}), conservé tel qu’il a été téléversé.\nEmpreinte SHA-256 du fichier : {Sha256}"
            : $"This policy is the PDF document \"{name}\" ({pages}), kept exactly as it was uploaded.\nSHA-256 fingerprint of the file: {Sha256}";
    }
}

/// <summary>A PDF waiting on the review screen to become one of the business's own policies (roadmap #109).</summary>
public sealed record OwnPolicyDraft
{
    public int OwnPolicyDraftId { get; init; }
    public string Title { get; init; } = "";
    /// <summary>"en", "fr" or "both".</summary>
    public string Language { get; init; } = "en";
    public string FileKey { get; init; } = "";
    public string FileName { get; init; } = "";
    public int FileSize { get; init; }
    public int PageCount { get; init; }
    public byte[] FileHash { get; init; } = [];
    public DateTime CreatedUtc { get; init; }
}

/// <summary>A PDF checked and stored, to keep as a draft.</summary>
public sealed record NewOwnPolicyDraft(string Title, string Language, string FileKey, string FileName, int FileSize, int PageCount, byte[] FileHash);

/// <summary>A draft as the owner left it on the review screen: its title, language and, optionally, the obligation it meets.</summary>
public sealed record DraftChoice(int OwnPolicyDraftId, string? Title, string Language, string? ObligationCode = null);

public enum DraftStatus { Done, Full, PlanRequired, InvalidDate, TextMissing, NotFound, ObligationInvalid, ReviewInvalid }

public sealed record OwnPolicySaveResult(OwnPolicySaveStatus Status, int? OwnPolicyId = null);

/// <summary>
/// Policies the business wrote itself (roadmap #40). Each save is an adoption that holds the text, so the policy
/// page, signing, the binder and the export reuse the template paths with <see cref="AsVersion"/>.
/// </summary>
public static class OwnPolicies
{
    public const string Prefix = "own-";
    public const int MaxTitleLength = 200;
    public const int MaxBodyLength = 40_000;

    /// <summary>Roadmap #108: the review the owner picks, in months; 0 is "no reminder". 12 is the default.</summary>
    public const int DefaultReviewMonths = 12;
    public static readonly IReadOnlyList<int> ReviewChoices = [12, 24, 0];

    /// <summary>Roadmap #109: PDFs taken in one upload, and drafts waiting at most.</summary>
    public const int MaxDraftFiles = 20;
    public const string FileFolder = "own-policies";

    /// <summary>A review choice the page may post: 12, 24 or 0; anything else is the default.</summary>
    public static int CleanReview(int? months) => months is { } m && ReviewChoices.Contains(m) ? m : DefaultReviewMonths;

    /// <summary>"Dress code.pdf" → "Dress code": the title a draft starts with (at most 200 characters).</summary>
    public static string TitleFromFileName(string? fileName)
    {
        var name = Path.GetFileName((fileName ?? "").Replace('\\', '/').Split('/')[^1]).Trim();
        if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        name = string.Join(' ', name.Replace('_', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (name.Length == 0) name = "Policy";
        return name.Length > MaxTitleLength ? name[..MaxTitleLength] : name;
    }

    /// <summary>The draft's title in the languages of its document: (en, fr).</summary>
    public static (string? En, string? Fr) Titles(string title, string language) =>
        (language is "en" or "both" ? title : null, language is "fr" or "both" ? title : null);

    /// <summary>The language a PDF policy is in, from the titles it has: "en", "fr" or "both".</summary>
    public static string LanguageOf(string? titleEn, string? titleFr) =>
        titleEn is not null && titleFr is not null ? "both" : titleFr is not null ? "fr" : "en";

    /// <summary>The code pages use in place of a template code, for example "own-12".</summary>
    public static string Code(int ownPolicyId) => Prefix + ownPolicyId;

    /// <summary>The own policy a code names, or null for a template code.</summary>
    public static int? IdOf(string? code) =>
        code is not null && code.StartsWith(Prefix, StringComparison.Ordinal) && int.TryParse(code[Prefix.Length..], out var id) && id > 0
            ? id
            : null;

    /// <summary>The text in <paramref name="culture"/>, else in the other language (one language may be empty in Ontario).</summary>
    public static string InLanguage(string? en, string? fr, string culture) =>
        (culture == "fr" ? fr ?? en : en ?? fr) ?? "";

    /// <summary>The adoption's own text as a version without blanks, so it renders, hashes and prints like a template.</summary>
    public static TemplateVersion AsVersion(AdoptedPolicy adopted) =>
        AsVersion(adopted.OwnPolicyId ?? 0, adopted.ObligationCode, adopted.TitleEn, adopted.TitleFr, adopted.BodyEn, adopted.BodyFr, adopted.AdoptedOn, adopted.Pdf);

    /// <param name="pdf">Roadmap #109: the policy is this PDF; the body is the short text naming it (<see cref="PolicyPdf.Body"/>).</param>
    public static TemplateVersion AsVersion(
        int ownPolicyId, string? obligationCode, string? titleEn, string? titleFr, string? bodyEn, string? bodyFr, DateTime adoptedOn,
        PolicyPdf? pdf = null) => new()
    {
        TemplateCode = Code(ownPolicyId),
        ObligationCode = obligationCode ?? "",
        TitleEn = InLanguage(titleEn, titleFr, "en"),
        TitleFr = InLanguage(titleEn, titleFr, "fr"),
        BodyEn = pdf?.Body("en") ?? InLanguage(bodyEn, bodyFr, "en"),
        BodyFr = pdf?.Body("fr") ?? InLanguage(bodyEn, bodyFr, "fr"),
        PublishedOn = adoptedOn,
        IsOwn = true,
        Pdf = pdf,
    };
}

public sealed partial class PolicyData
{
    private const int OwnTextMissingError = 50107;
    private const int OwnNotFoundError = 50108;
    private const int ObligationInvalidError = 50109;
    private const int ReviewInvalidError = 50168;
    private const int DraftsFullError = 50169;

    public async Task<IReadOnlyList<OwnPolicySummary>> ListOwnAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = await connection.QueryAsync<OwnPolicySummary>(new CommandDefinition(
            "tenant.OwnPolicy_List", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>Every policy in force: the adopted templates, then the business's own policies (TemplateCode "own-{id}").</summary>
    public async Task<IReadOnlyList<PolicySummary>> InForceAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var templates = (await ListAsync(tenantId, cancellationToken)).Where(p => p.AdoptedPolicyId is not null);
        var own = (await ListOwnAsync(tenantId, cancellationToken)).Select(p => new PolicySummary
        {
            TemplateCode = p.Code,
            ObligationCode = p.ObligationCode ?? "",
            TitleEn = p.Title("en"),
            TitleFr = p.Title("fr"),
            AdoptedPolicyId = p.AdoptedPolicyId,
            AdoptedOn = p.AdoptedOn,
            IsOwn = true,
            IsPdf = p.IsPdf,
        });
        return templates.Concat(own).ToList();
    }

    /// <summary>The text of an adoption: its own text for an own policy, else the template version it adopted.</summary>
    public async Task<TemplateVersion?> VersionOfAsync(
        string jurisdictionCode, string code, AdoptedPolicy adopted, CancellationToken cancellationToken = default) =>
        adopted.OwnPolicyId is not null
            ? OwnPolicies.AsVersion(adopted)
            : await GetVersionAsync(jurisdictionCode, code, adopted.TemplateVersionId, cancellationToken);

    /// <summary>Creates an own policy (<paramref name="ownPolicyId"/> null) or saves a new wording of one.</summary>
    /// <param name="hashes">The wording in each language: employees who signed the same wording before keep their signature.</param>
    /// <param name="newFile">Roadmap #109: a new PDF (checked and stored) for a policy that is a PDF; null keeps its file.</param>
    public async Task<OwnPolicySaveResult> SaveOwnAsync(
        int tenantId, int actorUserId, int? ownPolicyId, OwnPolicyInput input, ContentHashes? hashes = null, NewOwnPolicyDraft? newFile = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.OwnPolicy_Save", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                OwnPolicyId = ownPolicyId,
                input.ObligationCode,
                input.TitleEn,
                input.TitleFr,
                input.BodyEn,
                input.BodyFr,
                AdoptedOn = input.AdoptedOn.ToDateTime(TimeOnly.MinValue),
                ContentHashEn = hashes?.En,
                ContentHashFr = hashes?.Fr,
                ReviewMonths = input.ReviewMonths,
                NewFileKey = newFile?.FileKey,
                NewFileName = newFile?.FileName,
                NewFileSize = newFile?.FileSize,
                NewPageCount = newFile?.PageCount,
                NewFileHash = newFile?.FileHash,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new OwnPolicySaveResult(OwnPolicySaveStatus.Saved, id);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or OwnTextMissingError or OwnNotFoundError
                                          or ObligationInvalidError or ReviewInvalidError or Billing.BillingData.PlanRequiredError)
        {
            return new OwnPolicySaveResult(ex.Number switch
            {
                InvalidDateError => OwnPolicySaveStatus.InvalidDate,
                OwnTextMissingError => OwnPolicySaveStatus.TextMissing,
                OwnNotFoundError => OwnPolicySaveStatus.NotFound,
                ObligationInvalidError => OwnPolicySaveStatus.ObligationInvalid,
                ReviewInvalidError => OwnPolicySaveStatus.ReviewInvalid,
                _ => OwnPolicySaveStatus.PlanRequired,
            });
        }
    }

    /// <summary>Takes an own policy out of the policies in force. False when unknown or already removed.</summary>
    public async Task<bool> RemoveOwnAsync(int tenantId, int actorUserId, int ownPolicyId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "tenant.OwnPolicy_Remove", new { TenantId = tenantId, ActorUserId = actorUserId, OwnPolicyId = ownPolicyId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }

    // ---- Roadmap #109: PDFs uploaded many at once, kept as drafts until "Adopt all" ------------------------------------

    /// <summary>The PDFs waiting on the review screen, oldest first.</summary>
    public async Task<IReadOnlyList<OwnPolicyDraft>> ListDraftsAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<OwnPolicyDraft>(new CommandDefinition(
            "tenant.OwnPolicyDraft_List", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Keeps a checked and stored PDF as a draft. <see cref="DraftStatus.Full"/> when 20 are already waiting.</summary>
    public async Task<(DraftStatus Status, int? DraftId)> AddDraftAsync(
        int tenantId, int actorUserId, NewOwnPolicyDraft draft, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.OwnPolicyDraft_Add", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                draft.Title,
                draft.Language,
                draft.FileKey,
                draft.FileName,
                draft.FileSize,
                draft.PageCount,
                draft.FileHash,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return (DraftStatus.Done, id);
        }
        catch (SqlException ex) when (ex.Number is DraftsFullError or Billing.BillingData.PlanRequiredError)
        {
            return (ex.Number == DraftsFullError ? DraftStatus.Full : DraftStatus.PlanRequired, null);
        }
    }

    /// <summary>Removes a draft; returns its file key so the caller deletes the file, or null when there was none.</summary>
    public async Task<string?> RemoveDraftAsync(int tenantId, int draftId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            "tenant.OwnPolicyDraft_Remove", new { TenantId = tenantId, OwnPolicyDraftId = draftId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>
    /// "Adopt all": each draft listed becomes an own policy adopted on <paramref name="adoptedOn"/> with the review
    /// <paramref name="reviewMonths"/>, all or none. Returns how many were adopted.
    /// </summary>
    public async Task<(DraftStatus Status, int Adopted)> AdoptDraftsAsync(
        int tenantId, int actorUserId, IReadOnlyList<DraftChoice> drafts, DateOnly adoptedOn, int reviewMonths,
        CancellationToken cancellationToken = default)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(drafts.Select(d => new
        {
            id = d.OwnPolicyDraftId,
            title = d.Title,
            language = d.Language,
            obligation = d.ObligationCode,
        }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var adopted = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.OwnPolicyDraft_AdoptAll", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                AdoptedOn = adoptedOn.ToDateTime(TimeOnly.MinValue),
                ReviewMonths = reviewMonths,
                DraftsJson = json,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return (DraftStatus.Done, adopted);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or OwnTextMissingError or OwnNotFoundError or ObligationInvalidError
                                          or ReviewInvalidError or Billing.BillingData.PlanRequiredError)
        {
            return (ex.Number switch
            {
                InvalidDateError => DraftStatus.InvalidDate,
                OwnTextMissingError => DraftStatus.TextMissing,
                OwnNotFoundError => DraftStatus.NotFound,
                ObligationInvalidError => DraftStatus.ObligationInvalid,
                ReviewInvalidError => DraftStatus.ReviewInvalid,
                _ => DraftStatus.PlanRequired,
            }, 0);
        }
    }
}
