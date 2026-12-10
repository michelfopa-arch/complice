using System.Data;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Rules;
using Dapper;

namespace Complice.Core.Calendar;

public sealed record CalendarFeedInfo(DateTime CreatedUtc, DateTime? LastReadUtc);

/// <summary>Builds a business's calendar and manages the private address of its feed.</summary>
public sealed class CalendarData(SqlConnectionFactory connections, ObligationData obligations)
{
    /// <summary>The business's calendar on <paramref name="today"/> (Ontario date).</summary>
    public async Task<ComplianceCalendar> BuildAsync(int tenantId, string jurisdictionCode, DateOnly today, CancellationToken cancellationToken = default)
    {
        var applyToday = await obligations.ForTenantAsync(tenantId, today, cancellationToken);
        var allRules = await obligations.PublicListAsync(jurisdictionCode, today, cancellationToken);

        var future = new Dictionary<DateOnly, IReadOnlyList<Obligation>>();
        foreach (var date in ComplianceCalendar.RuleDates(today, allRules))
            future[date] = await obligations.ForTenantAsync(tenantId, date, cancellationToken);

        return ComplianceCalendar.Build(today, applyToday, allRules, future);
    }

    /// <summary>Creates or replaces the feed address. Returns the new token, shown to the owner once.</summary>
    public async Task<string> CreateFeedAsync(int tenantId, int userId, CancellationToken cancellationToken = default)
    {
        var token = LoginCodes.GenerateLinkToken();
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("auth.CalendarFeed_Set",
            new { TenantId = tenantId, UserId = userId, TokenHash = LoginCodes.HashLinkToken(token) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return token;
    }

    public async Task<CalendarFeedInfo?> GetFeedAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<CalendarFeedInfo>(new CommandDefinition("auth.CalendarFeed_Get",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>The business a feed token belongs to, or null for an unknown or replaced token.</summary>
    public async Task<int?> FindFeedAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 100) return null;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition("auth.CalendarFeed_Find",
            new { TokenHash = LoginCodes.HashLinkToken(token) }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
