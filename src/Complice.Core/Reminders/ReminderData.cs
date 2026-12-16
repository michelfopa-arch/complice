using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Reminders;

/// <summary>Someone who signs in for a business and gets its reminders.</summary>
/// <param name="EmailPrefsToken">The secret of this person's "stop these emails" link.</param>
public sealed record ReminderRecipient(string Email, string? DisplayName, string PreferredCulture, bool WeeklyReminders, string EmailPrefsToken, string Role = "owner")
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private ReminderRecipient() : this("", null, "en", false, "") { }
}

/// <param name="UnsubscribeUrl">One-click unsubscribe address, sent as the List-Unsubscribe header (RFC 8058).</param>
public sealed record ReminderEmail(string To, string Subject, string HtmlBody, string TextBody, string? UnsubscribeUrl = null);

/// <param name="Recorded">False when another run already handled this business.</param>
public sealed record ReminderRecordResult(bool Recorded, int Queued)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private ReminderRecordResult() : this(false, 0) { }
}

/// <summary>Calls the reminder procedures (ops.Reminder_*, auth.TenantUser_List).</summary>
public sealed class ReminderData(SqlConnectionFactory connections)
{
    /// <summary>Businesses due for a reminder check (at most daily, emails at most weekly).</summary>
    public async Task<IReadOnlyList<int>> ListDueAsync(DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<int>(new CommandDefinition(
            "ops.Reminder_ListDue", new { Now = nowUtc },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).ToList();
    }

    public async Task<IReadOnlyList<ReminderRecipient>> RecipientsAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<ReminderRecipient>(new CommandDefinition(
            "auth.ReminderRecipient_List", new { TenantId = tenantId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).ToList();
    }

    /// <summary>Records the check and queues the emails (none when there is nothing to say).
    /// A test run always records and does not count towards the weekly limit.
    /// <paramref name="jurisdictionCode"/> picks the sender address of the business's province.</summary>
    public async Task<ReminderRecordResult> RecordAsync(
        int tenantId, IReadOnlyList<ReminderEmail> emails, bool isTest = false, DateTime? nowUtc = null,
        CancellationToken cancellationToken = default, string? jurisdictionCode = null)
    {
        var json = JsonSerializer.Serialize(emails.Select(e => new { to = e.To, subject = e.Subject, html = e.HtmlBody, text = e.TextBody, unsubscribe = e.UnsubscribeUrl }));
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<ReminderRecordResult>(new CommandDefinition(
            "ops.Reminder_Record", new { TenantId = tenantId, EmailsJson = json, IsTest = isTest, Now = nowUtc, JurisdictionCode = jurisdictionCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
