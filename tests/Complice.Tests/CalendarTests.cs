using Complice.Core.Calendar;
using Complice.Core.Data;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>The business calendar: which dates it shows and the .ics file calendar apps read.</summary>
public class CalendarBuildTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);

    private static Obligation Applying(string code, string status = ObligationStatus.Missing, DateTime? nextReview = null) => new()
    {
        ObligationCode = code, TitleEn = code + " en", TitleFr = code + " fr", Status = status, NextReviewOn = nextReview,
        CompletedOn = status == ObligationStatus.Missing ? null : new DateTime(2026, 1, 1),
    };

    private static PublicObligation Rule(string code, DateTime from, DateTime? next = null) =>
        new() { ObligationCode = code, EffectiveFrom = from, NextVersionFrom = next };

    [Fact]
    public void Shows_deadlines_of_obligations_not_done_and_lists_passed_ones_as_overdue()
    {
        var today = new[]
        {
            Applying("report") with { DueOn = new DateTime(2026, 12, 31) },
            Applying("late") with { DueOn = new DateTime(2026, 12, 1) },
        };

        var calendar = ComplianceCalendar.Build(Today, today, [], new Dictionary<DateOnly, IReadOnlyList<Obligation>>());

        Assert.Equal(["DeadlinePassed late 2026-12-01"], calendar.Overdue.Select(i => $"{i.Kind} {i.ObligationCode} {i.Date:yyyy-MM-dd}").ToArray());
        Assert.Equal(["Deadline report 2026-12-31"], calendar.Upcoming.Select(i => $"{i.Kind} {i.ObligationCode} {i.Date:yyyy-MM-dd}").ToArray());
    }

    [Fact]
    public void Sorts_reviews_new_rules_and_changes_by_date()
    {
        var today = new[]
        {
            Applying("harassment", ObligationStatus.ReviewDue, new DateTime(2026, 11, 1)),
            Applying("violence", ObligationStatus.Done, new DateTime(2027, 2, 15)),
            Applying("far", ObligationStatus.Done, new DateTime(2028, 6, 1)),   // beyond 12 months
            Applying("aoda", ObligationStatus.Done),
            Applying("poster"),
            Applying("updated", ObligationStatus.Changed),
        };
        var rules = new[]
        {
            Rule("harassment", new DateTime(2010, 6, 15)), Rule("violence", new DateTime(2010, 6, 15)),
            Rule("far", new DateTime(2000, 1, 1)), Rule("poster", new DateTime(2000, 1, 1)), Rule("updated", new DateTime(2000, 1, 1)),
            Rule("aoda", new DateTime(2012, 1, 1), next: new DateTime(2027, 1, 1)),
            Rule("new_law", new DateTime(2027, 7, 1)),
            Rule("other_size", new DateTime(2027, 3, 1)),   // starts, but not for this business
        };
        var future = new Dictionary<DateOnly, IReadOnlyList<Obligation>>
        {
            [new DateOnly(2027, 1, 1)] = [.. today],
            [new DateOnly(2027, 3, 1)] = [.. today],
            [new DateOnly(2027, 7, 1)] = [.. today, Applying("new_law")],
        };

        var calendar = ComplianceCalendar.Build(Today, today, rules, future);

        Assert.Equal(
            ["Overdue harassment 2026-11-01", "RuleChange aoda 2027-01-01", "Review violence 2027-02-15", "NewRule new_law 2027-07-01"],
            calendar.Items.Select(i => $"{i.Kind} {i.ObligationCode} {i.Date:yyyy-MM-dd}").ToArray());
        Assert.Equal(["poster"], calendar.Missing.Select(o => o.ObligationCode).ToArray());
        Assert.Equal(["updated"], calendar.Changed.Select(o => o.ObligationCode).ToArray());
    }

    [Fact]
    public void Looks_for_rule_dates_within_two_years()
    {
        var rules = new[]
        {
            Rule("a", new DateTime(2000, 1, 1), next: new DateTime(2027, 1, 1)),
            Rule("b", new DateTime(2027, 1, 1)),
            Rule("c", new DateTime(2026, 12, 10)),   // today: already in force
            Rule("d", new DateTime(2029, 1, 1)),     // too far
        };
        Assert.Equal([new DateOnly(2027, 1, 1)], ComplianceCalendar.RuleDates(Today, rules));
    }

    [Fact]
    public void Writes_a_valid_ics_file()
    {
        var items = new[]
        {
            new CalendarItem(new DateOnly(2027, 1, 1), CalendarItemKind.RuleChange, "aoda_report", "Accessibility report",
                "Rapport de conformité en matière d'accessibilité, avec un titre assez long pour être replié; vraiment"),
        };
        var labels = new IcsLabels("Complice: Bistro, Lumière", i => "La règle change : " + i.TitleFr, "Ouvrez l'obligation :");

        var ics = IcsWriter.Write(items, labels, i => "https://example.test/fr/app/obligation/" + i.ObligationCode, new DateTime(2026, 12, 10, 15, 0, 0));

        Assert.StartsWith("BEGIN:VCALENDAR\r\n", ics);
        Assert.EndsWith("END:VCALENDAR\r\n", ics);
        Assert.DoesNotContain("\n", ics.Replace("\r\n", ""));
        Assert.Contains("X-WR-CALNAME:Complice: Bistro\\, Lumière\r\n", ics);
        Assert.Contains("UID:aoda_report-rulechange-20270101@complice\r\n", ics);
        Assert.Contains("DTSTART;VALUE=DATE:20270101\r\n", ics);
        Assert.Contains("DTEND;VALUE=DATE:20270102\r\n", ics);
        Assert.Contains("DTSTAMP:20261210T150000Z\r\n", ics);

        // Lines are folded at 75 bytes; unfolding gives back the escaped summary.
        Assert.All(ics.Split("\r\n"), line => Assert.True(System.Text.Encoding.UTF8.GetByteCount(line) <= 75, line));
        var unfolded = ics.Replace("\r\n ", "");
        Assert.Contains("SUMMARY:La règle change : Rapport de conformité en matière d'accessibilité\\, avec un titre assez long pour être replié\\; vraiment\r\n", unfolded);
        Assert.Contains("DESCRIPTION:Ouvrez l'obligation :\\nhttps://example.test/fr/app/obligation/aoda_report\r\n", unfolded);
    }
}

