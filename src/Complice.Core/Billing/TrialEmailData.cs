using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Billing;

/// <summary>The trial email due for a business, with what the email needs about it.</summary>
public sealed record TrialEmailDue(string EmailCode, DateTime TrialEndsUtc, string JurisdictionCode, string LegalName, string PreferredCulture)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private TrialEmailDue() : this("", default, "", "", "en") { }
}

/// <summary>One trial email. UnsubscribeUrl: the "stop these emails" link, also sent as the List-Unsubscribe header.</summary>
public sealed record TrialEmailMessage(string To, string Subject, string HtmlBody, string TextBody, string? UnsubscribeUrl = null);

/// <summary>The three emails of the 14-day trial (roadmap #50): welcome, day 7, and 2 days before it ends. Each goes once.</summary>
public sealed class TrialEmailData(SqlConnectionFactory connections)
{
    public static readonly string[] Codes = ["welcome", "day7", "ending"];

    /// <summary>Businesses whose owner signed up in the last 15 days and that still have a trial email to get.</summary>
    public async Task<IReadOnlyList<int>> ListDueAsync(DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<int>(new CommandDefinition(
            "ops.TrialEmail_ListDue", new { Now = nowUtc }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>The email due now, or null: none is due, the trial is over or paid for, or an accountant manages the business.</summary>
    public async Task<TrialEmailDue?> NextAsync(int tenantId, DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TrialEmailDue>(new CommandDefinition(
            "tenant.TrialEmail_Next", new { TenantId = tenantId, Now = nowUtc }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Records the email and queues it for the business's owners. Null when another run already sent it.</summary>
    public async Task<int?> RecordAsync(
        int tenantId, string emailCode, string jurisdictionCode, IEnumerable<TrialEmailMessage> emails, DateTime? nowUtc = null,
        CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(emails.Select(e => new { to = e.To, subject = e.Subject, html = e.HtmlBody, text = e.TextBody, unsubscribe = e.UnsubscribeUrl }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var queued = await connection.QuerySingleAsync<int>(new CommandDefinition("ops.TrialEmail_Record",
            new { TenantId = tenantId, EmailCode = emailCode, JurisdictionCode = jurisdictionCode, EmailsJson = json, Now = nowUtc },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return queued < 0 ? null : queued;
    }
}
