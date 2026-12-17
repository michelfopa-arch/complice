using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Complice.Core.Reminders;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Subcontractors;

/// <summary>
/// A kind of document a business keeps for a subcontractor (roadmap #101, #104). The links and the expiry rule come
/// from the official pages read on 2026-12-16 (docs/legal/subcontractor-documents-2026-12-16.md).
/// <paramref name="JurisdictionCode"/>: the province it belongs to, or null for both. <paramref name="LinkEn"/>/
/// <paramref name="LinkFr"/>: where to get or check the document (null: none). <paramref name="SourceEn"/>/
/// <paramref name="SourceFr"/>: the official page that says what it is for (null: no legal statement is made).
/// <paramref name="HasExpiryRule"/>: the source gives a validity, so the expiry date is filled in for the owner (WSIB
/// only). <paramref name="IsOptional"/>: a kind the owner chooses to keep (#104); the app never says it is required,
/// and it shows for a subcontractor only once one is on file. <paramref name="NeedsLabel"/>: the owner names it ("other").
/// </summary>
public sealed record SubcontractorDocumentKind(
    string Code, string? JurisdictionCode, string? LinkEn, string? LinkFr, string? SourceEn, string? SourceFr, bool HasExpiryRule,
    bool IsOptional = false, bool NeedsLabel = false)
{
    public string? Link(string culture) => culture == "fr" ? LinkFr : LinkEn;
    public string? Source(string culture) => culture == "fr" ? SourceFr : SourceEn;
    public bool AppliesTo(string jurisdictionCode) => JurisdictionCode is null || JurisdictionCode == jurisdictionCode;
}

public static class SubcontractorDocuments
{
    public const string CnesstAttestation = "cnesst_attestation";
    public const string WsibClearance = "wsib_clearance";
    public const string RqAttestation = "rq_attestation";
    public const string LiabilityInsurance = "liability_insurance";
    public const string Licence = "licence";
    public const string Other = "other";

    /// <summary>The longest name the owner may give an "other" document.</summary>
    public const int LabelMaxLength = 100;

    /// <summary>Revenu Québec's page on its attestation, read by the owner on 2026-12-16 (the site refuses automated
    /// reading). French only: the English address could not be confirmed, so both languages link the French page.</summary>
    public const string RqAttestationPage = "https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/";

    /// <summary>The official kind of each province first, then the kinds the owner chooses to keep (#104). The CNESST
    /// pages are the same in both languages: the publisher has no English page.</summary>
    public static readonly IReadOnlyList<SubcontractorDocumentKind> Kinds =
    [
        new(CnesstAttestation, "QC",
            "https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/gestion-dossier-dassurance/conformite/services-verification-conformite",
            "https://www.cnesst.gouv.qc.ca/fr/demarches-formulaires/employeurs/assurance-sante-securite-travail/gestion-dossier-dassurance/conformite/services-verification-conformite",
            "https://www.cnesst.gouv.qc.ca/sites/default/files/documents/feuillet-conformite-employeur.pdf",
            "https://www.cnesst.gouv.qc.ca/sites/default/files/documents/feuillet-conformite-employeur.pdf",
            HasExpiryRule: false),
        new(WsibClearance, "ON",
            "https://clearances.wsib.ca/Clearances/eclearance/start?lang=en",
            "https://clearances.wsib.ca/Clearances/eclearance/start?lang=fr",
            "https://www.wsib.ca/en/businesses/premiums-and-payment/clearances",
            "https://www.wsib.ca/fr/entreprises/primes-et-paiement/certificats-decharge",
            HasExpiryRule: true),
        new(RqAttestation, "QC", null, null, RqAttestationPage, RqAttestationPage, HasExpiryRule: false, IsOptional: true),
        new(LiabilityInsurance, null, null, null, null, null, HasExpiryRule: false, IsOptional: true),
        new(Licence, null, null, null, null, null, HasExpiryRule: false, IsOptional: true),
        new(Other, null, null, null, null, null, HasExpiryRule: false, IsOptional: true, NeedsLabel: true),
    ];

    /// <summary>The kinds that apply to a business of this province, in the order the page lists them.</summary>
    public static IReadOnlyList<SubcontractorDocumentKind> For(string jurisdictionCode) =>
        Kinds.Where(k => k.AppliesTo(jurisdictionCode)).ToList();

