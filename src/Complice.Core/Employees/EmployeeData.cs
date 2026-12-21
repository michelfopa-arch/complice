using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Complice.Core.Auth;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Employees;

public sealed record Employee
{
    public int EmployeeId { get; init; }
    public string FullName { get; init; } = "";
    public string? Email { get; init; }
    public string? JobTitle { get; init; }
    public string PreferredCulture { get; init; } = "en";
    public bool IsArchived { get; init; }
    /// <summary>Their first day; starts the new-hire deadlines. Null for employees added before it was asked.</summary>
    public DateTime? StartedOn { get; init; }
    /// <summary>The owner's answer when adding the person by hand (roadmap #87): false already working here, never a new
    /// hire; null when not asked (imported, or added before it was asked).</summary>
    public bool? AddedAsNewHire { get; init; }
    public int SignedCount { get; init; }
    public int PolicyCount { get; init; }
}

/// <summary>An active employee and where they stand on one policy in force.</summary>
/// <param name="PaperSignatureId">Set when the signature that counts was made on paper and recorded by the owner
/// (QA-002); the Paper* values then say when it was signed, who recorded it (a name, or null) and when. Null for an electronic signature.</param>
/// <param name="LastRequestedUtc">When Complice last emailed them a signing link.</param>
/// <param name="LastLinkUtc">When the owner was last shown a link for them to pass on (QA2-009): nothing was sent.</param>
/// <param name="LinkChannel">How the link behind the electronic signature reached them (roadmap #87): email, shown or
/// continue; null for signatures made before #87. <paramref name="LinkSentTo"/> is the address it was emailed to,
/// <paramref name="LinkCreatedBy"/> the name of the person who made it (null when the account has none).</param>
/// <param name="AcknowledgmentId">The electronic signature that counts, for its certificate (roadmap #93); null on paper or unsigned.</param>
public sealed record PolicySignature(
    int EmployeeId, string FullName, string? Email, string PreferredCulture, DateTime? SignedUtc, DateTime? LastRequestedUtc, bool QuizAnswered = false,
    int? PaperSignatureId = null, DateTime? PaperSignedOn = null, string? PaperRecordedBy = null, DateTime? PaperRecordedUtc = null, bool PaperHasFile = false,
    DateTime? LastLinkUtc = null, string? LinkChannel = null, string? LinkSentTo = null, DateTime? LinkCreatedUtc = null, string? LinkCreatedBy = null,
    int PaperSheetCount = 0, int? AcknowledgmentId = null)
{
    /// <summary>The paper signature was recorded from a combined sheet with other policies still counting (roadmap #87).</summary>
    public bool IsOnSheet => PaperSheetCount > 1;
    public bool IsOnPaper => SignedUtc is not null && PaperSignatureId is not null;
}

/// <summary>The scanned or photographed sheet of a paper signature (AD-8 file key).</summary>
public sealed record PaperSignatureFile(string FileKey, string FileName, string ContentType, byte[]? FileHash = null);

/// <summary>A signature on paper to record (QA-002). <paramref name="Culture"/>: the language of the text read.</summary>
public sealed record NewPaperSignature(int AdoptedPolicyId, int EmployeeId, DateOnly SignedOn, string Culture, PaperSignatureFile? File);

/// <summary>Why a signing link could not be made, or a paper signature recorded.</summary>
public enum SignatureActionStatus { Done, PolicyNotInForce, EmployeeInvalid, AlreadySigned, InvalidDate, PlanRequired }

public sealed record SignatureSummary(int Expected, int Signed);

/// <summary>One email to send with a per-person signing link (roadmap #87). The token itself never reaches the database.</summary>
/// <param name="IsPack">The email is a new hire's pack (simplify review 2026-12-16, change 3): sending it records the pack as sent.</param>
public sealed record SignatureRequest(int EmployeeId, string Token, string Subject, string HtmlBody, string TextBody, bool IsPack = false);

