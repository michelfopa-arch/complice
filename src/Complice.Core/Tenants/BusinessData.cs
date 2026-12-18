using System.Data;
using System.Text.Json;
using Complice.Core.Auth;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Tenants;

public sealed record ProfileOption(string QuestionCode, string OptionCode, int SortOrder, string LabelEn, string LabelFr)
{
    public string Label(string culture) => culture == "fr" ? LabelFr : LabelEn;
}

/// <summary>A setup question, with its texts in both languages (AD-15) and its options.</summary>
public sealed record ProfileQuestion(
    string QuestionCode, int SortOrder, string TextEn, string TextFr, string? HintEn, string? HintFr, string WhyEn, string WhyFr)
{
    public IReadOnlyList<ProfileOption> Options { get; init; } = [];

    public string Text(string culture) => culture == "fr" ? TextFr : TextEn;
    public string? Hint(string culture) => culture == "fr" ? HintFr : HintEn;
    public string Why(string culture) => culture == "fr" ? WhyFr : WhyEn;
}

/// <summary>A business and its setup answers (question code → option code).</summary>
public sealed record BusinessProfile(
    int TenantId, string JurisdictionCode, string JurisdictionNameEn, string JurisdictionNameFr,
    string LegalName, string PreferredCulture, bool RemindersEnabled = true, Guid PublicId = default,
    string? LogoFileKey = null, string? LogoContentType = null, DateTime CreatedUtc = default, bool StaffRemindersEnabled = true,
    bool IsTest = false)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private BusinessProfile() : this(0, "", "", "", "", "en") { }

    public IReadOnlyDictionary<string, string> Answers { get; init; } = new Dictionary<string, string>();

    public string JurisdictionName(string culture) => culture == "fr" ? JurisdictionNameFr : JurisdictionNameEn;

    /// <summary>AD-16: v1 covers only businesses whose employees all work in the one province.</summary>
    public bool AllEmployeesInJurisdiction =>
        Answers.TryGetValue(ProfileQuestionCodes.AllInProvince, out var answer) && answer == "yes";
}

public static class ProfileQuestionCodes
{
    public const string AllInProvince = "all_in_province";
}

public enum CreateBusinessStatus { Created, UserHasBusiness, JurisdictionNotOpen, Incomplete, NameRequired, ClientLimit, PracticeRequired }

public sealed record CreateBusinessResult(CreateBusinessStatus Status, SignedInUser? User = null);

public enum SaveBusinessStatus { Saved, Incomplete, NameRequired, NotFound }

/// <summary>Calls the setup procedures in [rules] and [tenant] (AD-3, AD-16).</summary>
public sealed class BusinessData(SqlConnectionFactory connections)
{
    private const int UserHasBusinessError = 50020;
    private const int JurisdictionNotOpenError = 50021;
    private const int IncompleteError = 50022;
    private const int NameRequiredError = 50023;
    private const int NotFoundError = 50024;
    private const int ClientLimitError = 50094;
    private const int PracticeRequiredError = 50096;

    /// <summary>The setup questions of a jurisdiction. None when the jurisdiction is not open.</summary>
    public async Task<IReadOnlyList<ProfileQuestion>> ListQuestionsAsync(string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "rules.ProfileQuestion_List", new { JurisdictionCode = jurisdictionCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));