    /// <summary>The kinds the owner may choose to add for a subcontractor of this province ("Add another document").</summary>
    public static IReadOnlyList<SubcontractorDocumentKind> Optional(string jurisdictionCode) =>
        For(jurisdictionCode).Where(k => k.IsOptional).ToList();

    /// <summary>The owner's name for an "other" document, trimmed and cut to its length; null for the other kinds.</summary>
    public static string? CleanLabel(string code, string? label) =>
        code == Other && label?.Trim() is { Length: > 0 } v ? v[..Math.Min(v.Length, LabelMaxLength)] : null;

    public static SubcontractorDocumentKind? Find(string? code) => Kinds.FirstOrDefault(k => k.Code == code);

    /// <summary>
    /// The expiry filled in for the owner, editable, when the source gives a validity; null otherwise. WSIB: "valid for
    /// up to 90 days from the date of issue" and "most clearances expire on the 20th of February, May, August and
    /// November": the earlier of the two, so a reminder never comes late.
    /// </summary>
    public static DateOnly? DefaultExpiry(string code, DateOnly obtainedOn)
    {
        if (code != WsibClearance) return null;
        var max = obtainedOn.AddDays(90);
        var next = new[] { obtainedOn.Year, obtainedOn.Year + 1 }
            .SelectMany(year => new[] { 2, 5, 8, 11 }.Select(month => new DateOnly(year, month, 20)))
            .Where(d => d > obtainedOn).Min();
        return next < max ? next : max;
    }

    /// <summary>A document that ends within this many days shows as expiring soon, and on the dashboard.</summary>
    public const int SoonDays = 30;

    /// <summary>The owner's reminder email goes this many days before the expiry date.</summary>
    public const int ReminderDays = 14;

    /// <summary>The two notices about a document with an expiry date: 14 days before, and on the day it expires.</summary>
    public const string NoticeExpiring = "expiring";
    public const string NoticeExpired = "expired";

    /// <summary>Where the latest document of a kind stands. No document: missing; no expiry date: valid.</summary>
    public static SubcontractorDocState State(SubcontractorDocument? latest, DateOnly today)
    {
        if (latest is null) return SubcontractorDocState.Missing;
        if (latest.ExpiresOn is not { } expires) return SubcontractorDocState.Valid;
        var end = DateOnly.FromDateTime(expires);
        if (end <= today) return SubcontractorDocState.Expired;
        return end <= today.AddDays(SoonDays) ? SubcontractorDocState.ExpiringSoon : SubcontractorDocState.Valid;
    }

    /// <summary>
    /// For each listed subcontractor: the official kind of its province, always, then each kind the owner chose to keep
    /// that has a document on file ("other": one entry per name, by name), each with its latest document and state.
    /// A kind with no document on file is not listed and does not count (#104).
    /// </summary>
    public static IReadOnlyList<SubcontractorStatus> Status(
        string jurisdictionCode, IEnumerable<Subcontractor> subcontractors, IEnumerable<SubcontractorDocument> documents, DateOnly today)
    {
        var kinds = For(jurisdictionCode);
        var byContractor = documents.ToLookup(d => d.ContractorId);
        return subcontractors.Select(s =>
        {
            var docs = byContractor[s.ContractorId].ToList();
            var items = new List<SubcontractorKindStatus>();
            foreach (var k in kinds)
            {
                var groups = docs.Where(d => d.DocTypeCode == k.Code)
                    .GroupBy(d => k.NeedsLabel ? d.Label ?? "" : "", StringComparer.OrdinalIgnoreCase)
                    .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
                    .Select(g => g.OrderByDescending(d => d.ObtainedOn).ThenByDescending(d => d.ContractorDocumentId).ToList())
                    .ToList();
                if (groups.Count == 0 && !k.IsOptional) groups.Add([]);
                foreach (var all in groups)
                {
                    var latest = all.FirstOrDefault();
                    items.Add(new SubcontractorKindStatus(k, latest, State(latest, today), all) { Label = k.NeedsLabel ? latest?.Label : null });
                }
            }
            return new SubcontractorStatus(s, items);
        }).ToList();
    }
}

public enum SubcontractorDocState { Valid, ExpiringSoon, Expired, Missing }

public sealed record Subcontractor
{
    public int ContractorId { get; init; }
    public string Name { get; init; } = "";
    public string? ContactEmail { get; init; }
    public string? AccountNumber { get; init; }
    public DateTime CreatedUtc { get; init; }
}

