using System.Data;
using System.Text.Json;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Admin;

/// <summary>The operator's two ready-made test businesses, one per province (roadmap #116): who owns each one.</summary>
public static class TestBusinesses
{
    public const string QuebecOwner = "support+test-qc@complicequebec.ca";
    public const string OntarioOwner = "support+test-on@compliceontario.ca";

    /// <summary>The sign-in email of a province's test business, or null for a province that has none.</summary>
    public static string? OwnerEmail(string jurisdictionCode) => jurisdictionCode switch
    {
        "QC" => QuebecOwner,
        "ON" => OntarioOwner,
        _ => null,
    };

    /// <summary>One of the two addresses. They sign in like anyone else; they get no newsletter and start no payment.</summary>
    public static bool IsOwnerEmail(string? email) =>
        string.Equals(email, QuebecOwner, StringComparison.OrdinalIgnoreCase) || string.Equals(email, OntarioOwner, StringComparison.OrdinalIgnoreCase);
}

/// <summary>A province's test business as the admin page shows it (ops.Admin_TestBusiness_Get).</summary>
public sealed record TestBusiness
{
    /// <summary>Null: there is none now.</summary>
    public int? TenantId { get; init; }
    public Guid? PublicId { get; init; }
    public string? LegalName { get; init; }
    public DateTime? CreatedUtc { get; init; }
    public int Employees { get; init; }
    /// <summary>The address already signs in for an ordinary business: nothing can be created or reset until that one is closed.</summary>
    public bool OwnerElsewhere { get; init; }
}

/// <param name="Changed">Not the test business the page showed (a second click, an old page): nothing was done.</param>
public enum ResetTestStatus { Ready, Changed, OwnerHasBusiness, NotAvailable }

public sealed record ResetTestResult(ResetTestStatus Status, SignedInUser? Owner = null);

/// <summary>
/// Creates or resets a test business, empty (roadmap #116); the web app then fills it through the services the pages
/// use. The database only ever deletes the business marked as test for the province, whatever is asked here. Only the
/// admin page calls this, after the operator check (AD-23).
/// </summary>
public sealed class TestBusinessData(SqlConnectionFactory connections, ClosedBusinessPurge closed)
{
    private const int ChangedError = 50172;
    private const int OwnerHasBusinessError = 50173;
    private const int DeadlockError = 1205;

    public async Task<TestBusiness> GetAsync(string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
        return await connection.QuerySingleAsync<TestBusiness>(new CommandDefinition("ops.Admin_TestBusiness_Get",
            new { JurisdictionCode = jurisdictionCode, OwnerEmail = TestBusinesses.OwnerEmail(jurisdictionCode) },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <param name="shownTenantId">The test business the operator confirmed deleting; null when the page showed none.</param>
    public async Task<ResetTestResult> ResetAsync(
        string jurisdictionCode, string legalName, string culture, IReadOnlyDictionary<string, string> answers, int? shownTenantId,
        CancellationToken cancellationToken = default)
    {
        if (TestBusinesses.OwnerEmail(jurisdictionCode) is not { } email) return new ResetTestResult(ResetTestStatus.NotAvailable);
        var current = await GetAsync(jurisdictionCode, cancellationToken);
        if (current.TenantId != shownTenantId) return new ResetTestResult(ResetTestStatus.Changed);
        if (current.OwnerElsewhere) return new ResetTestResult(ResetTestStatus.OwnerHasBusiness);

        SignedInUser owner;
        try
        {
            owner = await RunAsync(jurisdictionCode, email, legalName, culture, answers, shownTenantId, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number is ChangedError or OwnerHasBusinessError)
        {
            return new ResetTestResult(ex.Number == ChangedError ? ResetTestStatus.Changed : ResetTestStatus.OwnerHasBusiness);
        }
        // The old one's files, as for a closed business; what is left here if it fails, the nightly purge deletes.
        if (current is { TenantId: { } oldId, PublicId: { } oldPublicId })
            await closed.PurgeAsync(new DueClosure(oldId, oldPublicId), cancellationToken);
        return new ResetTestResult(ResetTestStatus.Ready, owner);
    }

    private async Task<SignedInUser> RunAsync(string jurisdictionCode, string email, string legalName, string culture,
        IReadOnlyDictionary<string, string> answers, int? shownTenantId, CancellationToken cancellationToken)
    {
        // The deletion touches most tables in one transaction: a deadlock with ordinary work rolls everything back and is tried again.
        for (var attempt = 1; ; attempt++)
        {
            await using var connection = await connections.OpenForOperatorAsync(cancellationToken);
            try
            {
                return await connection.QuerySingleAsync<SignedInUser>(new CommandDefinition("ops.Admin_ResetTestBusiness", new
                {
                    JurisdictionCode = jurisdictionCode,
                    OwnerEmail = email,
                    LegalName = legalName,
                    Culture = culture,
                    AnswersJson = JsonSerializer.Serialize(answers.Select(a => new { q = a.Key, o = a.Value })),
                    ExpectedTenantId = shownTenantId,
                }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            }
            catch (SqlException ex) when (ex.Number == DeadlockError && attempt < 4)
            {
                await Task.Delay(200 * attempt, cancellationToken);
            }
        }
    }
}
