using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 3 (docs/qa/qa-report-loop-round3-2026-12-16.md): the bugs found by the bug hunter, against the
/// local database, for a new test business each time.
/// </summary>
public class QaLoopRound3DatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PolicyData _policies = new(Connections);
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";
    private readonly string _staffEmail = $"lr3-staff-{Guid.NewGuid():N}@test.complice.local";
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _email });
        var created = await new BusinessData(Connections).CreateAsync(_userId, "QC", "Round Three Test", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        });
        _tenantId = created.User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress = @Staff; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Staff = _staffEmail });
    }

    private static Dictionary<string, string> Filled(TemplateVersion template) =>
        template.Fields.ToDictionary(f => f.FieldCode, f => $"Valeur {f.FieldCode}");

    private async Task<int> AdoptionsAsync()
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        return await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId", new { TenantId = _tenantId });
    }

    private async Task<int> JournalEntriesAsync()
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        return await connection.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM tenant.ActivityLog WHERE TenantId = @TenantId AND SubjectKind = 'adopted_policy'", new { TenantId = _tenantId });
    }

    /// <summary>LR3-01 (round 2 leftover): a double click on Adopt, or the same form sent twice, made two identical
    /// adoptions, two journal entries and two usage counts. The second one now returns the first one's id and adds
    /// nothing, even when both run at the same time; a change, or the same form shown again later, still adopts.</summary>
    [Fact]
    public async Task LR3_01_adopting_twice_from_the_same_form_keeps_one_adoption()
    {
        var template = (await _policies.GetVersionAsync("QC", "harassment_policy"))!;
        var values = Filled(template);
        var opened = new AdoptTiming(DateTime.UtcNow.AddMinutes(-2));

        // A double click: both requests at once.
        var both = await Task.WhenAll(
            _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened),
            _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened));
        Assert.All(both, r => Assert.Equal(AdoptStatus.Adopted, r.Status));
        Assert.Equal(both[0].AdoptedPolicyId, both[1].AdoptedPolicyId);
        // The same form sent again a little later (back button, second tab), or without the time the form was shown.
        var again = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened);
        var noTiming = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today);
        Assert.Equal(both[0].AdoptedPolicyId, again.AdoptedPolicyId);
        Assert.Equal(both[0].AdoptedPolicyId, noTiming.AdoptedPolicyId);
        Assert.Equal(1, await AdoptionsAsync());
        Assert.Equal(1, await JournalEntriesAsync());

        // A changed answer is a new adoption.
        var changed = new Dictionary<string, string>(values) { [template.Fields[0].FieldCode] = "Autre valeur" };
        var second = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, changed, Today, null, default, opened);
        Assert.NotEqual(both[0].AdoptedPolicyId, second.AdoptedPolicyId);
        // Going back to the first answers is one too: it is no longer the latest adoption.
        var back = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default, opened);
        Assert.NotEqual(both[0].AdoptedPolicyId, back.AdoptedPolicyId);
        Assert.NotEqual(second.AdoptedPolicyId, back.AdoptedPolicyId);
        // The same answers from a form shown after the latest adoption: the owner adopts again on purpose.
        await Task.Delay(TimeSpan.FromSeconds(3));
        var reopened = await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, values, Today, null, default,
            new AdoptTiming(DateTime.UtcNow.AddSeconds(-1)));
        Assert.NotEqual(back.AdoptedPolicyId, reopened.AdoptedPolicyId);
        Assert.Equal(4, await AdoptionsAsync());
        Assert.Equal(4, await JournalEntriesAsync());
    }

    /// <summary>LR3-02: a double click on "Add" (the staff page, or the quick add under an adopted policy) added the person
    /// twice when they had no address, and answered the second click with "address already used" (or an error page when
    /// both ran at once) when they had one. Added by hand, the same person within a minute is now the same form sent
    /// twice; an import keeps every row.</summary>
    [Fact]
    public async Task LR3_02_adding_the_same_person_twice_from_the_form_adds_them_once()
    {
        var employees = new Complice.Core.Employees.EmployeeData(Connections);
        Task<Complice.Core.Employees.SaveEmployeeResult> Add(string name, string? email, int? guard = 60) =>
            employees.SaveAsync(_tenantId, null, name, email, null, "fr", null, default, null, guard);

        var withEmail = await Task.WhenAll(Add("Léa Côté", "lea@example.com"), Add("Léa Côté", "lea@example.com"));
        Assert.All(withEmail, r => Assert.Equal(Complice.Core.Employees.SaveEmployeeStatus.Saved, r.Status));
        Assert.Equal(withEmail[0].EmployeeId, withEmail[1].EmployeeId);
        var noEmail = await Task.WhenAll(Add("Marc Roy", null), Add("Marc Roy", null));
        Assert.Equal(noEmail[0].EmployeeId, noEmail[1].EmployeeId);
        // Another person, or the same address under another name, is not a double click.
        Assert.NotEqual(noEmail[0].EmployeeId, (await Add("Marc Roy-Tremblay", null)).EmployeeId);
        Assert.Equal(Complice.Core.Employees.SaveEmployeeStatus.EmailTaken, (await Add("Léa Tremblay", "lea@example.com")).Status);
        // An import (no guard) keeps two rows of the same name.
        Assert.NotEqual((await Add("Ana Gagnon", null, null)).EmployeeId, (await Add("Ana Gagnon", null, null)).EmployeeId);

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(5, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.Employee WHERE TenantId = @TenantId", new { TenantId = _tenantId }));
    }

    /// <summary>LR3-05: "Send for signature" (and "Send" on "Signatures by person") skips people emailed since the page was
    /// shown, so a double click sends nothing twice. The check ran before the procedure took any lock: two clicks running
    /// at the same time both passed it, the person got two emails and the first one's link was already ended by the second.
    /// Now the sends of one business run one after the other and the second one sees the first one's link.</summary>
    [Fact]
    public async Task LR3_05_two_sends_at_the_same_time_email_the_person_once()
    {
        var employees = new Complice.Core.Employees.EmployeeData(Connections);
        var template = (await _policies.GetVersionAsync("QC", "harassment_policy"))!;
        await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, Filled(template), Today);
        var person = (await employees.SaveAsync(_tenantId, null, "Léa Côté", _staffEmail, null, "fr")).EmployeeId!.Value;

        for (var round = 1; round <= 5; round++)
        {
            var shown = new DateTime(DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond, DateTimeKind.Utc).AddSeconds(1);
            await Task.Delay(TimeSpan.FromSeconds(2));   // the page was shown after the previous round's email
            var both = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => employees.RequestSignaturesAsync(_tenantId, _userId, null,
                [new Complice.Core.Employees.SignatureRequest(person, Complice.Core.Auth.LoginCodes.GenerateLinkToken(), "Signer", "<p>lien</p>", "lien")],
                skipEmailedAfterUtc: shown)));
            Assert.Equal(1, both.Sum());
        }
        await using var connection = await Connections.OpenAsync();
        Assert.Equal(5, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Staff", new { Staff = _staffEmail }));
    }
}

