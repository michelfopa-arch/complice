using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>What a new employee must be given and by when. No database.</summary>
public class NewHireTaskTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static NewHire Hire(int id, DateOnly started, DateOnly? poster = null, DateOnly? jobInfo = null) => new()
    {
        EmployeeId = id, FullName = $"E{id}", StartedOn = started.ToDateTime(TimeOnly.MinValue),
        EsaPosterOn = poster?.ToDateTime(TimeOnly.MinValue), JobInfoOn = jobInfo?.ToDateTime(TimeOnly.MinValue),
    };

    [Fact]
    public void The_poster_is_due_30_days_after_the_first_day_and_the_job_information_on_the_first_day_when_it_applies()
    {
        var started = Today.AddDays(-10);
        var small = NewHireData.Tasks(Hire(1, started), "ON", jobInfoApplies: false);
        var poster = Assert.Single(small.Tasks);
        Assert.Equal((NewHireSteps.EsaPoster, started.AddDays(30), false), (poster.StepCode, poster.DueOn, poster.IsOverdue(Today)));

        var large = NewHireData.Tasks(Hire(1, started), "ON", jobInfoApplies: true);
        Assert.Equal([NewHireSteps.JobInfo, NewHireSteps.EsaPoster], large.Tasks.Select(t => t.StepCode));
        Assert.True(large.Tasks[0].IsOverdue(Today));
        Assert.False(large.IsComplete);
    }

    [Fact]
    public void The_job_information_is_owed_only_to_people_who_started_on_or_after_July_1_2025()
    {
        var before = NewHireData.Tasks(Hire(1, new DateOnly(2025, 6, 30)), "ON", jobInfoApplies: true);
        Assert.Equal([NewHireSteps.EsaPoster], before.Tasks.Select(t => t.StepCode));
        var since = NewHireData.Tasks(Hire(2, new DateOnly(2025, 7, 1)), "ON", jobInfoApplies: true);
        Assert.Equal([NewHireSteps.JobInfo, NewHireSteps.EsaPoster], since.Tasks.Select(t => t.StepCode));
    }

    [Fact]
    public void A_step_done_is_never_late_and_all_steps_done_completes_the_hire()
    {
        var started = Today.AddDays(-60);
        var status = NewHireData.Tasks(Hire(1, started, poster: started.AddDays(3), jobInfo: started.AddDays(-2)), "ON", jobInfoApplies: true);
        Assert.All(status.Tasks, t => Assert.False(t.IsOverdue(Today)));
        Assert.True(status.IsComplete);
        Assert.Empty(status.Open);
    }

    [Fact]
    public void The_reminder_lists_each_open_step_soonest_first()
    {
        var late = NewHireData.Tasks(Hire(1, Today.AddDays(-40)), "ON", jobInfoApplies: false);
        var soon = NewHireData.Tasks(Hire(2, Today.AddDays(-5)), "ON", jobInfoApplies: true);

        var digest = ReminderDigest.Build([], [], Today, newHires: [soon, late]);

        Assert.Equal<(int, string)>([(1, NewHireSteps.EsaPoster), (2, NewHireSteps.JobInfo), (2, NewHireSteps.EsaPoster)],
            digest.NewHires.Select(a => (a.EmployeeId, a.StepCode)).ToList());
        Assert.Equal(3, digest.ItemCount);
    }

    /// <summary>QA-003: a new hire is someone added at most 30 days after their first day (or before it).</summary>
    [Theory]
    [InlineData(-400, false)]
    [InlineData(-31, false)]
    [InlineData(-30, true)]
    [InlineData(-3, true)]
    [InlineData(0, true)]
    [InlineData(14, true)]
    public void A_new_hire_was_added_within_30_days_of_their_first_day(int startedDaysFromAdded, bool isNewHire)
    {
        var added = new DateTime(2026, 12, 14, 20, 0, 0);
        var hire = Hire(1, DateOnly.FromDateTime(added).AddDays(startedDaysFromAdded)) with { AddedUtc = added };
        Assert.Equal(isNewHire, NewHireData.IsNewHire(hire));
    }

    [Fact]
    public void In_Quebec_the_only_step_is_the_health_and_safety_information_by_the_first_day()   // roadmap #30
    {
        var started = Today.AddDays(-2);
        var status = NewHireData.Tasks(Hire(1, started), "QC", jobInfoApplies: true);
        var step = Assert.Single(status.Tasks);
        Assert.Equal((NewHireSteps.SafetyInfo, started, true), (step.StepCode, step.DueOn, step.IsOverdue(Today)));

        var done = NewHireData.Tasks(Hire(1, started) with { SafetyInfoOn = started.ToDateTime(TimeOnly.MinValue) }, "QC", jobInfoApplies: false);
        Assert.True(done.IsComplete);
    }
}

