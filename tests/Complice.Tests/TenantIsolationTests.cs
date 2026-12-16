using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>
/// No business sees or changes another's data (roadmap #21, AD-4, AD-27). Two new test businesses: "A" tries to read and
/// change what belongs to "B" with B's real ids, as a crafted request would. Three layers are checked: the data classes the
/// pages call, the procedures' @TenantId filter, and Row-Level Security under both.
/// </summary>
public class TenantIsolationTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    /// <summary>SQL Server's error when a write breaks a block predicate.</summary>
    private const int BlockPredicateError = 33504;

    private readonly EmployeeData _employees = new(Connections);
    private readonly TrainingData _training = new(Connections);
    private readonly PosterData _posters = new(Connections, new Complice.Core.Rules.ObligationData(Connections));
    private readonly NewHireData _newHires = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly TeamData _team = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");

    private int _userA, _tenantA;
    private int _userB, _tenantB, _employeeB, _adoptedB, _trainingB, _posterB;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_userA, _tenantA) = await BusinessAsync("a");
        (_userB, _tenantB) = await BusinessAsync("b");

        _employeeB = (await _employees.SaveAsync(_tenantB, null, "Bea", Email("bea"), "Cook", "en")).EmployeeId!.Value;
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        _adoptedB = (await _policies.AdoptAsync(_tenantB, _userB, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
        _trainingB = (await _training.AddAsync(_tenantB, _userB, new NewTrainingRecord(_employeeB, "awareness_worker", Today, null, null,
            new TrainingFile($"tenants/{_tenantB}/training/b.pdf", "b.pdf", "application/pdf")))).TrainingRecordId!.Value;
        Assert.Equal(AddPosterStatus.Added, await _posters.AddAsync(_tenantB, _userB, new NewPosterRecord("form_82", true, Today, "Kitchen",
            new PosterFile($"tenants/{_tenantB}/posters/b.jpg", "b.jpg", "image/jpeg"))));
        _posterB = Assert.Single(await _posters.RecordsAsync(_tenantB)).PosterRecordId;
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Isolation {name}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        // One statement at a time, like the other test classes: tenant.Tenant_Purge holds every table in one transaction,
        // which deadlocks with other classes cleaning up in parallel.
        foreach (var tenantId in new[] { _tenantA, _tenantB }.Where(id => id > 0))
        {
            await using var connection = await Connections.OpenAsync();
            await connection.ExecuteAsync("""
                UPDATE auth.AppUser SET TenantId = NULL WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.NewHireStep WHERE TenantId = @TenantId;
                DELETE FROM tenant.PosterRecord WHERE TenantId = @TenantId;
                DELETE FROM tenant.TrainingRecord WHERE TenantId = @TenantId;
                DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
                DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
                DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
                DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM billing.Subscription WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await using var cleanup = await Connections.OpenAsync();
        await cleanup.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DECLARE @users TABLE (Id INT); INSERT @users SELECT UserId FROM auth.AppUser WHERE Email LIKE @Pattern; DELETE FROM auth.AppUser WHERE UserId IN (SELECT Id FROM @users);
            """, new { Pattern = $"%-{_suffix}@test.complice.local" });
    }

    [Fact]
    public async Task A_business_does_not_see_another_business_records()
    {
        Assert.DoesNotContain(await _employees.ListAsync(_tenantA, includeArchived: true), e => e.EmployeeId == _employeeB);
        Assert.Empty(await _training.RecordsAsync(_tenantA, _employeeB));
        Assert.Null(await _training.GetFileAsync(_tenantA, _trainingB));
        Assert.Null(await _posters.GetFileAsync(_tenantA, _posterB));
        Assert.Empty(await _posters.RecordsAsync(_tenantA));
        Assert.Empty(await _newHires.ListAsync(_tenantA, _employeeB));
        Assert.Null(await _policies.GetLatestAdoptionAsync(_tenantA, "harassment_policy"));
        Assert.DoesNotContain(await _team.ListAsync(_tenantA), m => m.Email == Email("b"));

        // B still sees its own: the checks above are not empty because the setup failed.
        Assert.NotNull(await _training.GetFileAsync(_tenantB, _trainingB));
        Assert.NotNull(await _posters.GetFileAsync(_tenantB, _posterB));
    }

    [Fact]
    public async Task A_business_cannot_change_another_business_records()
    {
        Assert.Equal(SaveEmployeeStatus.NotFound, (await _employees.SaveAsync(_tenantA, _employeeB, "Changed", null, null, "en")).Status);
        Assert.False(await _employees.SetArchivedAsync(_tenantA, _employeeB, true));
        Assert.False(await _training.RemoveAsync(_tenantA, _userA, _trainingB));
        Assert.Equal(AddTrainingStatus.Invalid,
            (await _training.AddAsync(_tenantA, _userA, new NewTrainingRecord(_employeeB, "awareness_worker", Today, null, null, null))).Status);
        Assert.False(await _newHires.RecordStepAsync(_tenantA, _userA, _employeeB, "job_info", Today));
        Assert.False(await _team.RemoveAsync(_tenantA, _userA, _userB));
        await Assert.ThrowsAsync<SqlException>(() => _employees.RequestSignaturesAsync(_tenantA, _userA, _adoptedB,
            [new SignatureRequest(_employeeB, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")]));

        // Nothing of B's changed, and A got no rows.
        var bea = Assert.Single(await _employees.ListAsync(_tenantB, includeArchived: true));
        Assert.Equal(("Bea", false), (bea.FullName, bea.IsArchived));
        Assert.Single(await _training.RecordsAsync(_tenantB));
        Assert.Equal(_tenantB, (await new AuthData(Connections).GetUserAsync(_userB))!.TenantId);
        Assert.Empty(await _employees.ListAsync(_tenantA, includeArchived: true));
        Assert.Empty(await _training.RecordsAsync(_tenantA));
        await using var connection = await Connections.OpenAsync();
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM auth.SigningToken WHERE EmployeeId = @EmployeeId", new { EmployeeId = _employeeB }));
    }

    [Fact]
    public async Task Row_level_security_hides_and_blocks_even_when_a_procedure_names_the_wrong_business()
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantA);

        // Reads and changes of B's rows find nothing.
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM tenant.Employee WHERE TenantId = @B", new { B = _tenantB }));
        Assert.Equal(0, await connection.ExecuteAsync(
            "UPDATE tenant.Employee SET FullName = N'Changed' WHERE EmployeeId = @Id", new { Id = _employeeB }));
        Assert.Equal(0, await connection.ExecuteAsync(
            "DELETE FROM tenant.TrainingRecord WHERE TrainingRecordId = @Id", new { Id = _trainingB }));

        // A procedure given B's id on A's connection: B's employee is invisible, and a new row for B is refused.
        var notFound = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "tenant.Employee_Save", new { TenantId = _tenantB, EmployeeId = _employeeB, FullName = "Changed" },
            commandType: System.Data.CommandType.StoredProcedure));
        Assert.Contains("EMPLOYEE_NOT_FOUND", notFound.Message);
        var blocked = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "tenant.Employee_Save", new { TenantId = _tenantB, FullName = "Planted" },
            commandType: System.Data.CommandType.StoredProcedure));
        Assert.Equal(BlockPredicateError, blocked.Number);

        // Plain SQL cannot plant a row for B, nor move one of A's rows to B.
        var insert = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "INSERT INTO tenant.Employee (TenantId, FullName) VALUES (@B, N'Planted')", new { B = _tenantB }));
        Assert.Equal(BlockPredicateError, insert.Number);
        await connection.ExecuteAsync("INSERT INTO tenant.Employee (TenantId, FullName) VALUES (@A, N'Own')", new { A = _tenantA });
        var move = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "UPDATE tenant.Employee SET TenantId = @B WHERE TenantId = @A", new { A = _tenantA, B = _tenantB }));
        Assert.Equal(BlockPredicateError, move.Number);

        // The tenant cannot be switched on the connection.
        await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "EXEC sp_set_session_context N'TenantId', @B", new { B = _tenantB }));
    }

    /// <summary>
    /// Tables with a TenantId column that are deliberately outside Row-Level Security, and why. They are read before a
    /// business is known (sign-in, links in emails, Stripe, reminders), so their procedures filter by @TenantId themselves.
    /// </summary>
    private static readonly Dictionary<string, string> OutsidePolicy = new()
    {
        ["auth.AppUser"] = "sign-in reads the user before the business is known",
        ["auth.CalendarFeed"] = "the calendar app reads the feed by its secret address, before the business is known",
        ["auth.Invitation"] = "the invited person opens the link before joining the business",
        ["auth.PracticeClient"] = "an accountant's practice lists all its client businesses at once (roadmap #24)",
        ["auth.SigningToken"] = "the employee opens the link without signing in",
        ["auth.ContractToken"] = "the person opens the contract signing link without signing in (roadmap #102)",
        ["billing.StripeEvent"] = "Stripe's webhook has no business in the session",
        ["ops.ContactMessage"] = "operator inbox; the business is only a note",
        ["ops.SupportTicket"] = "operator inbox of the support agent (roadmap #80); the business is only a note, never shown to businesses",
        ["ops.ReminderLog"] = "the reminder worker runs for every business",
        ["ops.TrialEmail"] = "the reminder worker sends the trial emails for every business",
        ["ops.PolicyUpdateEmail"] = "the reminder worker sends the policy update notices for every business (roadmap #72)",
        ["ops.TrialExtension"] = "the trial email worker reads it for every business; the admin page's activity",
        ["ops.TenantClosure"] = "outlives the business it records",
        ["ops.ContractorReminder"] = "ids and expiry dates only; the reminder worker lists the businesses due for every business (roadmap #101)",
        ["ops.ProofChainHead"] = "only ids and hashes of each business's journal; the nightly sealed copy reads every business (roadmap #93)",
    };

    [Fact]
    public async Task Every_table_with_a_TenantId_is_under_row_level_security_or_listed_with_a_reason()
    {
        await using var connection = await Connections.OpenAsync();
        var tables = (await connection.QueryAsync<string>("""
            SELECT SCHEMA_NAME(t.schema_id) + '.' + t.name
            FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id
            WHERE c.name = 'TenantId'
            """)).ToHashSet();
        var predicates = (await connection.QueryAsync<(string Table, string Kind)>("""
            SELECT OBJECT_SCHEMA_NAME(p.target_object_id) + '.' + OBJECT_NAME(p.target_object_id),
                   p.predicate_type_desc + COALESCE(' ' + p.operation_desc, '')
            FROM sys.security_predicates p
            JOIN sys.security_policies s ON s.object_id = p.object_id
            WHERE s.name = 'TenantIsolation' AND s.is_enabled = 1
            """)).ToList();

        var protectedTables = tables.Except(OutsidePolicy.Keys).Order().ToList();
        Assert.NotEmpty(protectedTables);
        foreach (var table in protectedTables)
        {
            var kinds = predicates.Where(p => p.Table == table).Select(p => p.Kind).Order().ToList();
            Assert.True(kinds.SequenceEqual(["BLOCK AFTER INSERT", "BLOCK AFTER UPDATE", "FILTER"]),
                $"{table} has a TenantId column but is not fully under Row-Level Security (found: {string.Join(", ", kinds)}). " +
                "Add it to src/Complice.Database/Security/TenantIsolation.sql, or to OutsidePolicy here with the reason.");
        }
        Assert.Empty(OutsidePolicy.Keys.Except(tables));  // the list stays current
    }
}