public sealed record SubcontractorDocument
{
    public int ContractorDocumentId { get; init; }
    public int ContractorId { get; init; }
    public string DocTypeCode { get; init; } = "";
    /// <summary>The owner's name for an "other" document; null for the other kinds.</summary>
    public string? Label { get; init; }
    public DateTime ObtainedOn { get; init; }
    public DateTime? ExpiresOn { get; init; }
    /// <summary>The file's name, when one was uploaded.</summary>
    public string? FileName { get; init; }
    public DateTime RecordedUtc { get; init; }

    public bool HasFile => FileName is not null;
}

/// <param name="Documents">Every document of this kind on file, latest first.</param>
public sealed record SubcontractorKindStatus(
    SubcontractorDocumentKind Kind, SubcontractorDocument? Latest, SubcontractorDocState State, IReadOnlyList<SubcontractorDocument> Documents)
{
    /// <summary>The owner's name for an "other" document; null for the other kinds.</summary>
    public string? Label { get; init; }
}

public sealed record SubcontractorStatus(Subcontractor Subcontractor, IReadOnlyList<SubcontractorKindStatus> Kinds);

/// <summary>A business's subcontractors and where their documents stand.</summary>
public sealed record SubcontractorSnapshot(IReadOnlyList<SubcontractorStatus> Rows)
{
    public int Expired => Rows.Sum(r => r.Kinds.Count(k => k.State == SubcontractorDocState.Expired));
    public int ExpiringSoon => Rows.Sum(r => r.Kinds.Count(k => k.State == SubcontractorDocState.ExpiringSoon));

    /// <summary>The dashboard line shows only for an expired document or one ending within 30 days, never for a missing one.</summary>
    public bool NeedsAttention => Expired + ExpiringSoon > 0;

    /// <summary>
    /// QA pre-pilot m-06: the expiry date of each subcontractor's latest document of each kind (the one the page and the
    /// dashboard go by), for the calendar and the weekly reminder. Documents without an expiry date are not listed.
    /// </summary>
    public IReadOnlyList<SubcontractorExpiry> Expiries(DateOnly today) => Rows
        .SelectMany(r => r.Kinds
            .Where(k => k.Latest?.ExpiresOn is not null)
            .Select(k => new SubcontractorExpiry(r.Subcontractor.ContractorId, r.Subcontractor.Name, k.Kind.Code, k.Label,
                DateOnly.FromDateTime(k.Latest!.ExpiresOn!.Value), k.State == SubcontractorDocState.Expired, k.Latest.ContractorDocumentId)))
        .OrderBy(e => e.ExpiresOn).ThenBy(e => e.ContractorName, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    /// <summary>The documents the dashboard counts (expired, or ending within <see cref="SubcontractorDocuments.SoonDays"/>
    /// days), for the weekly reminder, soonest first.</summary>
    public IReadOnlyList<SubcontractorExpiry> NeedingAttention(DateOnly today) =>
        Expiries(today).Where(e => e.Expired || e.ExpiresOn <= today.AddDays(SubcontractorDocuments.SoonDays)).ToList();
}

/// <summary>A subcontractor document's expiry date (QA pre-pilot m-06). <paramref name="Label"/>: the owner's name for
/// an "other" document. <paramref name="Expired"/>: the date has come (the document is no longer valid).</summary>
public sealed record SubcontractorExpiry(
    int ContractorId, string ContractorName, string DocTypeCode, string? Label, DateOnly ExpiresOn, bool Expired, int ContractorDocumentId);

/// <summary>Where a document's file is kept (a key in the file store) and how to send it back.</summary>
public sealed record SubcontractorFile(string FileKey, string FileName, string ContentType);

/// <param name="ExpiresOn">Null: no expiry date.</param>
/// <param name="File">The uploaded file, already saved in the file store.</param>
/// <param name="Label">The owner's name for an "other" document (required there).</param>
public sealed record NewSubcontractorDocument(
    int ContractorId, string DocTypeCode, DateOnly ObtainedOn, DateOnly? ExpiresOn, SubcontractorFile? File, string? Label = null);

public enum SubcontractorResultStatus { Saved, NameRequired, NotFound, InvalidKind, InvalidDate, InvalidExpiry, PlanRequired }

/// <param name="Duplicate">Quality round 5: the same form sent twice (a double click); nothing was added and
/// <see cref="Id"/> is the first one's. A file saved for the second click is not used.</param>
public sealed record SubcontractorResult(SubcontractorResultStatus Status, int? Id = null, bool Replaced = false, bool Duplicate = false);

/// <summary>A document due for the owner's reminder, 14 days before it expires, or for the final notice the day it expires.</summary>
public sealed record SubcontractorReminderItem
{
    /// <summary><see cref="SubcontractorDocuments.NoticeExpiring"/> or <see cref="SubcontractorDocuments.NoticeExpired"/>.</summary>
    public string Notice { get; init; } = SubcontractorDocuments.NoticeExpiring;
    public int ContractorDocumentId { get; init; }
    public string ContractorName { get; init; } = "";
    public string DocTypeCode { get; init; } = "";
    public string? Label { get; init; }
    public DateTime ObtainedOn { get; init; }
    public DateTime ExpiresOn { get; init; }
}

public sealed record SubcontractorReminderBusiness(string JurisdictionCode, string LegalName, string PreferredCulture, bool RemindersEnabled)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private SubcontractorReminderBusiness() : this("", "", "en", false) { }
}

