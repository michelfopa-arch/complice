using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Complice.Core.Reminders;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Subcontractors;

/// <summary>
/// A kind of official document a business keeps for a subcontractor (roadmap #101), in its province only. The links and
/// the expiry rule come from the official pages read on 2026-12-16 (docs/legal/subcontractor-documents-2026-12-16.md).
/// <paramref name="LinkEn"/>/<paramref name="LinkFr"/>: where to get or check the document. <paramref name="SourceEn"/>/
/// <paramref name="SourceFr"/>: the official page that says what it is for. <paramref name="HasExpiryRule"/>: the
/// source gives a validity, so the expiry date is filled in for the owner (WSIB only).
/// </summary>
public sealed record SubcontractorDocumentKind(
    string Code, string JurisdictionCode, string LinkEn, string LinkFr, string SourceEn, string SourceFr, bool HasExpiryRule)
{
    public string Link(string culture) => culture == "fr" ? LinkFr : LinkEn;
    public string Source(string culture) => culture == "fr" ? SourceFr : SourceEn;
}

public static class SubcontractorDocuments
{
    public const string CnesstAttestation = "cnesst_attestation";
    public const string WsibClearance = "wsib_clearance";

    /// <summary>The CNESST pages are the same in both languages: the publisher has no English page. The Revenu Québec
    /// attestation is left out until its official page is read (it refused automated reading on 2026-12-16).</summary>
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
    ];

    /// <summary>The kinds that apply to a business of this province, in the order the page lists them.</summary>
    public static IReadOnlyList<SubcontractorDocumentKind> For(string jurisdictionCode) =>
        Kinds.Where(k => k.JurisdictionCode == jurisdictionCode).ToList();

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

    /// <summary>Where the latest document of a kind stands. No document: missing; no expiry date: valid.</summary>
    public static SubcontractorDocState State(SubcontractorDocument? latest, DateOnly today)
    {
        if (latest is null) return SubcontractorDocState.Missing;
        if (latest.ExpiresOn is not { } expires) return SubcontractorDocState.Valid;
        var end = DateOnly.FromDateTime(expires);
        if (end <= today) return SubcontractorDocState.Expired;
        return end <= today.AddDays(SoonDays) ? SubcontractorDocState.ExpiringSoon : SubcontractorDocState.Valid;
    }

    /// <summary>For each listed subcontractor, each kind of its province with its latest document and state.</summary>
    public static IReadOnlyList<SubcontractorStatus> Status(
        string jurisdictionCode, IEnumerable<Subcontractor> subcontractors, IEnumerable<SubcontractorDocument> documents, DateOnly today)
    {
        var kinds = For(jurisdictionCode);
        var byKind = documents.ToLookup(d => (d.ContractorId, d.DocTypeCode));
        return subcontractors.Select(s => new SubcontractorStatus(s, kinds.Select(k =>
        {
            var all = byKind[(s.ContractorId, k.Code)].OrderByDescending(d => d.ObtainedOn).ThenByDescending(d => d.ContractorDocumentId).ToList();
            var latest = all.FirstOrDefault();
            return new SubcontractorKindStatus(k, latest, State(latest, today), all);
        }).ToList())).ToList();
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
    public DateTime ObtainedOn { get; init; }
    public DateTime? ExpiresOn { get; init; }
    /// <summary>The file's name, when one was uploaded.</summary>
    public string? FileName { get; init; }
    public DateTime RecordedUtc { get; init; }

    public bool HasFile => FileName is not null;
}

/// <param name="Documents">Every document of this kind on file, latest first.</param>
public sealed record SubcontractorKindStatus(
    SubcontractorDocumentKind Kind, SubcontractorDocument? Latest, SubcontractorDocState State, IReadOnlyList<SubcontractorDocument> Documents);

public sealed record SubcontractorStatus(Subcontractor Subcontractor, IReadOnlyList<SubcontractorKindStatus> Kinds);

/// <summary>A business's subcontractors and where their documents stand.</summary>
public sealed record SubcontractorSnapshot(IReadOnlyList<SubcontractorStatus> Rows)
{
    public int Expired => Rows.Sum(r => r.Kinds.Count(k => k.State == SubcontractorDocState.Expired));
    public int ExpiringSoon => Rows.Sum(r => r.Kinds.Count(k => k.State == SubcontractorDocState.ExpiringSoon));

    /// <summary>The dashboard line shows only for an expired document or one ending within 30 days, never for a missing one.</summary>
    public bool NeedsAttention => Expired + ExpiringSoon > 0;
}

/// <summary>Where a document's file is kept (a key in the file store) and how to send it back.</summary>
public sealed record SubcontractorFile(string FileKey, string FileName, string ContentType);

/// <param name="ExpiresOn">Null: no expiry date.</param>
/// <param name="File">The uploaded file, already saved in the file store.</param>
public sealed record NewSubcontractorDocument(
    int ContractorId, string DocTypeCode, DateOnly ObtainedOn, DateOnly? ExpiresOn, SubcontractorFile? File);

public enum SubcontractorResultStatus { Saved, NameRequired, NotFound, InvalidKind, InvalidDate, InvalidExpiry, PlanRequired }

public sealed record SubcontractorResult(SubcontractorResultStatus Status, int? Id = null, bool Replaced = false);

/// <summary>A document due for the owner's reminder, 14 days before it expires.</summary>
public sealed record SubcontractorReminderItem
{
    public int ContractorDocumentId { get; init; }
    public string ContractorName { get; init; } = "";
    public string DocTypeCode { get; init; } = "";
    public DateTime ObtainedOn { get; init; }
    public DateTime ExpiresOn { get; init; }
}

public sealed record SubcontractorReminderBusiness(string JurisdictionCode, string LegalName, string PreferredCulture, bool RemindersEnabled);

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

    public async Task<SubcontractorResult> AddAsync(
        int tenantId, int actorUserId, string name, string? contactEmail, string? accountNumber, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await RunAsync(async () =>
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.Contractor_Add",
                new { TenantId = tenantId, ActorUserId = actorUserId, Name = name, ContactEmail = contactEmail, AccountNumber = accountNumber },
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

    public async Task<SubcontractorResult> AddDocumentAsync(
        int tenantId, int actorUserId, NewSubcontractorDocument document, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await RunAsync(async () =>
        {
            var row = await connection.QuerySingleAsync<(int Id, bool Replaced)>(new CommandDefinition("tenant.ContractorDocument_Add", new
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
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SubcontractorResult(SubcontractorResultStatus.Saved, row.Id, row.Replaced);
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

    /// <summary>Businesses with a document expiring within 14 days whose reminder was not sent.</summary>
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
    /// recorded one of them: the reminder is never sent twice.
    /// </summary>
    public async Task<int?> RecordReminderAsync(
        int tenantId, string? jurisdictionCode, IReadOnlyCollection<int> documentIds, IEnumerable<ReminderEmail> emails,
        DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(emails.Select(e => new { to = e.To, subject = e.Subject, html = e.HtmlBody, text = e.TextBody, unsubscribe = e.UnsubscribeUrl }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var queued = await connection.QuerySingleAsync<int>(new CommandDefinition("ops.ContractorReminder_Record",
            new { TenantId = tenantId, JurisdictionCode = jurisdictionCode, DocumentIdsJson = JsonSerializer.Serialize(documentIds), EmailsJson = json, Now = nowUtc },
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
