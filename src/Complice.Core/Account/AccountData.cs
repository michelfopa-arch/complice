using System.Data;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Account;

public enum EmailChangeRequestStatus { Sent, Same, Limited }

public enum EmailChangeConfirmStatus { Changed, Invalid, InUse }

public enum DeleteUserStatus { Deleted, CloseBusinessFirst, NotFound }

public enum CloseBusinessStatus { Closed, OwnerRequired, NameMismatch }

public sealed record EmailChangePreview(int UserId, string OldEmail, string NewEmail, string Culture);

public sealed record AccountExport(string Email, string? DisplayName, string Role, string PreferredCulture, DateTime CreatedUtc, DateTime? LastSignInUtc);

/// <summary>One table of the business export: column names and rows, values as the database returned them.</summary>
public sealed record ExportTable(string Name, IReadOnlyList<string> Columns, IReadOnlyList<object?[]> Rows);

public sealed record DueClosure(int TenantId, Guid TenantPublicId);

/// <summary>
/// The user's own controls (roadmap #13, PIPEDA access and deletion): change the sign-in email, download the data,
/// delete the account or close the business. Closed businesses are deleted later by RetentionWorker.
/// </summary>
public sealed class AccountData(SqlConnectionFactory connections)
{
    /// <summary>Days between closing a business and deleting its data; the terms promise deletion within 90.</summary>
    public const int ClosedKeepDays = 30;

    /// <summary>How long the link sent to a new email address works.</summary>
    public const int EmailChangeValidMinutes = 60;

    /// <summary>Names of the result sets of tenant.Tenant_Export, in order; also the CSV file names.</summary>
    public static readonly string[] Tables =
    [
        "business", "business-answers", "team", "employees", "policies-adopted", "signatures",
        "obligation-records", "training", "posters", "new-hire-steps", "subscription",
    ];

    private const int OwnerRequiredError = 50080;
    private const int CloseBusinessFirstError = 50090;
    private const int NameMismatchError = 50091;
    private const int UserNotFoundError = 50093;

    public async Task<EmailChangeRequestStatus> RequestEmailChangeAsync(
        int userId, string newEmail, string token, string culture, EmailMessage message, CancellationToken cancellationToken = default)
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
        string token, EmailMessage notice, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var row = await connection.QuerySingleAsync<(string Status, int? UserId)>(new CommandDefinition("auth.EmailChange_Confirm", new
        {
            TokenHash = LoginCodes.HashLinkToken(token),
            notice.Subject,
            notice.HtmlBody,
            notice.TextBody,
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
        catch (SqlException ex) when (ex.Number is CloseBusinessFirstError or UserNotFoundError)
        {
            return ex.Number == CloseBusinessFirstError ? DeleteUserStatus.CloseBusinessFirst : DeleteUserStatus.NotFound;
        }
    }

    public async Task<CloseBusinessStatus> CloseBusinessAsync(int tenantId, int actorUserId, string? confirmName, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.Tenant_Close",
                new { TenantId = tenantId, ActorUserId = actorUserId, ConfirmName = confirmName ?? "", KeepDays = ClosedKeepDays },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return CloseBusinessStatus.Closed;
        }
        catch (SqlException ex) when (ex.Number is OwnerRequiredError or NameMismatchError)
        {
            return ex.Number == OwnerRequiredError ? CloseBusinessStatus.OwnerRequired : CloseBusinessStatus.NameMismatch;
        }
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