/// <summary><see cref="Business"/> is null for an archived business.</summary>
public sealed record SubcontractorReminderNotice(SubcontractorReminderBusiness? Business, IReadOnlyList<SubcontractorReminderItem> Items);

/// <summary>Calls the subcontractor procedures (roadmap #101). Records are kept per business (AD-4).</summary>
public sealed class SubcontractorData(SqlConnectionFactory connections)
{
    private const int NameRequiredError = 50140;
    private const int NotFoundError = 50141;
    private const int InvalidKindError = 50142;
    private const int InvalidDateError = 50143;
    private const int InvalidExpiryError = 50144;

    public async Task<(IReadOnlyList<Subcontractor> Subcontractors, IReadOnlyList<SubcontractorDocument> Documents)> ListAsync(
        int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "tenant.Contractor_List", new { TenantId = tenantId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var subcontractors = (await results.ReadAsync<Subcontractor>()).AsList();
        var documents = (await results.ReadAsync<SubcontractorDocument>()).AsList();
        return (subcontractors, documents);
    }

    /// <summary>The subcontractors and the state of their documents, for the page, the dashboard and the binder.</summary>
    public async Task<SubcontractorSnapshot> SnapshotAsync(int tenantId, string jurisdictionCode, DateOnly today, CancellationToken cancellationToken = default)
    {
        var (subcontractors, documents) = await ListAsync(tenantId, cancellationToken);
        return new SubcontractorSnapshot(SubcontractorDocuments.Status(jurisdictionCode, subcontractors, documents, today));
    }

    /// <param name="shownUtc">Quality round 5: when the form was shown; the same subcontractor added since then is the same
    /// form sent twice and is not added again. Null: no guard.</param>
    public async Task<SubcontractorResult> AddAsync(
        int tenantId, int actorUserId, string name, string? contactEmail, string? accountNumber, CancellationToken cancellationToken = default,
        DateTime? shownUtc = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await RunAsync(async () =>
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.Contractor_Add",
                new { TenantId = tenantId, ActorUserId = actorUserId, Name = name, ContactEmail = contactEmail, AccountNumber = accountNumber, ShownUtc = shownUtc },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SubcontractorResult(SubcontractorResultStatus.Saved, id);
        });
    }

