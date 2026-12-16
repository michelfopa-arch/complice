using System.Data;
using System.Text.Json;
using Complice.Core.Auth;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Reminders;

/// <summary>An automatic reminder that is due (roadmap #87, slice G): the link Complice emailed at the owner's request,
/// and whether this is the first reminder of it (3 days) or the second (7 days).</summary>
public sealed record DueStaffReminder(int TenantId, int EmployeeId, int SigningTokenId, int ReminderNumber)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private DueStaffReminder() : this(0, 0, 0, 0) { }
}

/// <summary>One reminder email to queue, with the new link's secret (only its hash reaches the database).</summary>
public sealed record StaffReminder(int OfTokenId, int Number, string Token, string Subject, string HtmlBody, string TextBody);

/// <summary>
/// Automatic reminders to staff (roadmap #87, slice G): who is due, then per business the reminders sent with every
/// rule checked again on a tenant connection (ops.StaffReminder_ListDue, tenant.StaffReminder_Send).
/// </summary>
public sealed class StaffReminderData(SqlConnectionFactory connections)
{
    /// <summary>Days a reminder's link works.</summary>
    public const int LinkValidDays = 30;

    public async Task<IReadOnlyList<DueStaffReminder>> ListDueAsync(DateTime? nowUtc = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<DueStaffReminder>(new CommandDefinition(
            "ops.StaffReminder_ListDue", new { Now = nowUtc },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Queues the reminders that still apply. Returns how many were queued.</summary>
    public async Task<int> SendAsync(int tenantId, IEnumerable<StaffReminder> reminders, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(reminders.Select(r => new
        {
            ofTokenId = r.OfTokenId,
            number = r.Number,
            tokenHash = Convert.ToHexString(LoginCodes.HashLinkToken(r.Token)),
            subject = r.Subject,
            html = r.HtmlBody,
            text = r.TextBody,
        }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.StaffReminder_Send",
            new { TenantId = tenantId, RemindersJson = json, ValidDays = LinkValidDays },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}

/// <summary>When automatic reminders to staff may go out: Monday to Friday, 9:00 to 17:00, Toronto time.</summary>
public static class StaffReminderSchedule
{
    public const int FirstHour = 9;
    public const int EndHour = 17;

    /// <param name="torontoNow">The time in Toronto.</param>
    public static bool IsSendingTime(DateTime torontoNow) =>
        torontoNow.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
        && torontoNow.Hour >= FirstHour && torontoNow.Hour < EndHour;
}
