using System.Data;
using System.Text.Json;
using Complice.Core.Auth;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Contracts;

/// <summary>The two parties to a copy of a contract (roadmap #102).</summary>
public static class Party
{
    public const string Employee = "employee";
    public const string Employer = "employer";
}

/// <summary>A contract in the business's list, with where its copies stand.</summary>
public sealed record ContractSummary
{
    public int ContractId { get; init; }
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public string FileName { get; init; } = "";
    public int PageCount { get; init; }
    public byte[] FileHash { get; init; } = [];
    public DateTime CreatedUtc { get; init; }
    public DateTime? ArchivedUtc { get; init; }
    public int Signers { get; init; }
    public int Completed { get; init; }
    public int WaitingEmployer { get; init; }
}

/// <summary>One contract with where its original file is kept.</summary>
public sealed record ContractDetail
{
    public int ContractId { get; init; }
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public string FileKey { get; init; } = "";
    public string FileName { get; init; } = "";
    public int FileSize { get; init; }
    public int PageCount { get; init; }
    public byte[] FileHash { get; init; } = [];
    public DateTime CreatedUtc { get; init; }
    public DateTime? ArchivedUtc { get; init; }
    public string? CreatedBy { get; init; }
    /// <summary>Round 7: the name of the user who uploaded it, or null when no name is known (the page then leaves out
    /// "by ..."; it showed a dash). Never the sign-in email (QT-14).</summary>
    public string? UploadedByName => string.IsNullOrWhiteSpace(CreatedBy) ? null : CreatedBy.Trim();
}

/// <summary>Where one person's copy stands: waiting for them, waiting for the employer, or signed by every party.</summary>
public enum CopyStatus { WaitingForPerson, WaitingForEmployer, Signed }

/// <summary>One person's copy of a contract, as the lists show it (tenant.ContractSigner_List).</summary>
public sealed record ContractCopyRow
{
    public int ContractSignerId { get; init; }
    public int ContractId { get; init; }
    public string Title { get; init; } = "";
    public int PageCount { get; init; }
    public byte[] FileHash { get; init; } = [];
    public DateTime? ContractArchivedUtc { get; init; }
    public int EmployeeId { get; init; }
    public string FullName { get; init; } = "";
    public string? Email { get; init; }
    public bool EmployeeArchived { get; init; }
    public string PreferredCulture { get; init; } = "en";
    public DateTime? EmployeeSignedUtc { get; init; }
    public string? EmployeeTypedName { get; init; }
    public string? EmployeeMethod { get; init; }
    public DateTime? EmployerSignedUtc { get; init; }
    public string? EmployerTypedName { get; init; }
    public string? EmployerMethod { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public byte[]? SignedFileHash { get; init; }
    public int EmployeeInitialled { get; init; }
    public DateTime? LastLinkUtc { get; init; }
    public string? LastLinkChannel { get; init; }

    public CopyStatus Status => EmployerSignedUtc is not null ? CopyStatus.Signed
        : EmployeeSignedUtc is not null ? CopyStatus.WaitingForEmployer : CopyStatus.WaitingForPerson;
}

/// <summary>The copy, its contract and the business, for signing and the signed copy (tenant.ContractSigning_Get, result 1).</summary>
public sealed record ContractCopyHead
{
    public int ContractSignerId { get; init; }
    public int ContractId { get; init; }
    public int EmployeeId { get; init; }
    public string? SignedFileKey { get; init; }
    public byte[]? SignedFileHash { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public string FileKey { get; init; } = "";
    public string FileName { get; init; } = "";
    public int FileSize { get; init; }
    public int PageCount { get; init; }
    public byte[] FileHash { get; init; } = [];
    public DateTime CreatedUtc { get; init; }
    public DateTime? ArchivedUtc { get; init; }
    public string FullName { get; init; } = "";
    public string? Email { get; init; }
    public string PreferredCulture { get; init; } = "en";
    public bool EmployeeArchived { get; init; }
    public string LegalName { get; init; } = "";
    public string JurisdictionCode { get; init; } = "";
    public string? LogoFileKey { get; init; }
    public string? LogoContentType { get; init; }
}

/// <summary>A page initialled by a party (result 2).</summary>
public sealed record ContractMark
{
    public int ContractInitialId { get; init; }
    public string Party { get; init; } = "";
    public int PageNumber { get; init; }
    public DateTime InitialledUtc { get; init; }
    public string Method { get; init; } = "";
    public string? InitialsText { get; init; }
    public string? MarkFileKey { get; init; }
    public byte[] MarkHash { get; init; } = [];
}

/// <summary>A party's signature (result 3), with how the person's link reached them and the journal entry.</summary>
public sealed record ContractPartySignature
{
    public int ContractSignatureId { get; init; }
    public string Party { get; init; } = "";
    public DateTime SignedUtc { get; init; }
    public string TypedName { get; init; } = "";
    public string NameEntry { get; init; } = "";
    public string Culture { get; init; } = "en";
    public byte[] DocumentHash { get; init; } = [];
    public string Method { get; init; } = "";
    public string? MarkFileKey { get; init; }
    public byte[]? MarkHash { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? UserName { get; init; }
    public string? UserEmail { get; init; }
    public string? LinkChannel { get; init; }
    public string? LinkSentTo { get; init; }
    public DateTime? LinkCreatedUtc { get; init; }
    public int? JournalSeq { get; init; }
    public byte[]? JournalEntryHash { get; init; }
}

/// <summary>Everything about one person's copy.</summary>
public sealed record ContractCopy(ContractCopyHead Head, IReadOnlyList<ContractMark> Marks, IReadOnlyList<ContractPartySignature> Signatures)
{
    public ContractPartySignature? SignatureOf(string party) => Signatures.FirstOrDefault(s => s.Party == party);
    public IReadOnlyList<ContractMark> MarksOf(string party) => Marks.Where(m => m.Party == party).OrderBy(m => m.PageNumber).ToList();

