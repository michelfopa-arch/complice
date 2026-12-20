using System.Text.RegularExpressions;
using Complice.Core.Account;
using Complice.Core.Admin;
using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Reminders;
using Complice.Core.Storage;
using Complice.Core.Subcontractors;
using Complice.Core.Tenants;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>
/// Roadmap #116: the operator's test business of each province. A reset deletes only the business marked as test for
/// that province; a test business emails nobody but its owner, is never billed and is in no count. A database holds one
/// per province, so these tests replace the ones there and leave none.
/// </summary>
// A reset deletes a whole business: run in parallel with other database tests it can deadlock with them, so it runs alone.
[Collection("PolicyUpdate")]
public class TestBusinessTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly Dictionary<string, string> Ontario = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "yes",
    };
    private static readonly Dictionary<string, string> Quebec = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "food",
        ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "yes",
    };
    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly string _files = Path.Combine(Path.GetTempPath(), "complice-tests", Guid.NewGuid().ToString("N"));
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly AccountData _account = new(Connections);
    private readonly AdminData _admin = new(Connections);
    private readonly BillingData _billing = new(Connections);
    private readonly BusinessData _business = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly LocalFileStore _store;
    private readonly TestBusinessData _tests;

    public TestBusinessTests()
    {
        _store = new LocalFileStore(_files);
        _tests = new TestBusinessData(Connections, new ClosedBusinessPurge(_account, _store));
    }

    private string Staff(string name) => $"{name}-{_suffix}@test.complice.local";

    public Task InitializeAsync() => CleanAsync();

    public async Task DisposeAsync()
    {
        await CleanAsync();
        if (Directory.Exists(_files)) Directory.Delete(_files, recursive: true);
    }

    /// <summary>Deletes the businesses of the two test addresses and of this run, as the purge of a closed business does.</summary>
    private async Task CleanAsync()
    {
        await using var connection = await Connections.OpenForOperatorAsync();
        var users = new { Qc = TestBusinesses.QuebecOwner, On = TestBusinesses.OntarioOwner, Run = $"%-{_suffix}@test.complice.local" };
        var tenants = (await connection.QueryAsync<int>("""
            SELECT TenantId FROM tenant.Tenant WHERE IsTest = 1
            UNION SELECT TenantId FROM auth.AppUser WHERE TenantId IS NOT NULL AND (Email IN (@Qc, @On) OR Email LIKE @Run)
            """, users)).ToList();
        foreach (var tenantId in tenants)
            await RetryAsync(() => connection.ExecuteAsync("""
                SET XACT_ABORT ON;
                DECLARE @Now DATETIME2(0) = DATEADD(SECOND, -2, SYSUTCDATETIME());
                IF NOT EXISTS (SELECT 1 FROM ops.TenantClosure WHERE TenantId = @TenantId)
                    EXEC tenant.Tenant_Archive @TenantId = @TenantId, @Now = @Now, @KeepDays = 0;
                UPDATE ops.TenantClosure SET ClosedUtc = @Now, PurgeAfterUtc = @Now WHERE TenantId = @TenantId;
                EXEC tenant.Tenant_Purge @TenantId = @TenantId;
                DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId }));
        await RetryAsync(() => connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress IN (@Qc, @On) OR ToAddress LIKE @Run;
            DELETE a FROM auth.TermsAcceptance a JOIN auth.AppUser u ON u.UserId = a.UserId WHERE u.Email IN (@Qc, @On) OR u.Email LIKE @Run;
            DELETE FROM auth.AppUser WHERE Email IN (@Qc, @On) OR Email LIKE @Run;
            """, users));
    }

    private static async Task RetryAsync(Func<Task> work)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { await work(); return; }
            catch (SqlException ex) when (ex.Number == 1205 && attempt < 6) { await Task.Delay(200 * attempt); }
        }
    }

    private async Task<SignedInUser> ResetAsync(string jurisdiction, int? shown = null)
    {
        var result = await _tests.ResetAsync(jurisdiction, $"Test Business {jurisdiction}", jurisdiction == "QC" ? "fr" : "en",
            jurisdiction == "QC" ? Quebec : Ontario, shown);
        Assert.Equal(ResetTestStatus.Ready, result.Status);
        return result.Owner!;
    }

    /// <summary>An ordinary business, made as a sign-up does.</summary>
    private async Task<(int UserId, int TenantId)> OrdinaryAsync(string email, string jurisdiction = "ON")
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>("INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = email });
        var created = await _business.CreateAsync(userId, jurisdiction, "Ordinary Business", "en", jurisdiction == "QC" ? Quebec : Ontario);
        return (userId, created.User!.TenantId!.Value);
    }

    /// <summary>Staff with addresses, an adopted policy, a link for each and a subcontractor whose document ends soon.</summary>
    private async Task<string> FillAsync(int tenantId, int userId)
    {
        var template = (await _policies.GetVersionAsync("ON", "ohs_policy"))!;
        Assert.Equal(AdoptStatus.Adopted, (await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, _ => "x"), Today)).Status);
        var first = (await _employees.SaveAsync(tenantId, null, "First", Staff("first"), "Clerk", "en")).EmployeeId!.Value;
        var second = (await _employees.SaveAsync(tenantId, null, "Second", Staff("second"), "Clerk", "en")).EmployeeId!.Value;
        var token = LoginCodes.GenerateLinkToken();
        await _employees.RequestSignaturesAsync(tenantId, userId, null,
        [
            new SignatureRequest(first, token, "Sign", "<p>link</p>", "link"),
            new SignatureRequest(second, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link"),
        ]);
        var subcontractors = new SubcontractorData(Connections);
        var contractor = await subcontractors.AddAsync(tenantId, userId, "Sub", Staff("sub"), null);
        Assert.Equal(SubcontractorResultStatus.Saved, (await subcontractors.AddDocumentAsync(tenantId, userId,
            new NewSubcontractorDocument(contractor.Id!.Value, SubcontractorDocuments.WsibClearance, Today.AddDays(-30), Today.AddDays(5), null))).Status);
        return token;
    }

    /// <summary>Rows of the business in every table of the tenant schema.</summary>
    private static async Task<Dictionary<string, int>> RowsAsync(int tenantId)
    {
        await using var connection = await Connections.OpenForOperatorAsync();
        var tables = (await connection.QueryAsync<string>("""
            SELECT t.name FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = 'tenant' AND EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name = 'TenantId')
            """)).ToList();
        var rows = new Dictionary<string, int>();
        foreach (var table in tables)
            rows[table] = await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM tenant.[{table}] WHERE TenantId = @TenantId", new { TenantId = tenantId });
        return rows;
    }

    private async Task<int> StaffEmailsAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress LIKE @P", new { P = $"%-{_suffix}@test.complice.local" });
    }

    [Fact]
    public async Task A_reset_deletes_everything_and_starts_again_any_number_of_times()
    {
        var first = await ResetAsync("ON");
        var start = await RowsAsync(first.TenantId!.Value);
        Assert.Equal(TestBusinesses.OntarioOwner, first.Email, ignoreCase: true);

        var current = first;
        for (var round = 0; round < 2; round++)
        {
            var tenantId = current.TenantId!.Value;
            await FillAsync(tenantId, current.UserId);
            var shown = await _tests.GetAsync("ON");
            Assert.Equal(tenantId, shown.TenantId);
            Assert.Equal(2, shown.Employees);
            Assert.False(shown.OwnerElsewhere);
            var key = $"tenants/{shown.PublicId:N}/logo.txt";
            await _store.SaveAsync(key, new MemoryStream([1, 2, 3]), "text/plain");

            current = await ResetAsync("ON", tenantId);

            Assert.NotEqual(tenantId, current.TenantId);
            Assert.Equal(first.UserId, current.UserId);   // the same account: one email, one account, one business
            Assert.All(await RowsAsync(tenantId), t => Assert.Equal((t.Key, 0), (t.Key, t.Value)));
            Assert.False(Directory.Exists(Path.Combine(_files, "tenants", $"{shown.PublicId:N}")));
            Assert.Equal(start, await RowsAsync(current.TenantId!.Value));
        }
        await using var connection = await Connections.OpenForOperatorAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Tenant WHERE IsTest = 1 AND JurisdictionCode = 'ON'"));
    }

    [Fact]
    public async Task A_reset_never_touches_an_ordinary_business_or_the_other_province()
    {
        var (ordinaryUser, ordinary) = await OrdinaryAsync(Staff("owner"));
        await FillAsync(ordinary, ordinaryUser);
        var quebec = (await ResetAsync("QC")).TenantId!.Value;
        var ontario = (await ResetAsync("ON")).TenantId!.Value;
        var (ordinaryRows, quebecRows, ontarioRows) = (await RowsAsync(ordinary), await RowsAsync(quebec), await RowsAsync(ontario));

        // Naming another business as "the one shown" is refused, in the app and in the database.
        foreach (var other in new int?[] { ordinary, quebec, null, int.MaxValue })
        {
            Assert.Equal(ResetTestStatus.Changed, (await _tests.ResetAsync("ON", "X", "en", Ontario, other)).Status);
            Assert.Equal(50172, await ProcedureErrorAsync("ON", TestBusinesses.OntarioOwner, other));
        }
        Assert.Equal(ontarioRows, await RowsAsync(ontario));

        var again = (await ResetAsync("ON", ontario)).TenantId!.Value;
        Assert.NotEqual(ontario, again);
        Assert.Equal(ordinaryRows, await RowsAsync(ordinary));
        Assert.Equal(quebecRows, await RowsAsync(quebec));
        Assert.Equal(ordinary, (await new AuthData(Connections).GetUserAsync(ordinaryUser))!.TenantId);

        // With no test business, an ordinary one is still never taken for it.
        Assert.Equal(ResetTestStatus.NotAvailable, (await _tests.ResetAsync("AB", "X", "en", Ontario, null)).Status);
    }

    [Fact]
    public async Task An_address_that_already_has_an_ordinary_business_is_refused_until_that_one_is_closed()
    {
        var (userId, ordinary) = await OrdinaryAsync(TestBusinesses.OntarioOwner);
        var rows = await RowsAsync(ordinary);

        Assert.True((await _tests.GetAsync("ON")).OwnerElsewhere);
        Assert.Null((await _tests.GetAsync("ON")).TenantId);
        Assert.Equal(ResetTestStatus.OwnerHasBusiness, (await _tests.ResetAsync("ON", "X", "en", Ontario, null)).Status);
        Assert.Equal(50173, await ProcedureErrorAsync("ON", TestBusinesses.OntarioOwner, null));
        Assert.Equal(ResetTestStatus.Changed, (await _tests.ResetAsync("ON", "X", "en", Ontario, ordinary)).Status);
        Assert.Equal(rows, await RowsAsync(ordinary));

        Assert.Equal(CloseBusinessStatus.Closed, await _account.CloseBusinessAsync(ordinary, userId, "Ordinary Business"));
        Assert.False((await _tests.GetAsync("ON")).OwnerElsewhere);
        await ResetAsync("ON");
        await CleanUpClosedAsync(ordinary);
    }

    [Fact]
    public async Task An_address_signed_in_before_and_a_closed_test_business_both_give_a_new_one()
    {
        var early = await new AuthData(Connections).SignInVerifiedEmailAsync(TestBusinesses.OntarioOwner, "fr");
        var first = await ResetAsync("ON");
        Assert.Equal(early.UserId, first.UserId);

        Assert.Equal(CloseBusinessStatus.Closed, await _account.CloseBusinessAsync(first.TenantId!.Value, first.UserId, "Test Business ON"));
        Assert.Null((await _tests.GetAsync("ON")).TenantId);
        Assert.NotEqual(first.TenantId, (await ResetAsync("ON")).TenantId);
        await CleanUpClosedAsync(first.TenantId!.Value);
    }

    [Fact]
    public async Task Only_the_operator_connection_can_create_or_reset_one()
    {
        var owner = await ResetAsync("ON");
        await using (var plain = await Connections.OpenAsync())
        {
            Assert.Equal(50170, await ErrorAsync(() => CallResetAsync(plain, "ON", TestBusinesses.OntarioOwner, owner.TenantId)));
            Assert.Equal(50170, await ErrorAsync(() => plain.ExecuteAsync(
                "EXEC tenant.Tenant_Create @UserId = @U, @JurisdictionCode = 'ON', @LegalName = N'X', @PreferredCulture = 'en', @AnswersJson = N'[]', @IsTest = 1",
                new { U = owner.UserId })));
        }
        await using (var tenant = await Connections.OpenForTenantAsync(owner.TenantId!.Value))
            Assert.Equal(50170, await ErrorAsync(() => CallResetAsync(tenant, "ON", TestBusinesses.OntarioOwner, owner.TenantId)));
        Assert.Equal(owner.TenantId, (await _tests.GetAsync("ON")).TenantId);
    }

    [Fact]
    public async Task Its_staff_and_subcontractor_get_no_email_but_the_links_work()
    {
        var owner = await ResetAsync("ON");
        var tenantId = owner.TenantId!.Value;
        var token = await FillAsync(tenantId, owner.UserId);

        Assert.Equal(0, await StaffEmailsAsync());
        var bundle = await _employees.GetSigningBundleAsync(token);
        Assert.Equal(tenantId, bundle!.TenantId);
        Assert.Single(bundle.Pending);

        // Reminders to staff: due as for anyone, refused for this business.
        var reminders = new StaffReminderData(Connections);
        var due = (await reminders.ListDueAsync(DateTime.UtcNow.AddDays(4))).Where(d => d.TenantId == tenantId).ToList();
        Assert.Equal(0, await reminders.SendAsync(tenantId, due.Select(d =>
            new StaffReminder(d.SigningTokenId, d.ReminderNumber, LoginCodes.GenerateLinkToken(), "R", "<p>r</p>", "r"))));
        Assert.Equal(0, await StaffEmailsAsync());

        // The same steps in an ordinary business do email.
        var (userId, ordinary) = await OrdinaryAsync(Staff("owner"));
        await FillAsync(ordinary, userId);
        Assert.Equal(2, await StaffEmailsAsync());
    }

    [Fact]
    public async Task Its_owner_gets_no_weekly_trial_or_reminder_email()
    {
        var owner = await ResetAsync("ON");
        var tenantId = owner.TenantId!.Value;
        await FillAsync(tenantId, owner.UserId);

        Assert.True((await _business.GetAsync(tenantId))!.IsTest);   // the weekly email and the staff reminders stop on this
        var trial = new TrialEmailData(Connections);
        foreach (var day in new[] { 0, 3, 7, 11, 13, 14, 20 })
            Assert.Null(await trial.NextAsync(tenantId, DateTime.UtcNow.AddDays(day)));
        var subcontractor = await new SubcontractorData(Connections).NextReminderAsync(tenantId, Today);
        Assert.NotEqual(true, subcontractor.Business?.RemindersEnabled);
        Assert.NotEqual(true, (await new PolicyUpdateEmailData(Connections).NextAsync(tenantId)).Business?.RemindersEnabled);
        await using var connection = await Connections.OpenAsync();
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = TestBusinesses.OntarioOwner }));
    }

    [Fact]
    public async Task Its_trial_never_ends_and_it_is_never_billed()
    {
        var owner = await ResetAsync("ON");
        var tenantId = owner.TenantId!.Value;
        await using (var connection = await Connections.OpenForTenantAsync(tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(YEAR, -1, CreatedUtc) WHERE TenantId = @Id", new { Id = tenantId });

        var plan = (await _billing.GetPlanAsync(tenantId))!;
        Assert.True(plan.IsTest);
        Assert.Equal(Access.Trial, plan.Access);
        Assert.True(plan.HasPaidFeatures);
        Assert.Equal(PlanInfo.TrialDays, plan.TrialDaysLeft(DateTime.UtcNow));
        Assert.Equal(50171, await ErrorAsync(() => _billing.SetCustomerAsync(tenantId, "cus_test")));

        var (_, ordinary) = await OrdinaryAsync(Staff("owner"));
        Assert.False((await _billing.GetPlanAsync(ordinary))!.IsTest);
    }

    [Fact]
    public async Task It_is_in_no_count_or_list_of_the_admin_page()
    {
        var owner = await ResetAsync("ON");
        var tenantId = owner.TenantId!.Value;

        Assert.DoesNotContain(await _admin.BusinessesAsync(TestBusinesses.OntarioOwner), b => b.TenantId == tenantId);
        Assert.DoesNotContain(await _admin.BusinessesAsync("Test Business ON"), b => b.TenantId == tenantId);
        Assert.Equal(ExtendTrialStatus.NotFound, (await _admin.ExtendTrialAsync(tenantId, 7, "operator@test.complice.local")).Status);

        // Other tests add businesses at the same time: the counts are compared with the business's own rows hidden or not,
        // in one snapshot, by marking it ordinary inside a transaction that is rolled back.
        await RetryAsync(async () =>
        {
            await using var connection = await Connections.OpenForOperatorAsync();
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
            async Task<(int Businesses, int Trial, int Users)> CountsAsync()
            {
                var o = await connection.QuerySingleAsync<AdminOverview>("ops.Admin_Overview", transaction: transaction, commandType: System.Data.CommandType.StoredProcedure);
                return (o.Businesses, o.Trial, o.Users);
            }
            await connection.ExecuteAsync("SELECT COUNT(*) FROM tenant.Tenant WITH (TABLOCKX); SELECT COUNT(*) FROM auth.AppUser WITH (TABLOCKX);", transaction: transaction);
            var before = await CountsAsync();
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET IsTest = 0 WHERE TenantId = @Id", new { Id = tenantId }, transaction);
            var asOrdinary = await CountsAsync();
            await transaction.RollbackAsync();
            Assert.Equal((before.Businesses + 1, before.Trial + 1, before.Users + 1), asOrdinary);
        });
    }

    [Fact]
    public async Task What_happens_in_it_is_not_counted_as_usage()
    {
        var owner = await ResetAsync("ON");
        var code = $"t.{_suffix[..20]}";
        async Task<int> CountAfterAsync(int tenantId)
        {
            await using (var connection = await Connections.OpenForTenantAsync(tenantId))
                await connection.ExecuteAsync("EXEC ops.Usage_Count @EventCode = @Code, @JurisdictionCode = 'ON'", new { Code = code });
            await using var plain = await Connections.OpenAsync();
            return await plain.ExecuteScalarAsync<int>("SELECT COALESCE(SUM([Count]), 0) FROM ops.UsageDaily WHERE EventCode = @Code", new { Code = code });
        }
        try
        {
            Assert.Equal(0, await CountAfterAsync(owner.TenantId!.Value));
            Assert.Equal(1, await CountAfterAsync((await OrdinaryAsync(Staff("owner"))).TenantId));
        }
        finally
        {
            await using var connection = await Connections.OpenAsync();
            await connection.ExecuteAsync("DELETE FROM ops.UsageDaily WHERE EventCode = @Code", new { Code = code });
        }
    }

    [Fact]
    public void Every_procedure_that_queues_an_email_either_knows_test_businesses_or_has_a_reason_not_to()
    {
        // Emails to the person who asked or to the operator, or a step whose "who is due" part leaves test businesses out.
        var reasons = new Dictionary<string, string>
        {
            ["EmailChange_Confirm"] = "the account's own address", ["EmailChange_Request"] = "the account's own address",
            ["LoginCode_Create"] = "the sign-in code", ["Tenant_Close"] = "the owner who closes", ["NewHirePack_Finished"] = "the owner",
            ["Invitation_Create"] = "an address the tester types", ["Issue_Queue"] = "confirmed subscribers; the two addresses cannot subscribe",
            ["Subscriber_Request"] = "the sign-up refuses the two addresses", ["AppError_QueueAlert"] = "the operator", ["OperatorEmail_Queue"] = "the operator",
            ["ContactMessage_Create"] = "no business", ["PilotApplication_Create"] = "no business", ["QuestionSuggestion_Create"] = "no business: a notice to support", ["SupportTicket_Create"] = "no business",
            ["SupportTicket_SetDraft"] = "no business", ["ToolEmail_Queue"] = "a visitor's own request",
            ["ContractorReminder_Record"] = "ContractorReminder_Next", ["PolicyUpdateEmail_Record"] = "PolicyUpdateEmail_Next",
            ["TrialEmail_Record"] = "TrialEmail_Next", ["Reminder_Record"] = "ReminderService reads BusinessProfile.IsTest",
        };
        var sql = SqlFiles();
        var queueing = sql.Where(f => Regex.IsMatch(f.Value, @"INSERT\s+(INTO\s+)?\[ops\]\.\[EmailOutbox\]", RegexOptions.IgnoreCase)).ToList();
        Assert.True(queueing.Count > 20);
        Assert.Empty(queueing.Where(f => !f.Value.Contains("[IsTest]") && !reasons.ContainsKey(f.Key)).Select(f => f.Key));
        Assert.All(reasons.Values.Where(r => r.EndsWith("_Next", StringComparison.Ordinal)), r => Assert.Contains("[IsTest]", sql[r]));
    }

    [Fact]
    public void Nothing_turns_an_existing_business_into_a_test_one_or_back()
    {
        Assert.Empty(SqlFiles().Where(f => Regex.IsMatch(f.Value, @"UPDATE[^;]*SET[^;]*\[IsTest\]\s*=[^;]*(FROM|WHERE)", RegexOptions.IgnoreCase)
            && Regex.IsMatch(f.Value, @"(SET|,)\s*(t\.)?\[IsTest\]\s*=", RegexOptions.IgnoreCase)).Select(f => f.Key));
        Assert.Equal(["Tenant_Create"], SqlFiles().Where(f => Regex.IsMatch(f.Value, @"INSERT INTO \[tenant\]\.\[Tenant\][^;]*\[IsTest\]")).Select(f => f.Key));
    }

    [Fact]
    public void Each_province_has_its_own_address_on_its_own_domain()
    {
        Assert.Equal("support+test-qc@complicequebec.ca", TestBusinesses.OwnerEmail("QC"));
        Assert.Equal("support+test-on@compliceontario.ca", TestBusinesses.OwnerEmail("ON"));
        Assert.Null(TestBusinesses.OwnerEmail("AB"));
        Assert.True(TestBusinesses.IsOwnerEmail("SUPPORT+test-qc@complicequebec.ca"));
        Assert.False(TestBusinesses.IsOwnerEmail("support@complicequebec.ca"));
        Assert.False(TestBusinesses.IsOwnerEmail(null));
    }

    private static Dictionary<string, string> SqlFiles()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return Directory.EnumerateFiles(Path.Combine(dir!.FullName, "src", "Complice.Database"), "*.sql", SearchOption.AllDirectories)
            .Where(f => f.Contains($"{Path.DirectorySeparatorChar}Procedures{Path.DirectorySeparatorChar}"))
            .ToDictionary(f => Path.GetFileNameWithoutExtension(f), File.ReadAllText);
    }

    private static Task<int> CallResetAsync(SqlConnection connection, string jurisdiction, string email, int? expected) => connection.ExecuteAsync(
        "EXEC ops.Admin_ResetTestBusiness @JurisdictionCode = @J, @OwnerEmail = @E, @LegalName = N'X', @Culture = 'en', @AnswersJson = N'[]', @ExpectedTenantId = @T",
        new { J = jurisdiction, E = email, T = expected });

    private static async Task<int> ProcedureErrorAsync(string jurisdiction, string email, int? expected)
    {
        await using var connection = await Connections.OpenForOperatorAsync();
        return await ErrorAsync(() => CallResetAsync(connection, jurisdiction, email, expected));
    }

    private static async Task<int> ErrorAsync(Func<Task> work) => (await Assert.ThrowsAsync<SqlException>(work)).Number;

    private static async Task CleanUpClosedAsync(int tenantId)
    {
        await using var connection = await Connections.OpenForOperatorAsync();
        await RetryAsync(() => connection.ExecuteAsync("""
            UPDATE ops.TenantClosure SET PurgeAfterUtc = ClosedUtc WHERE TenantId = @TenantId;
            WAITFOR DELAY '00:00:01';
            EXEC tenant.Tenant_Purge @TenantId = @TenantId;
            DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
            """, new { TenantId = tenantId }));
    }
}