/// <summary>A short note to the business's owners in one language (roadmap #87): someone without an email address
/// asked for a new signing link.</summary>
public sealed record OwnerNote(string Culture, string Subject, string HtmlBody, string TextBody);

/// <summary>What "Ask for a new link" did (roadmap #87, slice G). The page says the same thing in every case.</summary>
public enum RenewOutcome { Sent, OwnersTold, Nothing, Limit }

public enum SaveEmployeeStatus{ Saved, NameRequired, EmailTaken, NotFound, InvalidDate }

public sealed record SaveEmployeeResult(SaveEmployeeStatus Status, int? EmployeeId = null);

/// <summary>One policy on the signing page (roadmap #87): to sign, signed through this link, or the policy of a
/// one-policy link made before #87.</summary>
public sealed record SigningPolicy
{
    public int AdoptedPolicyId { get; init; }
    public string TemplateCode { get; init; } = "";
    public int? TemplateVersionId { get; init; }
    public string ValuesJson { get; init; } = "{}";
    public DateTime AdoptedOn { get; init; }
    /// <summary>Set for a policy the business wrote itself (roadmap #40), with its text below.</summary>
    public int? OwnPolicyId { get; init; }
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string? BodyEn { get; init; }
    public string? BodyFr { get; init; }
    /// <summary>Roadmap #109: the PDF of an own policy that is a file; the signature records FileHash.</summary>
    public string? FileKey { get; init; }
    public string? FileName { get; init; }
    public int? PageCount { get; init; }
    public byte[]? FileHash { get; init; }
    public Policies.PolicyPdf? Pdf => Policies.PolicyPdf.Of(FileKey, FileName, PageCount, FileHash);
    /// <summary>The employee still has to sign it.</summary>
    public bool IsPending { get; init; }
    /// <summary>False when the business has adopted the policy again since (only for a one-policy link).</summary>
    public bool IsInForce { get; init; } = true;
    public bool SignedThroughLink { get; init; }
    /// <summary>When the employee's signature that counts was made, if any.</summary>
    public DateTime? SignedUtc { get; init; }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    public Dictionary<string, string?> Values =>
        JsonSerializer.Deserialize<Dictionary<string, string?>>(ValuesJson) ?? [];
}

/// <summary>What an employee sees on the signing page: who they are, the business, and the policies (roadmap #87).</summary>
/// <summary>
/// Roadmap #93, slice 3: the receipt email queued with a signature, to the person's address on file (none: not sent).
/// The receipt PDF is attached when it is sent, built from the signature.
/// </summary>
public sealed record SignatureReceiptEmail(string Subject, string HtmlBody, string TextBody, string? FromName, string FileName);

public sealed record SigningBundle
{
    public int TenantId { get; init; }
    public int EmployeeId { get; init; }
    /// <summary>Set for a one-policy link made before #87; null for a per-person link.</summary>
    public int? LinkPolicyId { get; init; }
    /// <summary>ok, used (for a per-person link: everything was signed) or expired.</summary>
    public string LinkStatus { get; init; } = "ok";
    /// <summary>The link's expiry date has passed (a used link says "used" whatever its date).</summary>
    public bool IsPastExpiry { get; init; }
    public string FullName { get; init; } = "";
    public string PreferredCulture { get; init; } = "en";
    public string LegalName { get; init; } = "";
    public string JurisdictionCode { get; init; } = "";
    /// <summary>The business's logo (roadmap #33), shown above the policy.</summary>
    public string? LogoFileKey { get; init; }
    public string? LogoContentType { get; init; }
    /// <summary>The name typed for the last signature through this link: the next policy of the link starts with it
    /// (NH-05: never the name the owner entered; the first policy starts empty).</summary>
    public string? LastTypedName { get; init; }
    /// <summary>Their first day and how they were added: a new hire sees their rights first (NH-03).</summary>
    public DateTime? StartedOn { get; init; }
    public bool? AddedAsNewHire { get; init; }
    public DateTime AddedUtc { get; init; }
    /// <summary>A later link was emailed to this person: the page of this one says to use the latest email (NH-02).</summary>
    public bool NewerLinkEmailed { get; init; }
    /// <summary>Roadmap #103: the day the "Your rights" step was done (opened through the link, or in Ontario recorded as
    /// given by the owner); null when not yet.</summary>
    public DateTime? RightsDoneOn { get; init; }
    /// <summary>The business closed its account (quality loop round 1): its links show only that, with nothing to do.</summary>
    public bool BusinessClosed { get; init; }
    /// <summary>In the suggested order (template order, then the business's own policies).</summary>
    public IReadOnlyList<SigningPolicy> Policies { get; init; } = [];
    /// <summary>Roadmap #39: the business's own trainings to take, then those completed through this link.</summary>
    public IReadOnlyList<Training.SigningTraining> Trainings { get; init; } = [];