        var questions = (await results.ReadAsync<ProfileQuestion>()).AsList();
        var options = (await results.ReadAsync<ProfileOption>()).ToLookup(o => o.QuestionCode);
        return questions.Select(q => q with { Options = options[q.QuestionCode].ToList() }).ToList();
    }

    /// <summary>
    /// Creates the user's business. On success the returned user carries the new TenantId. With <paramref name="asClient"/>
    /// an accountant sets up a client of their practice instead (roadmap #24), which then opens for them.
    /// </summary>
    public async Task<CreateBusinessResult> CreateAsync(
        int userId, string jurisdictionCode, string legalName, string culture,
        IReadOnlyDictionary<string, string> answers, CancellationToken cancellationToken = default, bool asClient = false,
        string? heardFrom = null)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        try
        {
            var user = await connection.QuerySingleAsync<SignedInUser>(new CommandDefinition(
                "tenant.Tenant_Create", new
                {
                    UserId = userId,
                    JurisdictionCode = jurisdictionCode,
                    LegalName = legalName,
                    PreferredCulture = culture,
                    AnswersJson = ToJson(answers),
                    AsClient = asClient,
                    Practices.MaxClients,
                    HeardFrom = asClient ? null : Tenants.HeardFrom.Clean(heardFrom),
                }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new CreateBusinessResult(CreateBusinessStatus.Created, user);
        }
        catch (SqlException ex) when (ex.Number is >= UserHasBusinessError and <= NameRequiredError or ClientLimitError or PracticeRequiredError)
        {
            return new CreateBusinessResult(ex.Number switch
            {
                ClientLimitError => CreateBusinessStatus.ClientLimit,
                PracticeRequiredError => CreateBusinessStatus.PracticeRequired,
                UserHasBusinessError => CreateBusinessStatus.UserHasBusiness,
                JurisdictionNotOpenError => CreateBusinessStatus.JurisdictionNotOpen,
                IncompleteError => CreateBusinessStatus.Incomplete,
                _ => CreateBusinessStatus.NameRequired,
            });
        }
    }

    /// <summary>The business and its answers, or null when it is not found for this tenant.</summary>
    public async Task<BusinessProfile?> GetAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "tenant.TenantProfile_Get", new { TenantId = tenantId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));

        var profile = await results.ReadSingleOrDefaultAsync<BusinessProfile>();
        var answers = (await results.ReadAsync<(string QuestionCode, string OptionCode)>())
            .ToDictionary(a => a.QuestionCode, a => a.OptionCode);
        return profile is null ? null : profile with { Answers = answers };
    }

    /// <summary>
    /// Sets the business's logo (roadmap #33) or removes it (<paramref name="fileKey"/> null). Returns false when the
    /// user does not open this business; otherwise the key of the file it replaced, for the caller to delete.
    /// </summary>
    public async Task<(bool Saved, string? OldFileKey)> SaveLogoAsync(
        int tenantId, int actorUserId, string? fileKey, string? contentType, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var old = await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
                "tenant.TenantLogo_Save", new { TenantId = tenantId, ActorUserId = actorUserId, FileKey = fileKey, ContentType = contentType },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return (true, old);
        }
        catch (SqlException ex) when (ex.Number == NotFoundError)
        {
            return (false, null);
        }
    }

    public async Task<SaveBusinessStatus> SaveAsync(
        int tenantId, int actorUserId, string legalName, IReadOnlyDictionary<string, string> answers,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "tenant.TenantProfile_Save", new
                {
                    TenantId = tenantId,
                    ActorUserId = actorUserId,
                    LegalName = legalName,
                    AnswersJson = ToJson(answers),
                }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return SaveBusinessStatus.Saved;
        }
        catch (SqlException ex) when (ex.Number is IncompleteError or NameRequiredError or NotFoundError)
        {
            return ex.Number switch
            {
                IncompleteError => SaveBusinessStatus.Incomplete,
                NameRequiredError => SaveBusinessStatus.NameRequired,
                _ => SaveBusinessStatus.NotFound,
            };
        }
    }

    /// <summary>Turns the weekly reminder email on or off. False when the business is not found.</summary>
    /// <summary>
    /// The optional "How did you hear about Complice?" (roadmap #57), asked once after the first policy (simplify review
    /// 2026-12-16, change 9). With <paramref name="heardFrom"/> (a <see cref="HeardFrom.Codes"/> code), records it when
    /// nothing is recorded yet. True while the question is still open (owned business, no answer).
    /// </summary>
    public async Task<bool> HeardFromAsync(int tenantId, string? heardFrom = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "tenant.Tenant_HeardFrom", new { TenantId = tenantId, HeardFrom = Tenants.HeardFrom.Clean(heardFrom) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task<bool> SetRemindersAsync(int tenantId, bool enabled, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "tenant.Tenant_SetReminders", new { TenantId = tenantId, Enabled = enabled },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return true;
        }
        catch (SqlException ex) when (ex.Number == NotFoundError)
        {
            return false;
        }
    }

    /// <summary>Turns the automatic reminders to staff on or off (roadmap #87, slice G). False when the business is not found.</summary>
    public async Task<bool> SetStaffRemindersAsync(int tenantId, bool enabled, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "tenant.Tenant_SetStaffReminders", new { TenantId = tenantId, Enabled = enabled },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return true;
        }
        catch (SqlException ex) when (ex.Number == NotFoundError)
        {
            return false;
        }
    }

    private static string ToJson(IReadOnlyDictionary<string, string> answers) =>
        JsonSerializer.Serialize(answers.Select(a => new { q = a.Key, o = a.Value }));
}
