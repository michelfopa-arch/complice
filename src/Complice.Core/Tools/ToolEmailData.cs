using System.Data;
using System.Security.Cryptography;
using System.Text;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.Tools;

public enum ToolEmailOutcome { Queued, Limited, Busy }

/// <summary>"Email me this result" on the free tools: queues the email within per-address and site-wide limits.</summary>
public sealed class ToolEmailData(SqlConnectionFactory connections)
{
    public static readonly string[] Tools = ["which_rules", "job_posting", "termination_pay", "vacation_pay", "holiday_pay"];

    /// <summary>The address is never stored with the count, only this hash.</summary>
    public static byte[] HashEmail(string normalizedEmail) => SHA256.HashData(Encoding.UTF8.GetBytes("tool-email|" + normalizedEmail));

    public async Task<ToolEmailOutcome> QueueAsync(
        string toolCode, string jurisdictionCode, string culture, EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (!Tools.Contains(toolCode)) throw new ArgumentOutOfRangeException(nameof(toolCode), toolCode, "Unknown tool.");
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("ops.ToolEmail_Queue", new
        {
            EmailHash = HashEmail(message.To),
            ToolCode = toolCode,
            JurisdictionCode = jurisdictionCode,
            Culture = culture,
            ToAddress = message.To,
            message.Subject,
            message.HtmlBody,
            message.TextBody,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome switch
        {
            "queued" => ToolEmailOutcome.Queued,
            "limited" => ToolEmailOutcome.Limited,
            _ => ToolEmailOutcome.Busy,
        };
    }
}
