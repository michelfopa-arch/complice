using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Email;

public sealed record PurgeResult(int LoginCodes, int Emails, int NewsletterRequests, int ToolEmails, int ContactMessages, int AppErrors, int PilotApplications,
    int SupportBodies, int SupportTickets);

/// <summary>Deletes personal data past its retention period (ops.Retention_Purge), as the privacy policy says.</summary>
public sealed class RetentionData(SqlConnectionFactory connections)
{
    public async Task<PurgeResult> PurgeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<PurgeResult>(new CommandDefinition(
            "ops.Retention_Purge", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
