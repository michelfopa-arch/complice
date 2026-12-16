using System.Collections.Concurrent;
using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Legal;

/// <summary>
/// The terms of use accepted before using the app (Director decision 2026-12-16): everyone who signs in (owner, manager,
/// accountant, operator) accepts the current version once, before the dashboard. Employees and subcontractors use
/// links and are never asked. Evidence in auth.TermsAcceptance, the latest version on auth.AppUser.
/// </summary>
public sealed class TermsAcceptanceData(SqlConnectionFactory connections)
{
    /// <summary>
    /// The version each user accepted, once known to be current, so the check before each app page reads the database
    /// only until the person has accepted. An acceptance is never taken back; a new version of the terms is a new key.
    /// </summary>
    private readonly ConcurrentDictionary<int, string> _accepted = new();

    /// <summary>True when <paramref name="userId"/> accepted <paramref name="termsVersion"/>.</summary>
    public async Task<bool> HasAcceptedAsync(int userId, string termsVersion, CancellationToken cancellationToken = default)
    {
        if (_accepted.TryGetValue(userId, out var known) && known == termsVersion) return true;
        await using var connection = await connections.OpenAsync(cancellationToken);
        var version = await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            "auth.AppUser_TermsVersion", new { UserId = userId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        if (!TermsAcceptance.IsCurrent(version, termsVersion)) return false;
        _accepted[userId] = termsVersion;
        return true;
    }

    /// <summary>Records the acceptance. True when recorded, false when the person had already accepted this version.</summary>
    public async Task<bool> RecordAsync(int userId, string termsVersion, string culture, string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var recorded = await connection.QuerySingleAsync<int>(new CommandDefinition("auth.TermsAcceptance_Record",
            new { UserId = userId, TermsVersion = termsVersion, Culture = culture == "fr" ? "fr" : "en", JurisdictionCode = jurisdictionCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        _accepted[userId] = termsVersion;
        return recorded == 1;
    }
}

/// <summary>Which pages ask for the terms first, and whether an accepted version is the current one.</summary>
public static class TermsAcceptance
{
    /// <summary>
    /// The pages of people who sign in: the app (/App) and the operator's page (/Admin). Not the account page, where a
    /// person who does not accept can still download the business's data or close the account; not the public pages
    /// and the links employees and subcontractors use (signing, new-hire packs, documents), which need no account.
    /// </summary>
    public static bool AppliesTo(string? pagePath) =>
        pagePath is not null
        && (pagePath.StartsWith("/App/", StringComparison.OrdinalIgnoreCase) || pagePath.StartsWith("/Admin/", StringComparison.OrdinalIgnoreCase))
        && !string.Equals(pagePath, "/App/Account", StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the version accepted is the current one: any other (none, or an older one) is asked again.</summary>
    public static bool IsCurrent(string? accepted, string current) => string.Equals(accepted, current, StringComparison.Ordinal);
}