/// <summary>The calendar and its private feed address against the local database, for a new test business each time.</summary>
public class CalendarDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly ObligationData _obligations = new(Connections);
    private readonly CalendarData _calendars;
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _otherUserId;
    private int _tenantId;

    public CalendarDataTests() => _calendars = new CalendarData(Connections, _obligations);

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"owner-{_suffix}@test.complice.local" });
        _otherUserId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"other-{_suffix}@test.complice.local" });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Calendar Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n25_49", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        // Another test class cleaning up at the same moment can pick this one as a deadlock victim (error 1205, CI
        // 2026-12-21): the cleanup is safe to repeat, so it is tried again.
        for (var attempt = 1; ; attempt++)
        {
            try { await CleanUpAsync(); return; }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 1205 && attempt < 3) { await Task.Delay(200 * attempt); }
        }
    }

    private async Task CleanUpAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM auth.CalendarFeed WHERE TenantId = @TenantId;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId IN (@UserId, @OtherUserId);
            """, new { UserId = _userId, OtherUserId = _otherUserId, TenantId = _tenantId });
    }

    [Fact]
    public async Task Shows_overdue_and_upcoming_reviews_and_rule_changes()
    {
        var today = new DateOnly(2026, 12, 10);
        var applying = await _obligations.ForTenantAsync(_tenantId, today);
        var harassment = applying.Single(o => o.ObligationCode == "harassment_policy");
        var violence = applying.Single(o => o.ObligationCode == "violence_policy");
        Assert.Equal(12, harassment.ReviewMonths);
        Assert.Equal(12, violence.ReviewMonths);

        Assert.Equal(RecordEvidenceStatus.Recorded,
            await _obligations.RecordAsync(_tenantId, _userId, harassment.ObligationId, true, today.AddMonths(-13), null));
        Assert.Equal(RecordEvidenceStatus.Recorded,
            await _obligations.RecordAsync(_tenantId, _userId, violence.ObligationId, true, today.AddMonths(-11), null));

        var calendar = await _calendars.BuildAsync(_tenantId, "ON", today);

        Assert.Contains(calendar.Items, i => i is { Kind: CalendarItemKind.Overdue, ObligationCode: "harassment_policy" } && i.Date == today.AddMonths(-1));
        Assert.Contains(calendar.Items, i => i is { Kind: CalendarItemKind.Review, ObligationCode: "violence_policy" } && i.Date == today.AddMonths(1));
        // The accessibility report applies from 20 employees and has a new version on January 1, 2027.
        Assert.Contains(calendar.Items, i => i is { Kind: CalendarItemKind.RuleChange, ObligationCode: "aoda_report" } && i.Date == new DateOnly(2027, 1, 1));
        Assert.DoesNotContain(calendar.Missing, o => o.ObligationCode is "harassment_policy" or "violence_policy");
    }

    [Fact]
    public async Task Announces_a_rule_before_it_starts()
    {
        // In June 2025 the job posting rules (25+ employees) start on January 1, 2026.
        var calendar = await _calendars.BuildAsync(_tenantId, "ON", new DateOnly(2025, 6, 1));
        Assert.Contains(calendar.Items, i => i is { Kind: CalendarItemKind.NewRule, ObligationCode: "job_postings" } && i.Date == new DateOnly(2026, 1, 1));
    }

    [Fact]
    public async Task A_new_feed_address_replaces_the_old_one()
    {
        Assert.Null(await _calendars.GetFeedAsync(_tenantId));

        var first = await _calendars.CreateFeedAsync(_tenantId, _userId);
        Assert.Equal(_tenantId, await _calendars.FindFeedAsync(first));
        Assert.NotNull((await _calendars.GetFeedAsync(_tenantId))!.LastReadUtc);

        var second = await _calendars.CreateFeedAsync(_tenantId, _userId);
        Assert.Null(await _calendars.FindFeedAsync(first));
        Assert.Equal(_tenantId, await _calendars.FindFeedAsync(second));
        Assert.Null(await _calendars.FindFeedAsync("not-a-real-token"));
    }

    [Fact]
    public async Task Only_a_user_of_the_business_can_create_its_feed()
    {
        var error = await Assert.ThrowsAsync<SqlException>(() => _calendars.CreateFeedAsync(_tenantId, _otherUserId));
        Assert.Equal(50070, error.Number);
    }
}