/// <summary>
/// LR3-03 (deploy safety): Dapper builds a positional record through its constructor, which needs exactly its columns, in
/// its order and of its types. During a deploy the code and the database are briefly out of step (a column added,
/// missing or of another size): every read of such a record threw. On a background worker that is a reminder, a purge or
/// a support draft failing for every business until both sides match (the outbox was fixed in round 2, LR2-02). Each
/// record read by a background worker now also has a private constructor without parameters, so Dapper falls back to
/// setting its properties by column name: an unknown column is ignored, a missing one keeps its default.
/// </summary>
public class QaLoopRound3DeploySafetyTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    /// <summary>Every record a background worker reads (EmailOutboxWorker, ReminderWorker and its services, RetentionWorker,
    /// SupportWorker, MonitoringWorker, NewsletterWorker), traced from the workers to the data calls on 2026-12-16.</summary>
    public static readonly Type[] WorkerRecords =
    [
        typeof(Complice.Core.Reminders.ReminderRecipient), typeof(Complice.Core.Reminders.ReminderRecordResult),
        typeof(BusinessProfile), typeof(Complice.Core.Employees.PersonToSign), typeof(Complice.Core.Employees.PendingPolicyTitle),
        typeof(Complice.Core.Employees.PendingSignature), typeof(TemplateField), typeof(Complice.Core.Billing.TrialEmailDue),
        typeof(Checklist), typeof(PolicyUpdateBusiness), typeof(Complice.Core.Subcontractors.SubcontractorReminderBusiness),
        typeof(Complice.Core.Reminders.DueStaffReminder), typeof(Complice.Core.Contracts.DueContractReminder),
        typeof(Complice.Core.Account.DueClosure), typeof(Complice.Core.Email.PurgeResult), typeof(Complice.Core.Support.SenderAccount),
        typeof(Complice.Core.Support.SupportTicketCreated), typeof(Complice.Core.Rules.ObligationSource),
        typeof(Complice.Core.Rules.ObligationConditionText),
    ];

    public static TheoryData<Type> Records() => new(WorkerRecords);

    private static string Literal(Type type) => (Nullable.GetUnderlyingType(type) ?? type) switch
    {
        var t when t == typeof(int) => "CAST(1 AS BIGINT)",          // another size than the code's int
        var t when t == typeof(long) => "CAST(1 AS BIGINT)",
        var t when t == typeof(bool) => "CAST(1 AS BIT)",
        var t when t == typeof(string) => "N'x'",
        var t when t == typeof(DateTime) => "SYSUTCDATETIME()",
        var t when t == typeof(Guid) => "NEWID()",
        var t when t == typeof(decimal) => "CAST(1 AS DECIMAL(9, 2))",
        var t => throw new InvalidOperationException($"no literal for {t}"),
    };

    [Theory]
    [MemberData(nameof(Records))]
    public async Task LR3_03_a_record_read_by_a_background_worker_survives_a_deploy(Type record)
    {
        var parameters = record.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First().GetParameters();
        var columns = parameters.Select(p => $"{Literal(p.ParameterType)} AS [{p.Name}]").ToList();
        await using var connection = await Connections.OpenAsync();
        // A column added by the database before the code knows it, a number of another size, and a column not there yet.
        foreach (var select in new[] { columns.Append("1 AS [SomethingNew]"), columns.Take(columns.Count - 1) })
        {
            var rows = (await connection.QueryAsync(record, "SELECT " + string.Join(", ", select))).ToList();
            Assert.Single(rows);
            Assert.IsType(record, rows[0]);
            // The values are read, not left at the defaults.
            var first = parameters.First(p => p.ParameterType == typeof(int) || p.ParameterType == typeof(bool) || p.ParameterType == typeof(string));
            object expected = first.ParameterType == typeof(int) ? 1 : first.ParameterType == typeof(bool) ? true : "x";
            Assert.Equal(expected, record.GetProperty(first.Name!)!.GetValue(rows[0]));
        }
        // What Dapper falls back to.
        Assert.Contains(record.GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic),
            c => c.GetParameters().Length == 0);
    }

    /// <summary>The pairs workers read as tuples (a business's answers, the names on a policy update) are read by position:
    /// a column added after them is ignored.</summary>
    [Fact]
    public async Task LR3_03_a_pair_read_by_a_background_worker_ignores_a_new_column()
    {
        await using var connection = await Connections.OpenAsync();
        var row = (await connection.QueryAsync<(string QuestionCode, string OptionCode)>(
            "SELECT N'q' AS QuestionCode, N'o' AS OptionCode, 1 AS SomethingNew")).Single();
        Assert.Equal(("q", "o"), row);
    }
}

/// <summary>Quality loop, round 3: the bugs that live in the texts and pages.</summary>
public class QaLoopRound3Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Resource(string culture, string name)
    {
        var text = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Resources", culture == "fr" ? "SharedResource.fr.resx" : "SharedResource.resx"));
        return System.Text.RegularExpressions.Regex.Match(text, $@"name=""{name}""[^>]*>\s*<value>([^<]*)<").Groups[1].Value;
    }

    /// <summary>LR3-04: the final expiry notice listed « Attestation de Revenu Québec, expiré le … »: the participle agreed
    /// with no document of the feminine kinds (attestation, licence). « a expiré le » agrees with every kind and name.</summary>
    [Fact]
    public void LR3_04_the_french_final_notice_agrees_with_every_document_kind()
    {
        Assert.Equal("{0}\u00A0: {1}, a expiré le {2}", Resource("fr", "SubRemExpiredItem"));
        Assert.Equal("{0}\u00A0: {1}, expire le {2}", Resource("fr", "SubRemItem"));
    }
}
