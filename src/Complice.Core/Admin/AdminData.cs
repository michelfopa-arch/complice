using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Admin;

/// <summary>Who may open the admin page: the sign-in emails of the people who run Complice. Set in user secrets or
/// app settings (Operator:Emails:0), never in git.</summary>
public sealed class OperatorOptions
{
    public const string SectionName = "Operator";

    public string[] Emails { get; set; } = [];

    /// <summary>Operator:SignInMethod value that accepts any way of signing in (the emailed code included).</summary>
    public const string AnyMethod = "Any";

    /// <summary>
    /// How the operator must have signed in to open the admin page: "Microsoft" (the default: the operator's Microsoft
    /// account, with its own second factor), "Google", or <see cref="AnyMethod"/> (laptops, appsettings.Development.json;
    /// on Azure only as a way back in, Operator__SignInMethod=Any).
    /// </summary>
    public string SignInMethod { get; set; } = SignInMethods.Microsoft;

    public bool IsOperator(string? email) =>
        email is not null && Emails.Any(e => string.Equals(e.Trim(), email, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The sign-in method the admin page requires, or null when any is accepted: <see cref="AnyMethod"/> or no value, or
    /// a provider that this app has not configured (its button does not exist, so requiring it would lock the operator
    /// out; the app then logs an error at start, which is emailed to the operator).
    /// </summary>
    public string? RequiredMethod(Func<string, bool> providerEnabled)
    {
        var method = SignInMethod?.Trim();
        if (string.IsNullOrEmpty(method) || string.Equals(method, AnyMethod, StringComparison.OrdinalIgnoreCase)) return null;
        return providerEnabled(method) ? method : null;
    }

    /// <summary>The required method is set but its provider is not configured here: any method is accepted.</summary>
    public bool RequiredMethodMissing(Func<string, bool> providerEnabled)
    {
        var method = SignInMethod?.Trim();
        return Emails.Length > 0 && !string.IsNullOrEmpty(method) && !string.Equals(method, AnyMethod, StringComparison.OrdinalIgnoreCase)
            && !providerEnabled(method);
    }

    /// <summary>The admin page opens: an operator email, signed in with the required method.</summary>
    public bool MayOpenAdmin(string? email, string? signInMethod, Func<string, bool> providerEnabled) =>
        IsOperator(email)
        && (RequiredMethod(providerEnabled) is not { } required || string.Equals(signInMethod, required, StringComparison.OrdinalIgnoreCase));
}

/// <summary>How a session was opened, kept in the sign-in cookie.</summary>
public static class SignInMethods
{
    /// <summary>The emailed code or link.</summary>
    public const string Email = "Email";
    public const string Google = "Google";
    public const string Microsoft = "Microsoft";
}

public sealed record AdminOverview(
    int Businesses, int Paid, int Trial, int Free, int NewThisWeek, int Closing, int Users,
    int FailedEmails, int WaitingEmails, int NewMessages, int NewSuggestions, int Subscribers);

public sealed record AdminBusiness
{
    public int TenantId { get; init; }
    public string LegalName { get; init; } = "";
    public string JurisdictionCode { get; init; } = "";
    public DateTime CreatedUtc { get; init; }
    public string Access { get; init; } = "";
    public DateTime TrialEndsUtc { get; init; }
    public string? PlanCode { get; init; }
    public string? SubscriptionStatus { get; init; }
    public string? OwnerEmail { get; init; }
    public int Users { get; init; }
    public int Employees { get; init; }
    public DateTime? LastSignInUtc { get; init; }
    public DateTime? ClosedUtc { get; init; }
}

public sealed record AdminFailedEmail(int EmailOutboxId, string ToAddress, string Subject, DateTime CreatedUtc, int FailedAttempts, string? LastError, bool CanRetry);

public sealed record AdminMessage
{
    public int ContactMessageId { get; init; }
    public string JurisdictionCode { get; init; } = "";
    public string Culture { get; init; } = "";
    public string Topic { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Name { get; init; }
    public string Message { get; init; } = "";
    public string? PagePath { get; init; }
    public int? UserId { get; init; }
    public int? TenantId { get; init; }
    public string? Reference { get; init; }
    public string Status { get; init; } = "N";
    public DateTime CreatedUtc { get; init; }
}

public sealed record AdminSuggestion
{
    public int QuestionSuggestionId { get; init; }
    public string JurisdictionCode { get; init; } = "";
    public string Culture { get; init; } = "";
    public string Question { get; init; } = "";
    public string? PagePath { get; init; }
    public string Status { get; init; } = "N";
    public string? PublishedPath { get; init; }
    public DateTime CreatedUtc { get; init; }
}

/// <summary>An operator's action on the admin page (roadmap #56): for now a trial extension.</summary>
public sealed record AdminActivity
{
    public string ActionCode { get; init; } = "";
    public DateTime CreatedUtc { get; init; }
    public string OperatorEmail { get; init; } = "";
    public int TenantId { get; init; }
    public string? LegalName { get; init; }
    public int Days { get; init; }
    public DateTime PreviousEndsUtc { get; init; }
    public DateTime TrialEndsUtc { get; init; }
}

/// <summary>Sign-ups of a month or of a "How did you hear about Complice?" answer, and how many went on (roadmap #57).</summary>
public sealed record FunnelRow
{
    /// <summary>The first day of the month (by month), else default.</summary>
    public DateTime Month { get; init; }
    /// <summary>The answer code (by answer); null when not answered.</summary>
    public string? HeardFrom { get; init; }
    public int SignUps { get; init; }
    /// <summary>Adopted a first policy before the trial ended.</summary>
    public int Activated { get; init; }
    /// <summary>Took a subscription.</summary>
    public int Paid { get; init; }

    /// <summary>Whole percent of <paramref name="part"/> in <paramref name="whole"/>; null when there is nothing to count.</summary>
    public static int? Percent(int part, int whole) => whole == 0 ? null : (int)Math.Round(100.0 * part / whole, MidpointRounding.AwayFromZero);
}

public sealed record AdminFunnel(IReadOnlyList<FunnelRow> ByMonth, IReadOnlyList<FunnelRow> BySource);

public enum ExtendTrialStatus { Extended, BadDays, NotFound, AlreadyPaid }

public sealed record ExtendTrialResult(ExtendTrialStatus Status, DateTime? TrialEndsUtc = null);

/// <summary>
/// The admin page (roadmap #17): every business, failed emails, contact messages and suggested questions.
/// Business data is read on the operator connection (AD-23); the page checks <see cref="OperatorOptions"/> first.
/// </summary>
public sealed class AdminData(SqlConnectionFactory connections)
{
    public static readonly string[] MessageStatuses = ["N", "A", "C"];
    public static readonly string[] SuggestionStatuses = ["N", "P", "D"];

    public async Task<AdminOverview> OverviewAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        return await connection.QuerySingleAsync<AdminOverview>(Proc("ops.Admin_Overview", null, cancellationToken));
    }

    public async Task<IReadOnlyList<AdminBusiness>> BusinessesAsync(string? search, int top = 100, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        return (await connection.QueryAsync<AdminBusiness>(Proc("ops.Admin_Businesses",
            new { Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)], Top = top },
            cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<AdminFailedEmail>> FailedEmailsAsync(int top = 50, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AdminFailedEmail>(Proc("ops.Admin_FailedEmails", new { Top = top }, cancellationToken))).AsList();
    }

    public async Task<bool> RetryEmailAsync(int emailOutboxId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(Proc("ops.Admin_RetryEmail", new { EmailOutboxId = emailOutboxId }, cancellationToken));
    }

    public async Task<IReadOnlyList<AdminMessage>> MessagesAsync(int top = 50, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AdminMessage>(Proc("ops.Admin_Messages", new { Top = top }, cancellationToken))).AsList();
    }

    public async Task<bool> SetMessageStatusAsync(int contactMessageId, string status, CancellationToken cancellationToken = default)
    {
        if (!MessageStatuses.Contains(status)) throw new ArgumentException($"Unknown status '{status}'.", nameof(status));
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(Proc("ops.Admin_SetMessageStatus",
            new { ContactMessageId = contactMessageId, Status = status }, cancellationToken));
    }

    public async Task<IReadOnlyList<AdminSuggestion>> SuggestionsAsync(int top = 50, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AdminSuggestion>(Proc("ops.Admin_Suggestions", new { Top = top }, cancellationToken))).AsList();
    }

    /// <param name="publishedPath">For status P: the page that now answers it, a local path such as "/en/guides/vacation-pay".</param>
    public async Task<bool> SetSuggestionStatusAsync(int suggestionId, string status, string? publishedPath, CancellationToken cancellationToken = default)
    {
        if (!SuggestionStatuses.Contains(status)) throw new ArgumentException($"Unknown status '{status}'.", nameof(status));
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(Proc("ops.Admin_SetSuggestionStatus", new
        {
            QuestionSuggestionId = suggestionId,
            Status = status,
            PublishedPath = status == "P" ? Suggestions.SuggestionData.CleanPath(publishedPath) : null,
        }, cancellationToken));
    }

    public const int MaxTrialExtensionDays = 90;
    private const int BadDaysError = 50110;
    private const int BusinessNotFoundError = 50111;
    private const int AlreadyPaidError = 50112;

    /// <summary>
    /// Extends a business's trial by <paramref name="days"/> (roadmap #56), from its current end or from now when it
    /// has ended, and records it in the admin page's activity under <paramref name="operatorEmail"/>.
    /// </summary>
    public async Task<ExtendTrialResult> ExtendTrialAsync(int tenantId, int days, string operatorEmail, CancellationToken cancellationToken = default)
    {
        if (days is < 1 or > MaxTrialExtensionDays) return new ExtendTrialResult(ExtendTrialStatus.BadDays);
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        try
        {
            var ends = await connection.QuerySingleAsync<DateTime>(Proc("ops.Admin_ExtendTrial",
                new { TenantId = tenantId, Days = days, OperatorEmail = operatorEmail }, cancellationToken));
            return new ExtendTrialResult(ExtendTrialStatus.Extended, ends);
        }
        catch (SqlException ex) when (ex.Number is BadDaysError or BusinessNotFoundError or AlreadyPaidError)
        {
            return new ExtendTrialResult(ex.Number switch
            {
                BadDaysError => ExtendTrialStatus.BadDays,
                AlreadyPaidError => ExtendTrialStatus.AlreadyPaid,
                _ => ExtendTrialStatus.NotFound,
            });
        }
    }

    /// <summary>What the operators did from the admin page, newest first (roadmap #56).</summary>
    public async Task<IReadOnlyList<AdminActivity>> ActivityAsync(int top = 50, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        return (await connection.QueryAsync<AdminActivity>(Proc("ops.Admin_Activity", new { Top = top }, cancellationToken))).AsList();
    }

    /// <summary>Sign-ups by month and by "How did you hear about Complice?", with activation and paid counts (roadmap #57).</summary>
    public async Task<AdminFunnel> FunnelAsync(int months = 12, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(Proc("ops.Admin_Funnel", new { Months = months }, cancellationToken));
        var byMonth = (await results.ReadAsync<FunnelRow>()).AsList();
        var bySource = (await results.ReadAsync<FunnelRow>()).AsList();
        return new AdminFunnel(byMonth, bySource);
    }

    private static CommandDefinition Proc(string name, object? parameters, CancellationToken cancellationToken) =>
        new(name, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);
}
