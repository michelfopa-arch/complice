using Complice.Core.Admin;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Extending a trial from the admin page (roadmap #56) and "How did you hear about Complice?" with the monthly
/// activation and paid rates (roadmap #57), for a new test business each time.
/// </summary>
public class TrialExtensionTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private const string Operator = "operator@test.complice.local";
    private readonly AdminData _admin = new(Connections);
    private readonly BillingData _billing = new(Connections);
    private readonly TrialEmailData _trial = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<(int UserId, int TenantId)> _created = [];
    private int _userId;
    private int _tenantId;

    private static readonly Dictionary<string, string> Answers = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    public async Task InitializeAsync() => (_userId, _tenantId) = await CreateAsync("owner", "search");

    private async Task<(int UserId, int TenantId)> CreateAsync(string name, string? heardFrom)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"{name}-{_suffix}@test.complice.local" });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Trial Extension Test {name}", "en", Answers,
            heardFrom: heardFrom)).User!.TenantId!.Value;
        _created.Add((userId, tenantId));
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        foreach (var (userId, tenantId) in _created)
            await connection.ExecuteAsync("""
                DELETE FROM ops.TrialExtension WHERE TenantId = @TenantId;
                DELETE FROM ops.TrialEmail WHERE TenantId = @TenantId;
                DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
                UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM billing.Subscription WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { UserId = userId, TenantId = tenantId });
    }

    private async Task AgeAsync(int days)
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -@Days, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
            new { Days = days, TenantId = _tenantId });
    }

    private static void Near(DateTime expected, DateTime actual) =>
        Assert.True(Math.Abs((expected - actual).TotalMinutes) < 2, $"expected about {expected:u}, got {actual:u}");

    [Fact]
    public async Task Extending_a_trial_adds_the_days_to_its_end_and_shows_in_the_activity()
    {
        var before = (await _billing.GetPlanAsync(_tenantId))!;
        Assert.Equal(14, before.TrialDaysLeft(DateTime.UtcNow));

        var result = await _admin.ExtendTrialAsync(_tenantId, 28, Operator);
        Assert.Equal(ExtendTrialStatus.Extended, result.Status);
        Near(before.TrialEndsUtc.AddDays(28), result.TrialEndsUtc!.Value);

        var after = (await _billing.GetPlanAsync(_tenantId))!;
        Assert.Equal((Access.Trial, 42), (after.Access, after.TrialDaysLeft(DateTime.UtcNow)));
        Near(result.TrialEndsUtc.Value, after.TrialEndsUtc);
        Assert.Equal(after.TrialEndsUtc, Assert.Single(await _admin.BusinessesAsync($"owner-{_suffix}")).TrialEndsUtc);

        var activity = (await _admin.ActivityAsync()).First(a => a.TenantId == _tenantId);
        Assert.Equal(("trial.extended", Operator, "Trial Extension Test owner", 28),
            (activity.ActionCode, activity.OperatorEmail, activity.LegalName, activity.Days));
        Near(before.TrialEndsUtc, activity.PreviousEndsUtc);

        // A second extension counts from the new end.
        Assert.Equal(ExtendTrialStatus.Extended, (await _admin.ExtendTrialAsync(_tenantId, 7, Operator)).Status);
        Assert.Equal(49, (await _billing.GetPlanAsync(_tenantId))!.TrialDaysLeft(DateTime.UtcNow));
    }

    [Fact]
    public async Task An_ended_trial_starts_again_from_today_and_the_ending_email_can_go_again()
    {
        await AgeAsync(30);
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("""
                UPDATE auth.AppUser SET CreatedUtc = DATEADD(DAY, -30, SYSUTCDATETIME()) WHERE UserId = @UserId;
                INSERT ops.TrialEmail (TenantId, EmailCode, SentUtc, EmailsQueued) VALUES
                    (@TenantId, 'welcome', DATEADD(DAY, -30, SYSUTCDATETIME()), 1),
                    (@TenantId, 'day7', DATEADD(DAY, -23, SYSUTCDATETIME()), 1),
                    (@TenantId, 'ending', DATEADD(DAY, -18, SYSUTCDATETIME()), 1);
                """, new { UserId = _userId, TenantId = _tenantId });
        Assert.Equal(Access.Free, (await _billing.GetPlanAsync(_tenantId))!.Access);
        Assert.DoesNotContain(_tenantId, await _trial.ListDueAsync(DateTime.UtcNow));

        var result = await _admin.ExtendTrialAsync(_tenantId, 14, Operator);
        Near(DateTime.UtcNow.AddDays(14), result.TrialEndsUtc!.Value);
        var plan = (await _billing.GetPlanAsync(_tenantId))!;
        Assert.Equal((Access.Trial, 14), (plan.Access, plan.TrialDaysLeft(DateTime.UtcNow)));

        // The worker picks the business up again, and the "trial ending" email is due 2 days before the new end.
        Assert.Contains(_tenantId, await _trial.ListDueAsync(DateTime.UtcNow));
        Assert.Null(await _trial.NextAsync(_tenantId, DateTime.UtcNow));
        Assert.Equal("ending", (await _trial.NextAsync(_tenantId, DateTime.UtcNow.AddDays(12).AddHours(1)))!.EmailCode);
    }

    [Fact]
    public async Task Bad_days_a_paid_business_and_a_closed_one_are_refused()
    {
        Assert.Equal(ExtendTrialStatus.BadDays, (await _admin.ExtendTrialAsync(_tenantId, 0, Operator)).Status);
        Assert.Equal(ExtendTrialStatus.BadDays, (await _admin.ExtendTrialAsync(_tenantId, 91, Operator)).Status);
        await using (var direct = await Connections.OpenForOperatorAsync())
        {
            var error = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => direct.ExecuteAsync("ops.Admin_ExtendTrial",
                new { TenantId = _tenantId, Days = 365, OperatorEmail = Operator }, commandType: System.Data.CommandType.StoredProcedure));
            Assert.Equal(50110, error.Number);
        }

        await using (var tenant = await Connections.OpenForTenantAsync(_tenantId))
            await tenant.ExecuteAsync("INSERT billing.Subscription (TenantId, StripeSubscriptionId, PlanCode, Status) VALUES (@TenantId, 'sub_test', 'essentials', 'active')",
                new { TenantId = _tenantId });
        Assert.Equal(ExtendTrialStatus.AlreadyPaid, (await _admin.ExtendTrialAsync(_tenantId, 28, Operator)).Status);

        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, 30, SYSUTCDATETIME()))",
                new { TenantId = _tenantId });
        Assert.Equal(ExtendTrialStatus.NotFound, (await _admin.ExtendTrialAsync(_tenantId, 28, Operator)).Status);
        Assert.Equal(ExtendTrialStatus.NotFound, (await _admin.ExtendTrialAsync(-1, 28, Operator)).Status);
        Assert.DoesNotContain(await _admin.ActivityAsync(), a => a.TenantId == _tenantId);
    }

    [Fact]
    public async Task The_sign_up_answer_is_kept_on_the_business_and_an_unknown_one_is_dropped()
    {
        var (_, unknown) = await CreateAsync("unknown", "billboard");
        var (_, none) = await CreateAsync("none", null);
        await using var connection = await Connections.OpenForOperatorAsync();
        var stored = (await connection.QueryAsync<(int TenantId, string? HeardFrom)>(
            "SELECT TenantId, HeardFrom FROM tenant.Tenant WHERE TenantId IN @Ids", new { Ids = new[] { _tenantId, unknown, none } }))
            .ToDictionary(r => r.TenantId, r => r.HeardFrom);
        Assert.Equal("search", stored[_tenantId]);
        Assert.Null(stored[unknown]);
        Assert.Null(stored[none]);
        Assert.Equal(["search", "ai_assistant", "accountant", "word_of_mouth", "social", "association", "other"], HeardFrom.Codes);
        Assert.Null(HeardFrom.Clean("billboard"));
    }

    [Fact]
    public async Task The_funnel_counts_sign_ups_activation_and_paid_by_month_and_by_answer()
    {
        var before = await _admin.FunnelAsync();
        FunnelRow Source(AdminFunnel f) => f.BySource.FirstOrDefault(r => r.HeardFrom == "association") ?? new FunnelRow();
        var month = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        FunnelRow Month(AdminFunnel f) => f.ByMonth.FirstOrDefault(r => r.Month == month) ?? new FunnelRow();

        var (userId, tenantId) = await CreateAsync("association", "association");
        var policies = new PolicyData(Connections);
        var template = (await policies.GetVersionAsync("ON", "harassment_policy"))!;
        await policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"),
            // The adoption date is a Toronto date: after 7 pm in winter the UTC date is already tomorrow, which is refused.
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto"))));
        await using (var tenant = await Connections.OpenForTenantAsync(tenantId))
            await tenant.ExecuteAsync("INSERT billing.Subscription (TenantId, StripeSubscriptionId, PlanCode, Status) VALUES (@TenantId, 'sub_test2', 'essentials', 'canceled')",
                new { TenantId = tenantId });

        var after = await _admin.FunnelAsync();
        Assert.Equal((1, 1, 1), (Source(after).SignUps - Source(before).SignUps, Source(after).Activated - Source(before).Activated,
            Source(after).Paid - Source(before).Paid));
        // Other test classes add and remove businesses at the same time: the month only has to count this one.
        Assert.True(Month(after).SignUps >= 1 && Month(after).Activated >= 1 && Month(after).Paid >= 1);

        Assert.Equal(33, FunnelRow.Percent(1, 3));
        Assert.Equal(50, FunnelRow.Percent(1, 2));
        Assert.Null(FunnelRow.Percent(0, 0));
    }
}