    public bool IsPerPerson => LinkPolicyId is null;
    public IReadOnlyList<Training.SigningTraining> TrainingsToTake => Trainings.Where(t => t.IsPending).ToList();
    public IReadOnlyList<SigningPolicy> Pending => Policies.Where(p => p.IsPending).ToList();
    public IReadOnlyList<SigningPolicy> SignedThroughLink => Policies.Where(p => p.SignedThroughLink).ToList();
    /// <summary>The policy of a one-policy link; null for a per-person link.</summary>
    public SigningPolicy? LinkPolicy => Policies.FirstOrDefault(p => p.AdoptedPolicyId == LinkPolicyId);

    /// <summary>
    /// A new hire (<see cref="NewHireData.IsNewHire"/>) still within the poster's 30 days on <paramref name="today"/>:
    /// the signing page shows their rights first (NH-03), whether the link came by email, text or QR code.
    /// </summary>
    public bool ShowsRights(DateOnly today) =>
        StartedOn is { } started
        && NewHireData.IsNewHire(new NewHire { StartedOn = started, AddedUtc = AddedUtc, AddedAsNewHire = AddedAsNewHire })
        && today <= DateOnly.FromDateTime(started).AddDays(NewHireData.EsaPosterDays);
}

public enum SignStatus
{
    Signed, LinkInvalid, NameRequired, QuizNotPassed,
    /// <summary>This employee's signature of the policy already counts (another tab): nothing was added.</summary>
    AlreadySigned,
    /// <summary>The text changed while the person was reading: nothing was added.</summary>
    TextChanged,
}

internal sealed record SigningLink(int SigningTokenId, int TenantId, int EmployeeId, int? AdoptedPolicyId, DateTime? UsedUtc, DateTime ExpiresUtc, string? Channel, string Status);

/// <summary>A policy someone still has to sign (tenant.fn_PendingSignatures).</summary>
public sealed record PendingSignature(int EmployeeId, int AdoptedPolicyId)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private PendingSignature() : this(0, 0) { }
}

