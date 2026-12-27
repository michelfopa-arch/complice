using System.Data;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Account;

public enum EmailChangeRequestStatus { Sent, Same, Limited }

public enum EmailChangeConfirmStatus { Changed, Invalid, InUse }

public enum DeleteUserStatus { Deleted, CloseBusinessFirst, NotFound, RemoveClientsFirst }

public enum CloseBusinessStatus { Closed, OwnerRequired, NameMismatch, RemoveClientsFirst }

public sealed record EmailChangePreview(int UserId, string OldEmail, string NewEmail, string Culture);

public sealed record AccountExport(string Email, string? DisplayName, string Role, string PreferredCulture, DateTime CreatedUtc, DateTime? LastSignInUtc, bool WeeklyReminders);

public sealed record EmailPrefs(string Email, bool WeeklyReminders);

/// <summary>One table of the business export: column names and rows, values as the database returned them.</summary>
public sealed record ExportTable(string Name, IReadOnlyList<string> Columns, IReadOnlyList<object?[]> Rows);

public sealed record DueClosure(int TenantId, Guid TenantPublicId)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private DueClosure() : this(0, Guid.Empty) { }
}

/// <summary>
/// The closing email (Director decision 2026-12-14): it says when the records are deleted and links to the copy saved
/// at closing. <paramref name="TokenHash"/> is the SHA-256 of the link's secret (LoginCodes.HashLinkToken).
/// </summary>
public sealed record ClosingNotice(byte[] TokenHash, EmailMessage Message);

/// <summary>A closed business whose records can still be downloaded with the closing email's link.</summary>
public sealed record ClosedDownload(int TenantId, Guid TenantPublicId, DateTime ClosedUtc, DateTime PurgeAfterUtc)
{
    public string FileKey => AccountData.ClosingCopyKey(TenantPublicId);
}

/// <summary>
/// The user's own controls (roadmap #13, PIPEDA access and deletion): change the sign-in email, download the data,
/// delete the account or close the business. Closed businesses are deleted later by RetentionWorker.
/// </summary>
public sealed class AccountData(SqlConnectionFactory connections)
{
    /// <summary>Days between closing a business and deleting its data; the terms promise deletion within 90.</summary>
    public const int ClosedKeepDays = 30;

    /// <summary>
    /// Where the copy of the records saved at closing is kept: in the business's own folder, so the purge after
    /// <see cref="ClosedKeepDays"/> deletes it with everything else (ClosedBusinessPurge).
    /// </summary>
    public static string ClosingCopyKey(Guid tenantPublicId) => $"tenants/{tenantPublicId:N}/closing/records.zip";

    /// <summary>How long the link sent to a new email address works.</summary>
    public const int EmailChangeValidMinutes = 60;

    /// <summary>Names of the result sets of tenant.Tenant_Export, in order; also the CSV file names.</summary>
    public static readonly string[] Tables =
    [
        "business", "business-answers", "team", "employees", "policies-adopted", "signatures",
        "obligation-records", "training", "posters", "new-hire-steps", "subscription", "policy-purchases", "complaint-cases",
        "privacy-incidents", "own-policies", "purchase-acceptances", "paper-signatures", "key-people", "activity-log",
        "contracts", "contract-copies", "contract-initials", "contract-signatures",
        "subcontractors", "subcontractor-documents", "own-policy-drafts", "policy-drafts",
        "own-trainings", "own-training-versions", "training-assignments", "training-completions", "job-postings",
        "privacy-requests",
    ];

    private const int OwnerRequiredError = 50080;
    private const int CloseBusinessFirstError = 50090;
    private const int NameMismatchError = 50091;
    private const int UserNotFoundError = 50093;
    private const int RemoveClientsFirstError = 50097;