/// <summary>Start dates, new-hire steps and the pack in the database, for a new test business each time.</summary>
public class NewHireDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private static readonly Dictionary<string, string> Passed = new() { ["alternate"] = "b", ["online"] = "a", ["reprisal"] = "c" };

    private readonly EmployeeData _employees = new(Connections);
    private readonly NewHireData _newHires = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;
    private int _adoptedPolicyId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "New Hire Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;

        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.NewHireStep WHERE TenantId = @TenantId;
            DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private async Task<int> HireAsync(string name, bool withEmail = true, DateOnly? started = null) =>
        (await _employees.SaveAsync(_tenantId, null, name, withEmail ? Email(name.ToLowerInvariant()) : null, null, "en",
            started ?? Today.AddDays(-3))).EmployeeId!.Value;

    /// <summary>Simplify review 2026-12-16 (change 3): a pack is the new hire's "Send for signature" email (IsPack). Returns
    /// the emails queued.</summary>
    private Task<int> SendAsync(int employeeId, string token, int? tenantId = null) =>
        _employees.RequestSignaturesAsync(tenantId ?? _tenantId, _userId, null,
            [new SignatureRequest(employeeId, token, "Welcome", "<p>Welcome</p>", "Welcome", IsPack: true)]);

    [Fact]
    public async Task The_start_date_is_saved_and_only_employees_with_one_are_new_hires()
    {
        var ann = await HireAsync("Ann", started: Today.AddDays(-3));
        await _employees.SaveAsync(_tenantId, null, "Ben", null, null, "en");

        Assert.Equal(Today.AddDays(-3), DateOnly.FromDateTime((await _employees.ListAsync(_tenantId)).Single(e => e.EmployeeId == ann).StartedOn!.Value));
        var hire = Assert.Single(await _newHires.ListAsync(_tenantId));
        Assert.Equal((ann, null, null), (hire.EmployeeId, hire.PackSentOn, hire.EsaPosterOn));

        Assert.Equal(SaveEmployeeStatus.InvalidDate,
            (await _employees.SaveAsync(_tenantId, ann, "Ann", null, null, "en", Today.AddYears(2))).Status);
        Assert.Equal(SaveEmployeeStatus.InvalidDate,
            (await _employees.SaveAsync(_tenantId, ann, "Ann", null, null, "en", new DateOnly(1900, 1, 1))).Status);
    }

    [Fact]
    public async Task The_pack_queues_one_sensitive_email_gives_the_poster_and_makes_one_working_signing_link()
    {
        var ann = await HireAsync("Ann");
        var first = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await SendAsync(ann, first));

        await using (var connection = await Connections.OpenAsync())
        {
            var queued = await connection.QueryAsync<bool>("SELECT IsSensitive FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("ann") });
            Assert.True(Assert.Single(queued));
        }
        var hire = Assert.Single(await _newHires.ListAsync(_tenantId, ann));
        // NH-04: the email linked to the poster; it is not recorded as given.
        Assert.Equal((Today, Today), (DateOnly.FromDateTime(hire.PackSentOn!.Value), DateOnly.FromDateTime(hire.EsaPosterLinkOn!.Value)));
        Assert.Null(hire.EsaPosterOn);
        Assert.True(hire.PackSentUtc > DateTime.UtcNow.AddMinutes(-5));
        // Roadmap #87: one per-person link, emailed, with the address it went to.
        var bundle = (await _employees.GetSigningBundleAsync(first))!;
        Assert.Equal(("ok", true), (bundle.LinkStatus, bundle.IsPerPerson));
        Assert.Equal(_adoptedPolicyId, Assert.Single(bundle.Pending).AdoptedPolicyId);
        await using (var connection = await Connections.OpenAsync())
        {
            var link = await connection.QuerySingleAsync<(string Channel, string SentTo, int? AdoptedPolicyId)>(
                "SELECT Channel, SentTo, AdoptedPolicyId FROM auth.SigningToken WHERE TenantId = @TenantId", new { TenantId = _tenantId });
            Assert.Equal(("email", Email("ann"), (int?)null), link);
        }

        // Sending again replaces the unused link.
        var second = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await SendAsync(ann, second));
        var replaced = (await _employees.GetSigningBundleAsync(first))!;
        Assert.Equal(("expired", true), (replaced.LinkStatus, replaced.NewerLinkEmailed));   // NH-02: the old page says a newer email came
        Assert.False((await _employees.GetSigningBundleAsync(second))!.NewerLinkEmailed);

        // Once signed, nothing is pending: no email and no link.
        var page = (await _employees.GetSigningBundleAsync(second))!;
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(page.TenantId, second, "Ann", "en", "text", null, null, Passed, _adoptedPolicyId));
        var third = LoginCodes.GenerateLinkToken();
        Assert.Equal(0, await SendAsync(ann, third));
        Assert.Null(await _employees.GetSigningBundleAsync(third));
    }

    [Fact]
    public async Task No_pack_without_an_email_or_for_an_archived_employee_or_another_business()
    {
        var ben = await HireAsync("Ben", withEmail: false);
        Assert.Equal(0, await SendAsync(ben, LoginCodes.GenerateLinkToken()));

        var cleo = await HireAsync("Cleo");
        await _employees.SetArchivedAsync(_tenantId, cleo, true);
        Assert.Equal(0, await SendAsync(cleo, LoginCodes.GenerateLinkToken()));
        Assert.Empty(await _newHires.ListAsync(_tenantId, cleo));

        var dana = await HireAsync("Dana");
        Assert.Equal(0, await SendAsync(dana, LoginCodes.GenerateLinkToken(), _tenantId + 1_000_000));
        Assert.Null(Assert.Single(await _newHires.ListAsync(_tenantId, dana)).PackSentOn);
    }

    [Fact]
    public async Task Steps_done_by_hand_are_recorded_with_their_date_and_bad_ones_refused()
    {
        var ann = await HireAsync("Ann");
        Assert.True(await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.JobInfo, Today.AddDays(-4)));
        Assert.True(await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.EsaPoster, Today));

        Assert.False(await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.EsaPoster, Today.AddDays(1)));
        Assert.False(await _newHires.RecordStepAsync(_tenantId, _userId, ann, "pack_sent", Today));
        Assert.False(await _newHires.RecordStepAsync(_tenantId + 1_000_000, _userId, ann, NewHireSteps.JobInfo, Today));

        var hire = Assert.Single(await _newHires.ListAsync(_tenantId, ann));
        Assert.Equal((Today.AddDays(-4), Today), (DateOnly.FromDateTime(hire.JobInfoOn!.Value), DateOnly.FromDateTime(hire.EsaPosterOn!.Value)));
        Assert.Empty(await _newHires.OpenAsync(_tenantId, "ON", jobInfoApplies: true));
    }

    [Fact]
    public async Task A_Quebec_pack_gives_no_Ontario_poster_and_the_safety_information_is_recorded_by_hand()   // roadmap #30
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET JurisdictionCode = 'QC' WHERE TenantId = @TenantId", new { TenantId = _tenantId });
        var ann = await HireAsync("Ann");
        Assert.Equal(1, await SendAsync(ann, LoginCodes.GenerateLinkToken()));

        var hire = Assert.Single(await _newHires.ListAsync(_tenantId, ann));
        Assert.Equal(Today, DateOnly.FromDateTime(hire.PackSentOn!.Value));
        Assert.Null(hire.EsaPosterOn);
        Assert.Equal(NewHireSteps.SafetyInfo, Assert.Single(Assert.Single(await _newHires.OpenAsync(_tenantId, "QC", jobInfoApplies: false)).Open).StepCode);

        Assert.True(await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.SafetyInfo, Today));
        Assert.Equal(Today, DateOnly.FromDateTime(Assert.Single(await _newHires.ListAsync(_tenantId, ann)).SafetyInfoOn!.Value));
        Assert.Empty(await _newHires.OpenAsync(_tenantId, "QC", jobInfoApplies: false));
    }

    /// <summary>QA-003: staff loaded with their real first day (21 months ago) are not new hires; someone who started last week is.</summary>
    [Fact]
    public async Task Staff_who_started_long_before_being_added_are_not_new_hires()
    {
        var longTime = await HireAsync("Old", started: Today.AddMonths(-21));
        var lastWeek = await HireAsync("New", started: Today.AddDays(-7));

        var listed = await _newHires.ListAsync(_tenantId);
        Assert.Equal(2, listed.Count);
        Assert.All(listed, h => Assert.InRange(h.AddedUtc, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1)));

        foreach (var code in new[] { "ON", "QC" })
        {
            var open = await _newHires.OpenAsync(_tenantId, code, jobInfoApplies: true);
            Assert.Equal(lastWeek, Assert.Single(open).Employee.EmployeeId);
            Assert.DoesNotContain(open, s => s.Employee.EmployeeId == longTime);
        }
    }

    [Fact]
    public async Task After_the_trial_the_pack_needs_a_paid_plan()
    {
        var ann = await HireAsync("Ann");
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
                new { TenantId = _tenantId });

        await Assert.ThrowsAsync<Complice.Core.Billing.PlanRequiredException>(() => SendAsync(ann, LoginCodes.GenerateLinkToken()));
    }

    [Fact]   // NH-04: the poster is "given" only when the owner says how; opening it through our link is recorded once.
    public async Task The_poster_is_given_only_when_the_owner_records_how_and_the_first_open_is_kept()
    {
        var ann = await HireAsync("Ann");
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await SendAsync(ann, token));
        Assert.Contains(NewHireSteps.EsaPoster, Assert.Single(await _newHires.OpenAsync(_tenantId, "ON", jobInfoApplies: false)).Open.Select(t => t.StepCode));

        var link = (await _employees.GetSigningBundleAsync(token))!;   // as the signing page does
        await _newHires.PosterOpenedAsync(link.TenantId, link.EmployeeId);
        await _newHires.PosterOpenedAsync(link.TenantId, link.EmployeeId);   // a second open is not recorded
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            var opens = await connection.QueryAsync<int?>(
                "SELECT RecordedByUserId FROM tenant.NewHireStep WHERE TenantId = @T AND EmployeeId = @E AND StepCode = 'esa_poster_open'", new { T = _tenantId, E = ann });
            Assert.Null(Assert.Single(opens));   // once, and by no user: the person opened it
        }
        var opened = Assert.Single(await _newHires.ListAsync(_tenantId, ann));
        Assert.Equal((Today, (DateTime?)null), (DateOnly.FromDateTime(opened.EsaPosterOpenedOn!.Value), opened.EsaPosterOn));

        Assert.False(await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.EsaPoster, Today, method: "fax"));
        Assert.True(await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.EsaPoster, Today, method: "printed"));
        var given = Assert.Single(await _newHires.ListAsync(_tenantId, ann));
        Assert.Equal((Today, "printed"), (DateOnly.FromDateTime(given.EsaPosterOn!.Value), given.EsaPosterMethod));
        Assert.Empty(await _newHires.OpenAsync(_tenantId, "ON", jobInfoApplies: false));
    }

    [Fact]   // NH-07: the pack email is sent for the business (its name becomes "{Business} via Complice").
    public async Task The_pack_email_names_the_business_as_its_sender()
    {
        var ann = await HireAsync("Ann");
        Assert.Equal(1, await SendAsync(ann, LoginCodes.GenerateLinkToken()));
        await using var connection = await Connections.OpenAsync();
        Assert.Equal("New Hire Test", await connection.QuerySingleAsync<string>(
            "SELECT FromName FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("ann") }));
    }

    [Fact]   // NH-03: the signing page shows a new hire's rights first, whatever way the link came; not to staff already there.
    public async Task The_signing_link_of_a_new_hire_shows_their_rights()
    {
        var ann = await HireAsync("Ann", started: Today.AddDays(6));
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, ann, token)).Status);
        var bundle = (await _employees.GetSigningBundleAsync(token))!;
        Assert.True(bundle.ShowsRights(Today));
        Assert.False(bundle.ShowsRights(Today.AddDays(6 + NewHireData.EsaPosterDays + 1)));

        var old = await HireAsync("Olga", started: Today.AddYears(-3));
        var oldToken = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, old, oldToken)).Status);
        Assert.False((await _employees.GetSigningBundleAsync(oldToken))!.ShowsRights(Today));
    }
}