/// <summary>One person with policies still to sign, on the page "Signatures by person" (roadmap #87).</summary>
/// <param name="Email">Null: no email address; the page offers a QR code or a combined sign-off sheet instead.</param>
/// <param name="LastEmailedUtc">When Complice last emailed them a signing link (sent by the owner, a reminder or a renewal).</param>
/// <param name="LastShownUtc">When the owner was last shown a link for them, to text or show as a QR code.</param>
/// <param name="LastRequestedUtc">When a link was last emailed at the owner's request (not a reminder or a renewal).</param>
/// <param name="Reminders">Automatic reminders of the latest link the owner emailed (slice G).</param>
/// <param name="LastRemindedUtc">When the last of those reminders went.</param>
public sealed record PersonToSign(
    int EmployeeId, string FullName, string? Email, string PreferredCulture, int Pending, DateTime? LastEmailedUtc, DateTime? LastShownUtc,
    DateTime? LastRequestedUtc, int Reminders, DateTime? LastRemindedUtc)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private PersonToSign() : this(0, "", null, "en", 0, null, null, null, 0, null) { }

    /// <summary>The policies they have to sign, in the list's order.</summary>
    public IReadOnlyList<PendingPolicyTitle> Policies { get; init; } = [];

    /// <summary>When the newest of the policies they have to sign was adopted (QA pre-pilot M-01).</summary>
    public DateTime? NewestPolicyUtc { get; init; }

    /// <summary>
    /// QA pre-pilot M-01: something they have to sign was adopted (or adopted again) after the last link Complice emailed
    /// them, so that email did not list it: a new email is not the same email twice. False when never emailed.
    /// </summary>
    public bool HasNewSinceLastEmail => LastEmailedUtc is { } emailed && NewestPolicyUtc is { } newest && newest > emailed;

    /// <summary>
    /// "Signatures by person" starts this person unchecked: emailed within the last <paramref name="recentHours"/> hours,
    /// and nothing to sign was adopted since, so the email would be the same (QA pre-pilot M-01).
    /// </summary>
    public bool EmailedRecentlyWithNothingNew(DateTime nowUtc, int recentHours) =>
        LastEmailedUtc is { } emailed && emailed > nowUtc.AddHours(-recentHours) && !HasNewSinceLastEmail;

    /// <summary>Who "Send for signature" emails right after someone is added (timed test 2026-12-18, QT18-01): the person
    /// added first, then everyone else with an address still waiting for an email.</summary>
    public static IReadOnlyList<PersonToSign> StillWaiting(IReadOnlyList<PersonToSign> people, int addedId, DateTime nowUtc, int recentHours) =>
        people.Where(p => p.Email is not null && (p.EmployeeId == addedId || !p.EmailedRecentlyWithNothingNew(nowUtc, recentHours)))
            .OrderByDescending(p => p.EmployeeId == addedId).ToList();
}

/// <summary>A policy one person still has to sign, with its title in each language.</summary>
public sealed record PendingPolicyTitle(int EmployeeId, int AdoptedPolicyId, string TitleEn, string TitleFr)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private PendingPolicyTitle() : this(0, 0, "", "") { }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
}

/// <summary>One person's combined sign-off sheet to record (roadmap #87): the policies initialled, one date, one
/// language, and an optional scan shared by every record.</summary>
public sealed record NewPaperSheet(int EmployeeId, IReadOnlyList<int> AdoptedPolicyIds, DateOnly SignedOn, string Culture, PaperSignatureFile? File);

/// <summary>Employees, signature requests and signatures (AD-7, AD-9).</summary>
public sealed class EmployeeData(SqlConnectionFactory connections)
{
    private const int NameRequiredError = 50023;
    private const int EmailTakenError = 50050;
    private const int NotFoundError = 50051;
    private const int LinkInvalidError = 50053;
    private const int QuizNotPassedError = 50054;
    private const int InvalidDateError = 50031;
    private const int PolicyNotInForceError = 50052;
    private const int SignatureEmployeeInvalidError = 50055;
    private const int AlreadySignedError = 50056;
    private const int RenewLimitError = 50124;

    /// <summary>Days a signing link works, emailed or copied.</summary>
    public const int LinkValidDays = 30;

