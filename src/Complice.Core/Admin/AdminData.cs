using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Admin;

/// <summary>Who may open the admin page: the sign-in emails of the people who run Complice. Set in user secrets or
/// app settings (Operator:Emails:0), never in git.</summary>
public sealed class OperatorOptions
{
    public const string SectionName = "Operator";

    public string[] Emails { get; set; } = [];

    public bool IsOperator(string? email) =>
        email is not null && Emails.Any(e => string.Equals(e.Trim(), email, StringComparison.OrdinalIgnoreCase));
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

    private static CommandDefinition Proc(string name, object? parameters, CancellationToken cancellationToken) =>
        new(name, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);
}