    public CopyStatus Status => SignatureOf(Party.Employer) is not null ? CopyStatus.Signed
        : SignatureOf(Party.Employee) is not null ? CopyStatus.WaitingForEmployer : CopyStatus.WaitingForPerson;

    /// <summary>The party whose turn it is, or null when every party signed.</summary>
    public string? Turn => Status switch
    {
        CopyStatus.WaitingForPerson => Party.Employee,
        CopyStatus.WaitingForEmployer => Party.Employer,
        _ => null,
    };
}

/// <summary>A contract signing link as found by its token (auth.ContractToken_Find).</summary>
public sealed record ContractLink
{
    public int ContractTokenId { get; init; }
    public int TenantId { get; init; }
    public int ContractSignerId { get; init; }
    public int EmployeeId { get; init; }
    public string Channel { get; init; } = "";
    public string? SentTo { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime ExpiresUtc { get; init; }
    public DateTime? UsedUtc { get; init; }
    /// <summary>ok, used (the person signed through it) or expired.</summary>
    public string Status { get; init; } = "";
}

/// <summary>A contract the owner uploaded, already saved in the file store.</summary>
public sealed record NewContract(
    string Title, string? Description, string FileKey, string FileName, int FileSize, int PageCount, byte[] FileHash,
    IReadOnlyCollection<int> EmployeeIds);

/// <summary>One email with a signing link, built by the web app (the token stays there; only its hash is stored).</summary>
public sealed record ContractLinkRequest(int ContractSignerId, string Token, string Subject, string HtmlBody, string TextBody);

/// <summary>A mark a party made (initials on a page, or a signature): drawn (saved file) or typed.</summary>
public sealed record SavedMark(string Method, string? FileKey, string? Text, byte[] Hash);

/// <summary>An email with the signed copy for one party (the web app writes it in that party's language).</summary>
public sealed record CopyEmail(string Party, string Subject, string HtmlBody, string TextBody, bool Attach);

/// <summary>An automatic reminder about a contract to sign that is due.</summary>
public sealed record DueContractReminder(int TenantId, int ContractSignerId, int EmployeeId, int ContractTokenId, int ReminderNumber)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private DueContractReminder() : this(0, 0, 0, 0, 0) { }
}

public enum ContractResult { Ok, NotFound, SignersInvalid, PageInvalid, NotYourTurn, PagesNotInitialled, FileChanged, AlreadySigned, NameRequired, PlanRequired }

/// <summary>Calls the contract procedures (roadmap #102). Rows are kept per business (AD-4, Row-Level Security).</summary>
public sealed class ContractData(SqlConnectionFactory connections)
{
    /// <summary>Days a link works, as for policies.</summary>
    public const int LinkValidDays = 30;

