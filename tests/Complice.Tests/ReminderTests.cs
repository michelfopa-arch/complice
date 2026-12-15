using Complice.Core.Data;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

public class ReminderDigestTests
{
    private static readonly DateOnly Today = new(2026, 12, 10);

    private static Obligation Item(string code, string status, DateTime? nextReview = null) => new()
    {
        ObligationCode = code, TitleEn = code, TitleFr = code, Status = status, NextReviewOn = nextReview,
        CompletedOn = status == ObligationStatus.Missing ? null : new DateTime(2026, 1, 1),
    };

    /// <summary>QA2-012: no weekly reminder on the day the business was set up (the welcome email lists the first steps).</summary>
    [Fact]
    public void The_first_weekly_reminder_waits_for_the_next_day()
    {
        Assert.True(ReminderSchedule.IsTooNew(Today, Today));
        Assert.False(ReminderSchedule.IsTooNew(Today.AddDays(-1), Today));
        Assert.False(ReminderSchedule.IsTooNew(Today.AddYears(-1), Today));
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Complice.slnx"))) root = root.Parent!;
        var service = File.ReadAllText(Path.Combine(root.FullName, "src", "Complice.Web", "Reminders", "ReminderService.cs"));
        Assert.Contains("!isTest && ReminderSchedule.IsTooNew(", service);
        // The welcome email lists only the steps left, like the day 7 one.
        var trial = File.ReadAllText(Path.Combine(root.FullName, "src", "Complice.Web", "Reminders", "TrialEmailText.cs"));
        Assert.Equal(2, trial.Split("steps.Where(s => !s.Done)").Length - 1);
    }

    [Fact]
    public void Lists_overdue_upcoming_and_changed_items_and_counts_what_is_left()
    {
        var digest = ReminderDigest.Build(
        [
            Item("late", ObligationStatus.ReviewDue, new DateTime(2026, 11, 1)),
            Item("soon", ObligationStatus.Done, new DateTime(2027, 1, 9)),
            Item("later", ObligationStatus.Done, new DateTime(2027, 1, 10)),
            Item("once", ObligationStatus.Done),
            Item("rule", ObligationStatus.Changed),
            Item("todo1", ObligationStatus.Missing),
            Item("todo2", ObligationStatus.Missing),
        ],
        [new UnsignedPerson(1, "Ana", [11, 12]), new UnsignedPerson(2, "Ben", [])], Today);

        Assert.Equal(["late"], digest.Overdue.Select(o => o.ObligationCode));
        Assert.Equal(["soon"], digest.Upcoming.Select(o => o.ObligationCode));  // 30 days ahead is the last day included
        Assert.Equal(["rule"], digest.Changed.Select(o => o.ObligationCode));
        Assert.Equal(["Ana"], digest.UnsignedPeople.Select(p => p.FullName));
        Assert.Equal(2, digest.MissingCount);
        Assert.Equal(5, digest.ItemCount);
    }

    [Fact]
    public void A_policy_with_a_newer_version_is_listed_and_its_signatures_are_not_chased()
    {
        var digest = ReminderDigest.Build([],
            [new UnsignedPerson(1, "Ana", [11]), new UnsignedPerson(2, "Ben", [11, 12])], Today,
            [new OutdatedPolicy("a", "A", "A", "2027.1", 11)]);

        Assert.Equal(["a"], digest.Outdated.Select(p => p.TemplateCode));
        Assert.Equal(["Ben"], digest.UnsignedPeople.Select(p => p.FullName));
        Assert.Equal([12], digest.UnsignedPeople[0].AdoptedPolicyIds);   // only the policy still current is chased
        Assert.Equal(2, digest.ItemCount);
    }

    [Fact]
    public void Lists_deadlines_within_60_days_apart_from_the_other_things_to_do()
    {
        var digest = ReminderDigest.Build(
        [
            Item("report", ObligationStatus.Missing) with { DueOn = new DateTime(2026, 12, 31) },
            Item("missed", ObligationStatus.Missing) with { DueOn = new DateTime(2026, 11, 30) },
            Item("far", ObligationStatus.Missing) with { DueOn = new DateTime(2027, 6, 30) },
            Item("todo", ObligationStatus.Missing),
        ], [], Today);

        Assert.Equal(["missed", "report"], digest.Deadlines.Select(o => o.ObligationCode));
        Assert.Equal(2, digest.MissingCount);  // "far" and "todo"
        Assert.Equal(3, digest.ItemCount);
    }

    [Fact]
    public void Says_nothing_when_everything_is_done_and_signed()
    {
        var digest = ReminderDigest.Build(
            [Item("done", ObligationStatus.Done, new DateTime(2027, 6, 1)), Item("once", ObligationStatus.Done)],
            [new UnsignedPerson(1, "Ana", [])], Today);

        Assert.True(digest.IsEmpty);
    }
}

