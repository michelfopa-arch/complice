using Complice.Core.Data;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Obligation status and its insert-only history (AD-7), for a new test business each time.</summary>
public class EvidenceTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly BusinessData _business = new(Connections);
    private readonly ObligationData _obligations = new(Connections);
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";
    private int _userId;
    private int _tenantId;

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _email });

        var created = await _business.CreateAsync(_userId, "ON", "Evidence Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n20_24", ["sector"] = "office",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        });
        _tenantId = created.User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId });
    }

    private async Task<Obligation> GetAsync(string code, DateOnly? asOf = null) =>
        Assert.Single(await _obligations.ForTenantAsync(_tenantId, asOf), o => o.ObligationCode == code);

    private Task<RecordEvidenceStatus> RecordAsync(string code, bool isDone, DateOnly? on, string? note = null) =>
        GetAsync(code).ContinueWith(o => _obligations.RecordAsync(_tenantId, _userId, o.Result.ObligationId, isDone, on, note)).Unwrap();

    // The accessibility report: due December 31, 2026 under the rule version in force until 2027 (rules.Obligation.DueOn).
    private static readonly DateOnly BeforeDeadline = new(2026, 12, 10);
    private static readonly DateTime Deadline = new(2026, 12, 31);

    private async Task RecordOnAsync(string code, DateOnly completedOn)
    {
        var obligation = await GetAsync(code, BeforeDeadline);
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        await connection.ExecuteAsync("""
            INSERT INTO tenant.ObligationEvidence (TenantId, ObligationId, IsDone, CompletedOn, RecordedByUserId)
            VALUES (@TenantId, @ObligationId, 1, @CompletedOn, @UserId)
            """, new { TenantId = _tenantId, obligation.ObligationId, CompletedOn = completedOn.ToDateTime(TimeOnly.MinValue), UserId = _userId });
    }

    [Fact]
    public async Task A_report_not_filed_shows_its_deadline()
    {
        var report = await GetAsync("aoda_report", BeforeDeadline);
        Assert.Equal((ObligationStatus.Missing, Deadline), (report.Status, report.DueOn));
        Assert.Null((await GetAsync("ohs_policy", BeforeDeadline)).DueOn);  // no deadline for this rule
    }

    [Fact]
    public async Task A_report_filed_for_an_earlier_deadline_is_due_again_by_the_new_one()
    {
        await RecordOnAsync("aoda_report", new DateOnly(2024, 3, 1));  // three years later would be March 2027

        var report = await GetAsync("aoda_report", BeforeDeadline);
        Assert.Equal((ObligationStatus.Done, Deadline, (DateTime?)null), (report.Status, report.NextReviewOn!.Value, report.DueOn));
        Assert.Equal(ObligationStatus.ReviewDue, (await GetAsync("aoda_report", new DateOnly(2026, 12, 31))).Status);
    }

    [Fact]
    public async Task A_report_filed_in_the_year_before_the_deadline_counts_toward_it()
    {
        await RecordOnAsync("aoda_report", new DateOnly(2026, 6, 1));

        var report = await GetAsync("aoda_report", BeforeDeadline);
        Assert.Equal((ObligationStatus.Done, new DateTime(2029, 6, 1)), (report.Status, report.NextReviewOn!.Value));
    }

    [Fact]
    public async Task A_new_business_has_everything_to_do()
    {
        var all = await _obligations.ForTenantAsync(_tenantId);
        Assert.NotEmpty(all);
        Assert.All(all, o => Assert.Equal(ObligationStatus.Missing, o.Status));
    }

    [Fact]
    public async Task Marking_done_sets_the_next_yearly_review()
    {
        Assert.Equal(RecordEvidenceStatus.Recorded, await RecordAsync("ohs_policy", true, Today, "Posted in the kitchen"));

        var policy = await GetAsync("ohs_policy");
        Assert.Equal(ObligationStatus.Done, policy.Status);
        Assert.Equal(Today.ToDateTime(TimeOnly.MinValue), policy.CompletedOn);
        Assert.Equal(Today.AddMonths(12).ToDateTime(TimeOnly.MinValue), policy.NextReviewOn);
    }

    [Fact]
    public async Task A_policy_done_more_than_a_year_ago_is_due_for_review()
    {
        await RecordAsync("harassment_policy", true, Today.AddMonths(-13));
        Assert.Equal(ObligationStatus.ReviewDue, (await GetAsync("harassment_policy")).Status);
    }

    [Fact]
    public async Task Obligations_without_review_stay_done()
    {
        await RecordAsync("ohs_poster", true, new DateOnly(2015, 1, 1));
        var poster = await GetAsync("ohs_poster");
        Assert.Equal(ObligationStatus.Done, poster.Status);
        Assert.Null(poster.NextReviewOn);
    }

    [Fact]
    public async Task Undoing_adds_to_the_history_and_never_erases()
    {
        await RecordAsync("jhsc", true, Today, "Committee of 2");
        await RecordAsync("jhsc", false, null);

        Assert.Equal(ObligationStatus.Missing, (await GetAsync("jhsc")).Status);
        var history = await _obligations.HistoryAsync(_tenantId, "jhsc");
        Assert.Equal(2, history.Count);
        Assert.False(history[0].IsDone);
        Assert.True(history[1].IsDone);
        Assert.Equal("Committee of 2", history[1].Note);
        Assert.Equal(_email, history[1].RecordedBy);
        Assert.Null(history[1].RecordedByName);   // QT-14: no name on the account: the page says "Recorded on", never the email
    }

    [Fact]
    public async Task Future_dates_and_obligations_that_do_not_apply_are_refused()
    {
        Assert.Equal(RecordEvidenceStatus.InvalidDate, await RecordAsync("jhsc", true, Today.AddDays(1)));

        await using var connection = await Connections.OpenAsync();
        var heights = await connection.QuerySingleAsync<int>(
            "SELECT TOP 1 ObligationId FROM rules.Obligation WHERE ObligationCode = 'working_at_heights'");
        Assert.Equal(RecordEvidenceStatus.NotApplicable,
            await _obligations.RecordAsync(_tenantId, _userId, heights, true, Today, null));
    }

    [Fact]
    public async Task Done_under_an_older_version_of_the_rule_shows_as_changed()
    {
        // The accessibility report rule has a version until 2027-01-01 and a new one from that day.
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            await connection.ExecuteAsync("""
                INSERT INTO tenant.ObligationEvidence (TenantId, ObligationId, IsDone, CompletedOn, RecordedByUserId)
                SELECT @TenantId, ObligationId, 1, '2026-06-01', @UserId
                FROM rules.Obligation WHERE ObligationCode = 'aoda_report' AND EffectiveTo = '2027-01-01'
                """, new { TenantId = _tenantId, UserId = _userId });
        }

        Assert.Equal(ObligationStatus.Done, (await GetAsync("aoda_report", new DateOnly(2026, 12, 31))).Status);
        Assert.Equal(ObligationStatus.Changed, (await GetAsync("aoda_report", new DateOnly(2027, 1, 2))).Status);
    }

    [Fact]
    public async Task Another_business_cannot_see_the_history()
    {
        await RecordAsync("ohs_policy", true, Today);

        await using var other = await Connections.OpenForTenantAsync(1);
        var rows = await other.QueryAsync("tenant.ObligationEvidence_List",
            new { TenantId = _tenantId, ObligationCode = "ohs_policy" }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Empty(rows);
    }
}