    private static ContractResult? Map(SqlException ex) => ex.Number switch
    {
        50160 => ContractResult.SignersInvalid,
        50161 => ContractResult.NotFound,
        50162 => ContractResult.PageInvalid,
        50163 => ContractResult.NotYourTurn,
        50164 => ContractResult.PagesNotInitialled,
        50165 => ContractResult.FileChanged,
        50166 => ContractResult.AlreadySigned,
        50167 => ContractResult.NameRequired,
        _ when Billing.BillingData.IsPlanRequired(ex) => ContractResult.PlanRequired,
        _ => null,
    };

    private static CommandDefinition Proc(string name, object parameters, CancellationToken cancellationToken) =>
        new(name, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

    public async Task<(ContractResult Result, int? ContractId)> CreateAsync(int tenantId, int actorUserId, NewContract contract, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(Proc("tenant.Contract_Create", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                contract.Title,
                contract.Description,
                contract.FileKey,
                contract.FileName,
                contract.FileSize,
                contract.PageCount,
                contract.FileHash,
                EmployeeIdsJson = JsonSerializer.Serialize(contract.EmployeeIds),
            }, cancellationToken));
            return (ContractResult.Ok, id);
        }
        catch (SqlException ex) when (Map(ex) is { } result)
        {
            return (result, null);
        }
    }

    public async Task<IReadOnlyList<ContractSummary>> ListAsync(int tenantId, bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<ContractSummary>(Proc("tenant.Contract_List",
            new { TenantId = tenantId, IncludeArchived = includeArchived }, cancellationToken))).AsList();
    }

    public async Task<ContractDetail?> GetAsync(int tenantId, int contractId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ContractDetail>(Proc("tenant.Contract_Get",
            new { TenantId = tenantId, ContractId = contractId }, cancellationToken));
    }

    /// <summary>Copies of one contract (<paramref name="contractId"/>), of one person (<paramref name="employeeId"/>), or all.</summary>
    public async Task<IReadOnlyList<ContractCopyRow>> CopiesAsync(int tenantId, int? contractId = null, int? employeeId = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<ContractCopyRow>(Proc("tenant.ContractSigner_List",
            new { TenantId = tenantId, ContractId = contractId, EmployeeId = employeeId }, cancellationToken))).AsList();
    }

    public async Task<bool> ArchiveAsync(int tenantId, int actorUserId, int contractId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(Proc("tenant.Contract_Archive",
            new { TenantId = tenantId, ActorUserId = actorUserId, ContractId = contractId }, cancellationToken)) == 1;
    }

    /// <summary>Emails the links; returns how many were queued.</summary>
    public async Task<(ContractResult Result, int Queued)> SendLinksAsync(
        int tenantId, int actorUserId, int contractId, IEnumerable<ContractLinkRequest> requests, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(requests.Select(r => new
        {
            signerId = r.ContractSignerId,
            tokenHash = Convert.ToHexString(LoginCodes.HashLinkToken(r.Token)),
            subject = r.Subject,
            html = r.HtmlBody,
            text = r.TextBody,
        }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var queued = await connection.QuerySingleAsync<int>(Proc("tenant.ContractLink_Send", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, ContractId = contractId, RequestsJson = json, ValidDays = LinkValidDays,
            }, cancellationToken));
            return (ContractResult.Ok, queued);
        }
        catch (SqlException ex) when (Map(ex) is { } result)
        {
            return (result, 0);
        }
    }