    public async Task<EmailChangeRequestStatus> RequestEmailChangeAsync(
        int userId, string newEmail, string token, string culture, EmailMessage message, CancellationToken cancellationToken = default, string? jurisdictionCode = null)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var status = await connection.QuerySingleAsync<string>(new CommandDefinition("auth.EmailChange_Request", new
        {
            UserId = userId,
            NewEmail = newEmail,
            TokenHash = LoginCodes.HashLinkToken(token),
            Culture = culture,
            message.Subject,
            message.HtmlBody,
            message.TextBody,
            ValidMinutes = EmailChangeValidMinutes,
            JurisdictionCode = jurisdictionCode,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return status switch
        {
            "sent" => EmailChangeRequestStatus.Sent,
            "same" => EmailChangeRequestStatus.Same,
            _ => EmailChangeRequestStatus.Limited,
        };
    }

    public async Task<EmailChangePreview?> FindEmailChangeAsync(string token, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<EmailChangePreview>(new CommandDefinition(
            "auth.EmailChange_Find", new { TokenHash = LoginCodes.HashLinkToken(token) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <param name="notice">The email to the old address, telling it the change happened.</param>
    public async Task<(EmailChangeConfirmStatus Status, int? UserId)> ConfirmEmailChangeAsync(
        string token, EmailMessage notice, CancellationToken cancellationToken = default, string? jurisdictionCode = null)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleAsync<(string Status, int? UserId)>(new CommandDefinition("auth.EmailChange_Confirm", new
        {
            TokenHash = LoginCodes.HashLinkToken(token),
            notice.Subject,
            notice.HtmlBody,
            notice.TextBody,
            JurisdictionCode = jurisdictionCode,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return (row.Status switch
        {
            "changed" => EmailChangeConfirmStatus.Changed,
            "in_use" => EmailChangeConfirmStatus.InUse,
            _ => EmailChangeConfirmStatus.Invalid,
        }, row.UserId);
    }

    public async Task<DeleteUserStatus> DeleteUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "auth.AppUser_Delete", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return DeleteUserStatus.Deleted;
        }
        catch (SqlException ex) when (ex.Number is CloseBusinessFirstError or UserNotFoundError or RemoveClientsFirstError)
        {
            return ex.Number switch
            {
                CloseBusinessFirstError => DeleteUserStatus.CloseBusinessFirst,
                RemoveClientsFirstError => DeleteUserStatus.RemoveClientsFirst,
                _ => DeleteUserStatus.NotFound,
            };
        }
    }

    /// <param name="notice">The closing email to the owner, with the download link; none when null.</param>
    public async Task<CloseBusinessStatus> CloseBusinessAsync(
        int tenantId, int actorUserId, string? confirmName, CancellationToken cancellationToken = default, ClosingNotice? notice = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.Tenant_Close",
                new
                {
                    TenantId = tenantId, ActorUserId = actorUserId, ConfirmName = confirmName ?? "", KeepDays = ClosedKeepDays,
                    DownloadTokenHash = notice?.TokenHash,
                    NoticeSubject = notice?.Message.Subject, NoticeHtml = notice?.Message.HtmlBody, NoticeText = notice?.Message.TextBody,
                },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return CloseBusinessStatus.Closed;
        }
        catch (SqlException ex) when (ex.Number is OwnerRequiredError or NameMismatchError or RemoveClientsFirstError)
        {
            return ex.Number switch
            {
                OwnerRequiredError => CloseBusinessStatus.OwnerRequired,
                RemoveClientsFirstError => CloseBusinessStatus.RemoveClientsFirst,
                _ => CloseBusinessStatus.NameMismatch,
            };
        }
    }

    /// <summary>The closed business a closing email's link opens, while its records are kept; null otherwise.</summary>
    public async Task<ClosedDownload?> FindClosedDownloadAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 100) return null;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ClosedDownload>(new CommandDefinition(
            "ops.TenantClosure_FindDownload", new { TokenHash = LoginCodes.HashLinkToken(token) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task<AccountExport?> ExportUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<AccountExport>(new CommandDefinition(
            "auth.AppUser_Export", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Every table of the business, binary columns (hashes) left out.</summary>
    public async Task<IReadOnlyList<ExportTable>> ExportBusinessAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await using var command = new SqlCommand("tenant.Tenant_Export", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.AddWithValue("@TenantId", tenantId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var tables = new List<ExportTable>();
        var index = 0;
        do
        {
            var keep = Enumerable.Range(0, reader.FieldCount).Where(i => reader.GetFieldType(i) != typeof(byte[])).ToArray();
            var rows = new List<object?[]>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(keep.Select(i => reader.IsDBNull(i) ? null : reader.GetValue(i)).ToArray());
            }
            tables.Add(new ExportTable(index < Tables.Length ? Tables[index] : $"table-{index + 1}", keep.Select(reader.GetName).ToArray(), rows));
            index++;
        }
        while (await reader.NextResultAsync(cancellationToken));
        return tables;
    }

    /// <summary>The person a "stop these emails" link belongs to; null for an unknown token.</summary>
    public async Task<EmailPrefs?> GetEmailPrefsAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!IsToken(token)) return null;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<EmailPrefs>(new CommandDefinition(
            "auth.EmailPrefs_GetByToken", new { Token = token }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Turns the weekly reminder off from its link (or one-click unsubscribe). False for an unknown token.</summary>
    public async Task<bool> UnsubscribeRemindersAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!IsToken(token)) return false;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(new CommandDefinition(
            "auth.EmailPrefs_Unsubscribe", new { Token = token }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task SetWeeklyRemindersAsync(int userId, bool on, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "auth.AppUser_SetWeeklyReminders", new { UserId = userId, On = on }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>64 lowercase hex characters, as auth.ReminderRecipient_List makes them.</summary>
    private static bool IsToken(string? token) => token is { Length: 64 } && token.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    public async Task<IReadOnlyList<DueClosure>> ListDueClosuresAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<DueClosure>(new CommandDefinition(
            "ops.TenantClosure_ListDue", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Deletes the closed business's rows. The database refuses if it was not closed or is not due yet.</summary>
    public async Task PurgeBusinessAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "tenant.Tenant_Purge", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    public async Task MarkPurgedAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            "ops.TenantClosure_MarkPurged", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