/// <summary>The daily check and weekly email limits (ops.fn_ReminderIsDue), with a new test business each time.
/// Times are in 2030 so the app's own reminder runs never interfere.</summary>
public class ReminderDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateTime Start = new(2030, 1, 7, 15, 0, 0, DateTimeKind.Utc);

    private readonly ReminderData _reminders = new(Connections);
    private readonly BusinessData _business = new(Connections);
    private readonly string _email = $"owner-{Guid.NewGuid():N}@test.complice.local";
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, PreferredCulture) OUTPUT inserted.UserId VALUES (@Email, 'fr')", new { Email = _email });
        _tenantId = (await _business.CreateAsync(_userId, "ON", "Reminder Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.ReminderLog WHERE TenantId = @TenantId;
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Email = _email });
    }

    private async Task<bool> IsDueAsync(TimeSpan after) => (await _reminders.ListDueAsync(Start + after)).Contains(_tenantId);

    private ReminderEmail To(string address) => new(address, "Reminder", "<p>hi</p>", "hi");

    [Fact]
    public async Task Sends_to_the_business_users_only_and_at_most_once_a_week()
    {
        Assert.True(await IsDueAsync(TimeSpan.Zero));
        Assert.Equal(["fr"], (await _reminders.RecipientsAsync(_tenantId)).Select(r => r.PreferredCulture));

        var first = await _reminders.RecordAsync(_tenantId, [To(_email), To("stranger@test.complice.local")], nowUtc: Start);
        Assert.Equal(new ReminderRecordResult(true, 1), first);

        // A second app instance arriving an hour later does nothing.
        Assert.False(await IsDueAsync(TimeSpan.FromHours(1)));
        Assert.Equal(new ReminderRecordResult(false, 0), await _reminders.RecordAsync(_tenantId, [To(_email)], nowUtc: Start.AddHours(1)));

        Assert.False(await IsDueAsync(TimeSpan.FromDays(3)));
        Assert.True(await IsDueAsync(TimeSpan.FromHours(165)));
    }

    [Fact]
    public async Task Looks_again_the_next_day_when_there_was_nothing_to_say()
    {
        Assert.Equal(new ReminderRecordResult(true, 0), await _reminders.RecordAsync(_tenantId, [], nowUtc: Start));

        Assert.False(await IsDueAsync(TimeSpan.FromHours(19)));
        Assert.True(await IsDueAsync(TimeSpan.FromHours(21)));
    }

    [Fact]
    public async Task A_test_reminder_always_goes_and_does_not_count()
    {
        await _reminders.RecordAsync(_tenantId, [To(_email)], nowUtc: Start);

        var test = await _reminders.RecordAsync(_tenantId, [To(_email)], isTest: true, nowUtc: Start.AddHours(1));

        Assert.Equal(new ReminderRecordResult(true, 1), test);
        Assert.True(await IsDueAsync(TimeSpan.FromHours(165)));
    }

    [Fact]
    public async Task The_reminder_goes_out_from_the_address_of_the_business_province()
    {
        // The reminder connection has no tenant, so the procedure cannot read the province itself: the service passes it.
        await _reminders.RecordAsync(_tenantId, [To(_email)], nowUtc: Start, jurisdictionCode: "QC");

        await using var connection = await Connections.OpenAsync();
        Assert.Equal("QC", await connection.ExecuteScalarAsync<string>("SELECT JurisdictionCode FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email }));
    }

    [Fact]
    public async Task Reminders_are_on_until_the_owner_turns_them_off()
    {
        Assert.True((await _business.GetAsync(_tenantId))!.RemindersEnabled);

        Assert.True(await _business.SetRemindersAsync(_tenantId, false));

        Assert.False((await _business.GetAsync(_tenantId))!.RemindersEnabled);
    }
    [Fact]
    public async Task Each_user_gets_a_stop_link_and_turning_off_keeps_them_out_of_the_reminder()
    {
        var recipient = Assert.Single(await _reminders.RecipientsAsync(_tenantId));
        Assert.True(recipient.WeeklyReminders);
        Assert.Matches("^[0-9a-f]{64}$", recipient.EmailPrefsToken);
        Assert.Equal(recipient.EmailPrefsToken, Assert.Single(await _reminders.RecipientsAsync(_tenantId)).EmailPrefsToken);

        var account = new Complice.Core.Account.AccountData(Connections);
        var stop = $"https://example.test/fr/email-preferences/{recipient.EmailPrefsToken}";
        await _reminders.RecordAsync(_tenantId, [To(_email) with { UnsubscribeUrl = stop }], isTest: true, nowUtc: Start);
        await using (var connection = await Connections.OpenAsync())
            Assert.Equal(stop, await connection.ExecuteScalarAsync<string>("SELECT ListUnsubscribeUrl FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email }));

        Assert.Equal((_email, true), await account.GetEmailPrefsAsync(recipient.EmailPrefsToken) is { } p ? (p.Email, p.WeeklyReminders) : default);
        Assert.True(await account.UnsubscribeRemindersAsync(recipient.EmailPrefsToken));
        Assert.False((await account.GetEmailPrefsAsync(recipient.EmailPrefsToken))!.WeeklyReminders);
        await using (var connection = await Connections.OpenAsync())
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Email AND Status = 'P'", new { Email = _email }));

        // Opted out: a real run queues nothing for them, a development test still does.
        Assert.Equal(new ReminderRecordResult(true, 0), await _reminders.RecordAsync(_tenantId, [To(_email)], nowUtc: Start.AddDays(8)));
        Assert.Equal(new ReminderRecordResult(true, 1), await _reminders.RecordAsync(_tenantId, [To(_email)], isTest: true, nowUtc: Start.AddDays(8)));

        await account.SetWeeklyRemindersAsync(_userId, true);
        Assert.True(Assert.Single(await _reminders.RecipientsAsync(_tenantId)).WeeklyReminders);
    }

    [Fact]
    public async Task Unknown_or_malformed_stop_links_do_nothing()
    {
        var account = new Complice.Core.Account.AccountData(Connections);
        Assert.Null(await account.GetEmailPrefsAsync(new string('a', 64)));
        Assert.False(await account.UnsubscribeRemindersAsync(new string('a', 64)));
        Assert.False(await account.UnsubscribeRemindersAsync("' OR 1=1 --"));
        Assert.False(await account.UnsubscribeRemindersAsync(new string('A', 64)));
    }
}