    /// <summary>A link shown to the owner as a link or QR code, for staff without an email address.</summary>
    public async Task<(ContractResult Result, DateTime? ExpiresUtc)> CreateLinkAsync(
        int tenantId, int actorUserId, int contractSignerId, string token, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var expires = await connection.QuerySingleAsync<DateTime>(Proc("tenant.ContractLink_Create", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, ContractSignerId = contractSignerId,
                TokenHash = LoginCodes.HashLinkToken(token), ValidDays = LinkValidDays,
            }, cancellationToken));
            return (ContractResult.Ok, expires);
        }
        catch (SqlException ex) when (Map(ex) is { } result)
        {
            return (result, null);
        }
    }

    public async Task<ContractLink?> FindLinkAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 200) return null;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ContractLink>(Proc("auth.ContractToken_Find",
            new { TokenHash = LoginCodes.HashLinkToken(token) }, cancellationToken));
    }

    public async Task<ContractCopy?> GetCopyAsync(int tenantId, int contractSignerId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(Proc("tenant.ContractSigning_Get",
            new { TenantId = tenantId, ContractSignerId = contractSignerId }, cancellationToken));
        var head = await results.ReadSingleOrDefaultAsync<ContractCopyHead>();
        var marks = (await results.ReadAsync<ContractMark>()).AsList();
        var signatures = (await results.ReadAsync<ContractPartySignature>()).AsList();
        return head is null ? null : new ContractCopy(head, marks, signatures);
    }

    /// <summary>A party initials one page. Initialling a page again keeps the first record.</summary>
    public async Task<(ContractResult Result, DateTime? InitialledUtc)> InitialAsync(
        int tenantId, int contractSignerId, string party, int? employeeId, int? userId, int pageNumber, SavedMark mark, int? contractTokenId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var row = await connection.QuerySingleAsync<(DateTime InitialledUtc, bool Recorded)>(Proc("tenant.ContractInitial_Record", new
            {
                TenantId = tenantId, ContractSignerId = contractSignerId, Party = party, EmployeeId = employeeId, UserId = userId,
                PageNumber = pageNumber, mark.Method, InitialsText = mark.Text, MarkFileKey = mark.FileKey, MarkHash = mark.Hash,
                ContractTokenId = contractTokenId,
            }, cancellationToken));
            return (ContractResult.Ok, row.InitialledUtc);
        }
        catch (SqlException ex) when (Map(ex) is { } result)
        {
            return (result, null);
        }
    }

    /// <summary>A party signs. <paramref name="documentHash"/>: the fingerprint of the file the page showed.</summary>
    public async Task<(ContractResult Result, int? ContractSignatureId)> SignAsync(
        int tenantId, int contractSignerId, string party, int? employeeId, int? userId, string typedName, string culture, byte[] documentHash,
        SavedMark mark, string? ipAddress, string? userAgent, int? contractTokenId, bool? employerSignedIn, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(Proc("tenant.ContractSignature_Record", new
            {
                TenantId = tenantId, ContractSignerId = contractSignerId, Party = party, EmployeeId = employeeId, UserId = userId,
                TypedName = typedName, Culture = culture, DocumentHash = documentHash, mark.Method, MarkFileKey = mark.FileKey,
                MarkHash = mark.Method == MarkMethod.Drawn ? mark.Hash : null, IpAddress = ipAddress,
                UserAgent = userAgent is { Length: > 500 } ua ? ua[..500] : userAgent, ContractTokenId = contractTokenId,
                EmployerSignedIn = employerSignedIn,
            }, cancellationToken));
            return (ContractResult.Ok, id);
        }
        catch (SqlException ex) when (Map(ex) is { } result)
        {
            return (result, null);
        }
    }

    /// <summary>Keeps the signed copy once every party signed. False when it was already kept.</summary>
    public async Task<bool> CompleteAsync(int tenantId, int contractSignerId, string signedFileKey, byte[] signedFileHash, int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(Proc("tenant.ContractSigner_Complete", new
        {
            TenantId = tenantId, ContractSignerId = contractSignerId, SignedFileKey = signedFileKey, SignedFileHash = signedFileHash,
            ActorUserId = actorUserId,
        }, cancellationToken)) == 1;
    }

    /// <summary>
    /// Queues the signed copy for the two parties: the person and the user who countersigned, never anyone else.
    /// <paramref name="downloadToken"/>: the person's download link when the file is too large to attach.
    /// </summary>
    public async Task<int> EmailCopyAsync(int tenantId, int contractSignerId, IEnumerable<CopyEmail> emails, string fileName, string? downloadToken,
        CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(emails.Select(e => new { party = e.Party, subject = e.Subject, html = e.HtmlBody, text = e.TextBody, attach = e.Attach }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(Proc("tenant.ContractCopy_Email", new
        {
            TenantId = tenantId, ContractSignerId = contractSignerId, EmailsJson = json, FileName = fileName,
            TokenHash = downloadToken is null ? null : LoginCodes.HashLinkToken(downloadToken), ValidDays = LinkValidDays,
        }, cancellationToken));
    }

    public async Task<IReadOnlyList<DueContractReminder>> ListDueRemindersAsync(DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<DueContractReminder>(Proc("ops.ContractReminder_ListDue", new { Now = nowUtc }, cancellationToken))).AsList();
    }

    /// <summary>Queues the reminders that still apply (every rule checked again). Returns how many were queued.</summary>
    public async Task<int> SendRemindersAsync(int tenantId, IEnumerable<(DueContractReminder Due, ContractLinkRequest Email)> reminders,
        CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(reminders.Select(r => new
        {
            ofTokenId = r.Due.ContractTokenId,
            number = r.Due.ReminderNumber,
            tokenHash = Convert.ToHexString(LoginCodes.HashLinkToken(r.Email.Token)),
            subject = r.Email.Subject,
            html = r.Email.HtmlBody,
            text = r.Email.TextBody,
        }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(Proc("tenant.ContractReminder_Send",
            new { TenantId = tenantId, RemindersJson = json, ValidDays = LinkValidDays }, cancellationToken));
    }
}

/// <summary>The binder's Contracts section (roadmap #102): each contract, its original's fingerprint, and who signed which copy when.</summary>
public static class ContractBinder
{
    public static IReadOnlyList<Binder.BinderContract> Sections(IReadOnlyList<ContractCopyRow> copies, Proof.ProofWords t, string culture) =>
        copies.Where(c => c.ContractArchivedUtc is null)
            .GroupBy(c => c.ContractId)
            .OrderByDescending(g => g.Key)
            .Select(g => new Binder.BinderContract(
                g.First().Title,
                t("BinderContractFingerprint", Proof.ProofText.Hex(g.First().FileHash)),
                g.OrderBy(c => c.FullName).Select(c => new Binder.BinderContractRow(
                    c.FullName,
                    c.EmployeeSignedUtc is { } person ? Proof.ProofWording.SignedText(person, culture) : t("ContractStatus_" + CopyStatus.WaitingForPerson),
                    c.EmployerSignedUtc is { } employer
                        ? $"{Proof.ProofWording.SignedText(employer, culture)} · {c.EmployerTypedName}"
                        : t("ContractStatus_" + (c.EmployeeSignedUtc is null ? CopyStatus.WaitingForPerson : CopyStatus.WaitingForEmployer)),
                    c.Status == CopyStatus.Signed)).ToList()))
            .ToList();
}