    /// <summary>Takes a subcontractor off the list; its documents stay as history. False when there was nothing to remove.</summary>
    public async Task<bool> RemoveAsync(int tenantId, int actorUserId, int contractorId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "tenant.Contractor_Remove", new { TenantId = tenantId, ActorUserId = actorUserId, ContractorId = contractorId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }

    /// <param name="shownUtc">Quality round 5: when the form was shown; the same document recorded since then is the same
    /// form sent twice: nothing is added and the result says <see cref="SubcontractorResult.Duplicate"/>. Null: no guard.</param>
    public async Task<SubcontractorResult> AddDocumentAsync(
        int tenantId, int actorUserId, NewSubcontractorDocument document, CancellationToken cancellationToken = default, DateTime? shownUtc = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await RunAsync(async () =>
        {
            var row = await connection.QuerySingleAsync<(int Id, bool Replaced, bool Duplicate)>(new CommandDefinition("tenant.ContractorDocument_Add", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                document.ContractorId,
                document.DocTypeCode,
                ObtainedOn = document.ObtainedOn.ToDateTime(TimeOnly.MinValue),
                ExpiresOn = document.ExpiresOn?.ToDateTime(TimeOnly.MinValue),
                document.File?.FileKey,
                document.File?.FileName,
                document.File?.ContentType,
                Label = SubcontractorDocuments.CleanLabel(document.DocTypeCode, document.Label),
                ShownUtc = shownUtc,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SubcontractorResult(SubcontractorResultStatus.Saved, row.Id, row.Replaced, row.Duplicate);
        });
    }

    /// <summary>Marks a document entered by mistake as removed. False when there was nothing to remove.</summary>
    public async Task<bool> RemoveDocumentAsync(int tenantId, int actorUserId, int documentId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition(
            "tenant.ContractorDocument_Remove", new { TenantId = tenantId, ActorUserId = actorUserId, ContractorDocumentId = documentId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }

    public async Task<SubcontractorFile?> GetFileAsync(int tenantId, int documentId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<SubcontractorFile>(new CommandDefinition(
            "tenant.ContractorDocument_GetFile", new { TenantId = tenantId, ContractorDocumentId = documentId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Businesses with a document expiring within 14 days whose reminder was not sent, or expired today whose final notice was not sent.</summary>
    public async Task<IReadOnlyList<int>> ListRemindersDueAsync(DateOnly? today = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<int>(new CommandDefinition(
            "ops.ContractorReminder_ListDue", new { Today = today?.ToDateTime(TimeOnly.MinValue) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<SubcontractorReminderNotice> NextReminderAsync(int tenantId, DateOnly? today = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "tenant.ContractorReminder_Next", new { TenantId = tenantId, Today = today?.ToDateTime(TimeOnly.MinValue) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var business = await results.ReadSingleOrDefaultAsync<SubcontractorReminderBusiness>();
        var items = (await results.ReadAsync<SubcontractorReminderItem>()).AsList();
        return new SubcontractorReminderNotice(business, items);
    }

    /// <summary>
    /// Records the documents reminded and queues the emails ([] when reminders are off). Null when another run already
    /// recorded one of them: the reminder is never sent twice. <paramref name="notice"/>: which of the two notices
    /// (<see cref="SubcontractorDocuments.NoticeExpiring"/>, <see cref="SubcontractorDocuments.NoticeExpired"/>).
    /// </summary>
    public async Task<int?> RecordReminderAsync(
        int tenantId, string? jurisdictionCode, IReadOnlyCollection<int> documentIds, IEnumerable<ReminderEmail> emails,
        DateTime? nowUtc = null, CancellationToken cancellationToken = default, string notice = SubcontractorDocuments.NoticeExpiring)
    {
        var json = JsonSerializer.Serialize(emails.Select(e => new { to = e.To, subject = e.Subject, html = e.HtmlBody, text = e.TextBody, unsubscribe = e.UnsubscribeUrl }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var queued = await connection.QuerySingleAsync<int>(new CommandDefinition("ops.ContractorReminder_Record",
            new { TenantId = tenantId, JurisdictionCode = jurisdictionCode, DocumentIdsJson = JsonSerializer.Serialize(documentIds), EmailsJson = json, Now = nowUtc, Notice = notice },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return queued < 0 ? null : queued;
    }

    private static async Task<SubcontractorResult> RunAsync(Func<Task<SubcontractorResult>> run)
    {
        try
        {
            return await run();
        }
        catch (SqlException ex) when (ex.Number is NameRequiredError or NotFoundError or InvalidKindError or InvalidDateError or InvalidExpiryError
                                      || Billing.BillingData.IsPlanRequired(ex))
        {
            return new SubcontractorResult(ex.Number switch
            {
                NameRequiredError => SubcontractorResultStatus.NameRequired,
                NotFoundError => SubcontractorResultStatus.NotFound,
                InvalidKindError => SubcontractorResultStatus.InvalidKind,
                InvalidDateError => SubcontractorResultStatus.InvalidDate,
                InvalidExpiryError => SubcontractorResultStatus.InvalidExpiry,
                _ => SubcontractorResultStatus.PlanRequired,
            });
        }
    }
}