    public async Task<IReadOnlyList<Employee>> ListAsync(int tenantId, bool includeArchived = false, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = await connection.QueryAsync<Employee>(new CommandDefinition(
            "tenant.Employee_List", new { TenantId = tenantId, IncludeArchived = includeArchived },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>Adds an employee (<paramref name="employeeId"/> null) or changes one.</summary>
    /// <param name="addedAsNewHire">The owner's answer when adding by hand (roadmap #87): true a new hire, false already
    /// working here (never a new hire). Null keeps what was saved.</param>
    /// <param name="doubleClickSeconds">Adding by hand (LR3-02): the same person added this many seconds ago is the same form
    /// sent twice; their id is returned and nothing is added. Null for an import.</param>
    public async Task<SaveEmployeeResult> SaveAsync(
        int tenantId, int? employeeId, string fullName, string? email, string? jobTitle, string culture, DateOnly? startedOn = null,
        CancellationToken cancellationToken = default, bool? addedAsNewHire = null, int? doubleClickSeconds = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.Employee_Save", new
            {
                TenantId = tenantId, EmployeeId = employeeId, FullName = fullName, Email = email, JobTitle = jobTitle, PreferredCulture = culture,
                StartedOn = startedOn?.ToDateTime(TimeOnly.MinValue), AddedAsNewHire = addedAsNewHire, DoubleClickSeconds = doubleClickSeconds,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SaveEmployeeResult(SaveEmployeeStatus.Saved, id);
        }
        catch (SqlException ex) when (ex.Number is NameRequiredError or EmailTakenError or NotFoundError or InvalidDateError)
        {
            return new SaveEmployeeResult(ex.Number switch
            {
                NameRequiredError => SaveEmployeeStatus.NameRequired,
                EmailTakenError => SaveEmployeeStatus.EmailTaken,
                InvalidDateError => SaveEmployeeStatus.InvalidDate,
                _ => SaveEmployeeStatus.NotFound,
            });
        }
    }

    public async Task<bool> SetArchivedAsync(
        int tenantId, int employeeId, bool isArchived, CancellationToken cancellationToken = default, int? actorUserId = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.Employee_SetArchived",
                new { TenantId = tenantId, EmployeeId = employeeId, IsArchived = isArchived, ActorUserId = actorUserId },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return true;
        }
        catch (SqlException ex) when (ex.Number == NotFoundError)
        {
            return false;
        }
    }

    /// <summary>The policy in force for a template (null if never adopted) and each active employee's signature.</summary>
    public async Task<(int? AdoptedPolicyId, IReadOnlyList<PolicySignature> Employees)> SignaturesForPolicyAsync(
        int tenantId, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "tenant.Signature_ListForPolicy", new { TenantId = tenantId, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var policyId = await results.ReadSingleOrDefaultAsync<int?>();
        var employees = (await results.ReadAsync<PolicySignature>()).AsList();
        return (policyId, employees);
    }

    public async Task<SignatureSummary> SummaryAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<SignatureSummary>(new CommandDefinition(
            "tenant.Signature_Summary", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Emails each person one link for every policy they have to sign (roadmap #87). Returns how many were
    /// queued. <paramref name="adoptedPolicyId"/>: only people who have that policy to sign (the policy page's button).
    /// <paramref name="skipEmailedAfterUtc"/>: people emailed a link after this time (when the "Send all" page was shown)
    /// are skipped, so a double click sends nothing twice. Throws <see cref="Billing.PlanRequiredException"/> on the free plan.</summary>
    public async Task<int> RequestSignaturesAsync(
        int tenantId, int actorUserId, int? adoptedPolicyId, IEnumerable<SignatureRequest> requests, CancellationToken cancellationToken = default,
        DateTime? skipEmailedAfterUtc = null)
    {
        var json = JsonSerializer.Serialize(requests.Select(r => new
        {
            employeeId = r.EmployeeId,
            tokenHash = Convert.ToHexString(LoginCodes.HashLinkToken(r.Token)),
            subject = r.Subject,
            html = r.HtmlBody,
            text = r.TextBody,
            isPack = r.IsPack,
        }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            return await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.SigningBundle_Send", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, AdoptedPolicyId = adoptedPolicyId, RequestsJson = json, ValidDays = LinkValidDays,
                SkipEmailedAfterUtc = skipEmailedAfterUtc,
            },commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (Billing.BillingData.IsPlanRequired(ex))
        {
            throw new Billing.PlanRequiredException();
        }
    }

    /// <summary>
    /// Makes one employee's per-person signing link without emailing it (QA-002, roadmap #87), for the owner to text or
    /// show as a QR code. It covers every policy they have to sign. <paramref name="adoptedPolicyId"/>: the policy the
    /// owner asked from, which must still be theirs to sign; null: anything pending. <paramref name="token"/> is the
    /// secret in the link; only its hash reaches the database. Earlier links keep working.
    /// </summary>
    public async Task<(SignatureActionStatus Status, DateTime? ExpiresUtc)> CreateSigningLinkAsync(
        int tenantId, int actorUserId, int? adoptedPolicyId, int employeeId, string token, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var expires = await connection.QuerySingleAsync<DateTime>(new CommandDefinition("tenant.SigningLink_Create", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, AdoptedPolicyId = adoptedPolicyId, EmployeeId = employeeId,
                TokenHash = LoginCodes.HashLinkToken(token), ValidDays = LinkValidDays,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return (SignatureActionStatus.Done, DateTime.SpecifyKind(expires, DateTimeKind.Utc));
        }
        catch (SqlException ex) when (ActionStatus(ex) is { } status)
        {
            return (status, null);
        }
    }

    /// <summary>Records a signature on paper (QA-002); it then counts like a signature made through a link.</summary>
    public async Task<SignatureActionStatus> RecordPaperSignatureAsync(
        int tenantId, int actorUserId, NewPaperSignature paper, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.PaperSignature_Record", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, paper.AdoptedPolicyId, paper.EmployeeId,
                SignedOn = paper.SignedOn.ToDateTime(TimeOnly.MinValue), paper.Culture,
                paper.File?.FileKey, paper.File?.FileName, paper.File?.ContentType, paper.File?.FileHash,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return SignatureActionStatus.Done;
        }
        catch (SqlException ex) when (ActionStatus(ex) is { } status)
        {
            return status;
        }
    }

    /// <summary>
    /// Records one person's combined sign-off sheet (roadmap #87): one paper signature per policy initialled, sharing one
    /// sheet id and one scan. All or nothing: when one policy fails a check (adopted again since, already signed, a date
    /// before its adoption), nothing is recorded. Returns how many were recorded.
    /// </summary>
    public async Task<(SignatureActionStatus Status, int Recorded)> RecordPaperSheetAsync(
        int tenantId, int actorUserId, NewPaperSheet sheet, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var result = await connection.QuerySingleAsync<(Guid SheetId, int Recorded)>(new CommandDefinition("tenant.PaperSignature_RecordSheet", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, sheet.EmployeeId,
                SignedOn = sheet.SignedOn.ToDateTime(TimeOnly.MinValue), sheet.Culture,
                AdoptedPolicyIdsJson = JsonSerializer.Serialize(sheet.AdoptedPolicyIds),
                sheet.File?.FileKey, sheet.File?.FileName, sheet.File?.ContentType, sheet.File?.FileHash,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return (SignatureActionStatus.Done, result.Recorded);
        }
        catch (SqlException ex) when (ActionStatus(ex) is { } status)
        {
            return (status, 0);
        }
    }

    /// <summary>Marks a paper signature recorded by mistake as removed; with <paramref name="wholeSheet"/>, every record
    /// made from the same combined sheet (roadmap #87). False when there was none to remove.</summary>
    public async Task<bool> RemovePaperSignatureAsync(
        int tenantId, int actorUserId, int paperSignatureId, CancellationToken cancellationToken = default, bool wholeSheet = false)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.PaperSignature_Remove",
            new { TenantId = tenantId, ActorUserId = actorUserId, PaperSignatureId = paperSignatureId, WholeSheet = wholeSheet },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) > 0;
    }

    /// <summary>Everyone with policies still to sign, with those policies, for "Signatures by person" (roadmap #87).</summary>
    public async Task<IReadOnlyList<PersonToSign>> PeopleToSignAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition("tenant.PendingSignature_ByPerson",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var people = (await results.ReadAsync<PersonToSign>()).AsList();
        var policies = (await results.ReadAsync<PendingPolicyTitle>()).ToLookup(p => p.EmployeeId);
        return people.Select(p => p with { Policies = policies[p.EmployeeId].ToList() }).ToList();
    }

    /// <summary>The signed sheet of a paper signature of this business; null when there is none.</summary>
    public async Task<PaperSignatureFile?> GetPaperSignatureFileAsync(int tenantId, int paperSignatureId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<PaperSignatureFile>(new CommandDefinition("tenant.PaperSignature_GetFile",
            new { TenantId = tenantId, PaperSignatureId = paperSignatureId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private static SignatureActionStatus? ActionStatus(SqlException ex) => ex.Number switch
    {
        PolicyNotInForceError => SignatureActionStatus.PolicyNotInForce,
        SignatureEmployeeInvalidError => SignatureActionStatus.EmployeeInvalid,
        AlreadySignedError => SignatureActionStatus.AlreadySigned,
        InvalidDateError => SignatureActionStatus.InvalidDate,
        _ when Billing.BillingData.IsPlanRequired(ex) => SignatureActionStatus.PlanRequired,
        _ => null,
    };

    /// <summary>Every policy someone still has to sign, for the emails (roadmap #87).</summary>
    public async Task<IReadOnlyList<PendingSignature>> PendingAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PendingSignature>(new CommandDefinition("tenant.PendingSignature_List", new { TenantId = tenantId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>
    /// Finds a signing link. Two steps: the token (no business yet), then the page on a connection
    /// for the token's business only (AD-4). Null when the token does not exist.
    /// </summary>
    public async Task<SigningBundle?> GetSigningBundleAsync(string token, CancellationToken cancellationToken = default)
    {
        SigningLink? link;
        await using (var connection = await connections.OpenAsync(cancellationToken))
        {
            link = await connection.QuerySingleOrDefaultAsync<SigningLink>(new CommandDefinition(
                "auth.SigningToken_Find", new { TokenHash = LoginCodes.HashLinkToken(token) },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        if (link is null) return null;

        await using var tenantConnection = await connections.OpenForTenantAsync(link.TenantId, cancellationToken);
        using var results = await tenantConnection.QueryMultipleAsync(new CommandDefinition(
            "tenant.SigningBundle_Get", new { link.TenantId, link.EmployeeId, link.SigningTokenId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var bundle = await results.ReadSingleOrDefaultAsync<SigningBundle>();
        var policies = (await results.ReadAsync<SigningPolicy>()).AsList();
        var trainings = (await results.ReadAsync<Training.SigningTraining>()).AsList();   // roadmap #39
        return bundle is null ? null : bundle with
        {
            TenantId = link.TenantId, EmployeeId = link.EmployeeId, LinkPolicyId = link.AdoptedPolicyId, LinkStatus = link.Status,
            IsPastExpiry = DateTime.SpecifyKind(link.ExpiresUtc, DateTimeKind.Utc) <= DateTime.UtcNow, Policies = policies,
            // A one-policy link made before #87 deals with its policy only.
            Trainings = link.AdoptedPolicyId is null ? trainings : [],
        };
    }

    /// <summary>
    /// Records the signature of one policy for the exact text shown (<paramref name="documentText"/>, hashed here).
    /// <paramref name="adoptedPolicyId"/>: the policy signed; required for a per-person link, optional for a one-policy
    /// link made before #87. <paramref name="shownHash"/>: the hash of the text the page showed; when it is not the hash
    /// of <paramref name="documentText"/>, nothing is recorded (<see cref="SignStatus.TextChanged"/>).
    /// </summary>
    public async Task<SignStatus> SignAsync(
        int tenantId, string token, string typedName, string culture, string documentText, string? ipAddress, string? userAgent,
        IReadOnlyDictionary<string, string>? quizAnswers = null, int? adoptedPolicyId = null, byte[]? shownHash = null,
        CancellationToken cancellationToken = default, bool? employerSignedIn = null, string? nameEntry = null, byte[]? documentHash = null,
        SignatureReceiptEmail? receipt = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var result = await connection.QuerySingleAsync<string>(new CommandDefinition("tenant.Acknowledgment_Sign", new
            {
                TenantId = tenantId,
                TokenHash = LoginCodes.HashLinkToken(token),
                TypedName = typedName,
                Culture = culture,
                // Roadmap #109: a PDF policy is signed as its file: the hash given is the file's SHA-256.
                DocumentHash = documentHash ?? HashDocument(documentText),
                IpAddress = ipAddress,
                UserAgent = userAgent,
                QuizAnswers = quizAnswers is null ? null : JsonSerializer.Serialize(quizAnswers),
                AdoptedPolicyId = adoptedPolicyId,
                ShownHash = shownHash,
                EmployerSignedIn = employerSignedIn,
                NameEntry = nameEntry,
                ReceiptSubject = receipt?.Subject,
                ReceiptHtml = receipt?.HtmlBody,
                ReceiptText = receipt?.TextBody,
                ReceiptFromName = receipt?.FromName,
                ReceiptFileName = receipt?.FileName,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return result switch
            {
                "already" => SignStatus.AlreadySigned,
                "changed" => SignStatus.TextChanged,
                _ => SignStatus.Signed,
            };
        }
        catch (SqlException ex) when (ex.Number is LinkInvalidError or NameRequiredError or QuizNotPassedError)
        {
            return ex.Number switch
            {
                LinkInvalidError => SignStatus.LinkInvalid,
                QuizNotPassedError => SignStatus.QuizNotPassed,
                _ => SignStatus.NameRequired,
            };
        }
    }

    /// <summary>
    /// "Continue with the rest" after signing through a one-policy link made before #87: makes a per-person link for
    /// the same person. <paramref name="newToken"/> is its secret; only its hash is stored. False when the old link
    /// cannot lead on (unknown, past its date, archived employee, nothing left to sign).
    /// </summary>
    public async Task<bool> ContinueAsync(int tenantId, string oldToken, string newToken, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.SigningLink_Continue", new
        {
            TenantId = tenantId, OldTokenHash = LoginCodes.HashLinkToken(oldToken), NewTokenHash = LoginCodes.HashLinkToken(newToken),
            ValidDays = LinkValidDays,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken)) == 1;
    }

    /// <summary>
    /// "Ask for a new link" from an expired link (roadmap #87, slice G). With an email address on file, emails
    /// <paramref name="request"/> (built for this person with a new token) to that address; without one, queues
    /// <paramref name="ownerNotes"/> to the business's owners. Only an expired, unused link of an active person with
    /// something to sign can be renewed. Limits: 1 an hour and 3 a day per person with an email, 1 a day without.
    /// </summary>
    public async Task<RenewOutcome> RenewLinkAsync(
        int tenantId, string oldToken, SignatureRequest? request, IEnumerable<OwnerNote> ownerNotes, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("tenant.SigningLink_Renew", new
            {
                TenantId = tenantId,
                OldTokenHash = LoginCodes.HashLinkToken(oldToken),
                NewTokenHash = request is null ? null : LoginCodes.HashLinkToken(request.Token),
                request?.Subject,
                Html = request?.HtmlBody,
                Text = request?.TextBody,
                OwnerNotesJson = JsonSerializer.Serialize(ownerNotes.Select(n => new { culture = n.Culture, subject = n.Subject, html = n.HtmlBody, text = n.TextBody })),
                ValidDays = LinkValidDays,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return outcome switch { "sent" => RenewOutcome.Sent, "owners" => RenewOutcome.OwnersTold, _ => RenewOutcome.Nothing };
        }
        catch (SqlException ex) when (ex.Number == RenewLimitError)
        {
            return RenewOutcome.Limit;
        }
    }

    /// <summary>SHA-256 of the document text as UTF-8: the fingerprint kept with each signature.</summary>
    public static byte[] HashDocument(string documentText) => Proof.ProofText.Hash(documentText);
}
