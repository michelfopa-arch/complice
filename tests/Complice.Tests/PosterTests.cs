using Complice.Core.Data;
using Complice.Core.Posters;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Which posters apply and where each stands. No database.</summary>
public class PosterStatusTests
{
    private static Poster Poster(string code, string obligation, string? alsoNeeds = null) =>
        new() { PosterCode = code, ObligationCode = obligation, AlsoNeedsObligationCode = alsoNeeds, TitleEn = code, TitleFr = code };

    private static PosterRecord Record(int id, string code, bool posted) =>
        new() { PosterRecordId = id, PosterCode = code, IsPosted = posted, PostedOn = posted ? new DateTime(2026, 12, 1) : null };

    [Fact]
    public void A_poster_needs_its_obligation_and_the_extra_one_when_it_has_one()
    {
        var posters = new[] { Poster("ohs", "ohs_poster"), Poster("violence", "violence_policy", "ohs_policy"), Poster("jhsc", "jhsc") };

        var small = PosterData.Snapshot(posters, ["ohs_poster", "violence_policy"], []);
        Assert.Equal(["ohs"], small.Rows.Select(r => r.Poster.PosterCode));

        var larger = PosterData.Snapshot(posters, ["ohs_poster", "violence_policy", "ohs_policy"], []);
        Assert.Equal(["ohs", "violence"], larger.Rows.Select(r => r.Poster.PosterCode));
    }

    [Fact]
    public void The_latest_record_decides_whether_a_poster_is_up()
    {
        var posters = new[] { Poster("a", "x"), Poster("b", "x"), Poster("c", "x") };
        var records = new[] { Record(1, "a", true), Record(2, "b", true), Record(3, "b", false) };

        var snapshot = PosterData.Snapshot(posters, ["x"], records);

        Assert.Equal([true, false, false], snapshot.Rows.Select(r => r.IsPosted));
        Assert.Equal((1, 2), (snapshot.Posted, snapshot.Missing));
        Assert.Equal(3, snapshot.Rows[1].Latest!.PosterRecordId);
    }

    [Fact]
    public void The_reminder_mentions_posters_not_recorded_as_posted()
    {
        var today = new DateOnly(2026, 12, 11);
        Assert.True(ReminderDigest.Build([], [], today).IsEmpty);
        var digest = ReminderDigest.Build([], [], today, postersMissing: 2);
        Assert.Equal((2, 1), (digest.PostersMissing, digest.ItemCount));
    }
}

/// <summary>Poster records in the database, for a new test business each time.</summary>
public class PosterDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PosterData _posters = new(Connections, new ObligationData(Connections));
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"owner-{_suffix}@test.complice.local" });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Poster Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.PosterRecord WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId });
    }

    private Task<AddPosterStatus> AddAsync(string code, bool posted, DateOnly? on = null, PosterFile? photo = null) =>
        _posters.AddAsync(_tenantId, _userId, new NewPosterRecord(code, posted, on, posted ? "Staff room" : null, photo));

    [Fact]
    public async Task A_business_with_6_to_9_workers_posts_its_policies_but_has_no_committee()
    {
        var codes = (await _posters.ForTenantAsync(_tenantId, "ON", Today)).Rows.Select(r => r.Poster.PosterCode).ToList();
        Assert.Contains("violence_policy_posted", codes);
        Assert.DoesNotContain("esa_poster", codes);   // since 2019 it is given to each employee, not posted
        Assert.DoesNotContain("jhsc_members", codes);
        Assert.Equal(7, (await _posters.PostersAsync("ON")).Count);
    }

    [Fact]
    public async Task Posting_and_taking_down_are_both_kept_and_the_latest_counts()
    {
        var photo = new PosterFile($"tenants/{Guid.NewGuid():N}/posters/x.jpg", "wall.jpg", "image/jpeg");
        Assert.Equal(AddPosterStatus.Added, await AddAsync("ohs_poster", true, Today.AddDays(-3), photo));
        var first = Assert.Single(await _posters.RecordsAsync(_tenantId));
        Assert.Equal(("Staff room", "wall.jpg", $"owner-{_suffix}@test.complice.local"), (first.Location, first.FileName, first.RecordedBy));
        Assert.Equal(photo, await _posters.GetFileAsync(_tenantId, first.PosterRecordId));
        Assert.Null(await _posters.GetFileAsync(_tenantId + 1_000_000, first.PosterRecordId));

        Assert.Equal(AddPosterStatus.Added, await AddAsync("ohs_poster", false));
        var row = (await _posters.ForTenantAsync(_tenantId, "ON", Today)).Rows.Single(r => r.Poster.PosterCode == "ohs_poster");
        Assert.False(row.IsPosted);
        Assert.Equal(2, (await _posters.RecordsAsync(_tenantId)).Count);
    }

    [Fact]
    public async Task Bad_dates_and_unknown_posters_are_refused_and_a_free_plan_cannot_record()
    {
        Assert.Equal(AddPosterStatus.InvalidDate, await AddAsync("ohs_poster", true, Today.AddDays(1)));
        Assert.Equal(AddPosterStatus.InvalidDate, await AddAsync("ohs_poster", true, null));
        Assert.Equal(AddPosterStatus.Invalid, await AddAsync("menu_board", true, Today));

        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
                new { TenantId = _tenantId });
        Assert.Equal(AddPosterStatus.PlanRequired, await AddAsync("ohs_poster", true, Today));
    }
}
