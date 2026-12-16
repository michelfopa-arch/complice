using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Roadmap #87, slice G: when automatic reminders to staff may go out, and how many people the weekly email names.</summary>
public class StaffReminderScheduleTests
{
    [Theory]
    [InlineData("2026-12-14T09:00", true)]    // Monday
    [InlineData("2026-12-14T08:59", false)]
    [InlineData("2026-12-18T16:59", true)]    // Friday
    [InlineData("2026-12-18T17:00", false)]
    [InlineData("2026-12-19T11:00", false)]   // Saturday
    [InlineData("2026-12-20T11:00", false)]   // Sunday
    public void Staff_reminders_go_out_on_weekdays_between_9_and_17_in_Toronto(string torontoTime, bool expected) =>
        Assert.Equal(expected, StaffReminderSchedule.IsSendingTime(DateTime.Parse(torontoTime, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void The_weekly_email_names_10_people_and_counts_the_rest()
    {
        var people = Enumerable.Range(1, 14).Select(i => new UnsignedPerson(i, $"Person {i:00}", [100 + i])).ToList();

        var digest = ReminderDigest.Build([], people, new DateOnly(2026, 12, 10));

        Assert.Equal(14, digest.UnsignedPeople.Count);
        Assert.Equal(Enumerable.Range(1, 10), digest.PeopleNamed.Select(p => p.EmployeeId));
        Assert.Equal(4, digest.PeopleNotNamed);
        Assert.Equal(0, ReminderDigest.Build([], people.Take(3), new DateOnly(2026, 12, 10)).PeopleNotNamed);
    }
}

/// <summary>
/// Roadmap #87, slice G: automatic reminders to staff 3 and 7 days after a link was emailed (ops.StaffReminder_ListDue,
/// tenant.StaffReminder_Send), and "Ask for a new link" from an expired link (tenant.SigningLink_Renew). A new test
/// business each time; "now" is moved forward through the procedures' @Now, never by changing the clock.
/// </summary>
public class StaffReminderTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly BusinessData _business = new(Connections);
    private readonly StaffReminderData _reminders = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _policy = [];
    private int _userId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, PreferredCulture) OUTPUT inserted.UserId VALUES (@Email, 'fr')", new { Email = Email("owner") });
        _tenantId = (await _business.CreateAsync(_userId, "ON", "Staff Reminder Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        foreach (var code in new[] { "harassment_policy", "ohs_policy" })
        {
            var template = (await _policies.GetVersionAsync("ON", code))!;
            _policy.Add((await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
                template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value);
        }
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.PaperSignature WHERE TenantId = @TenantId;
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

    private async Task<int> AddAsync(string name, bool withEmail = true) =>
        (await _employees.SaveAsync(_tenantId, null, name, withEmail ? Email(name.ToLowerInvariant()) : null, "Clerk", "en")).EmployeeId!.Value;

    /// <summary>The owner emails the person a link (as "Send" on "Signatures by person" does). Returns the link's secret.</summary>
    private async Task<string> EmailLinkAsync(int employeeId)
    {
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await _employees.RequestSignaturesAsync(_tenantId, _userId, null, [new SignatureRequest(employeeId, token, "Sign", "<p>link</p>", "link")]));
        return token;
    }

    private async Task<IReadOnlyList<DueStaffReminder>> DueAsync(TimeSpan after) =>
        (await _reminders.ListDueAsync(DateTime.UtcNow + after)).Where(d => d.TenantId == _tenantId).ToList();

    private static StaffReminder Reminder(DueStaffReminder due) =>
        new(due.SigningTokenId, due.ReminderNumber, LoginCodes.GenerateLinkToken(), "Reminder", "<p>reminder</p>", "reminder");

    /// <summary>The worker's step for this business: what is due after <paramref name="after"/>, sent.</summary>
    private async Task<int> RemindAsync(TimeSpan after) => await _reminders.SendAsync(_tenantId, (await DueAsync(after)).Select(Reminder));

    private async Task<int> EmailsToAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email(name) });
    }

    private async Task<int> LinksAsync(int employeeId, string channel)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM auth.SigningToken WHERE TenantId = @TenantId AND EmployeeId = @EmployeeId AND Channel = @Channel",
            new { TenantId = _tenantId, EmployeeId = employeeId, Channel = channel });
    }

    private static async Task ExpireAsync(string token)
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.SigningToken SET ExpiresUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TokenHash = @Hash",
            new { Hash = LoginCodes.HashLinkToken(token) });
    }

    private static readonly TimeSpan Days3 = TimeSpan.FromDays(3) + TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Days7 = TimeSpan.FromDays(7) + TimeSpan.FromMinutes(5);

    [Fact]
    public async Task Reminds_3_days_then_7_days_after_the_link_was_emailed_and_never_a_third_time()
    {
        var ana = await AddAsync("Ana");
        await EmailLinkAsync(ana);

        Assert.Empty(await DueAsync(TimeSpan.FromDays(2)));
        var first = Assert.Single(await DueAsync(Days3));
        Assert.Equal((ana, 1), (first.EmployeeId, first.ReminderNumber));
        Assert.Equal(1, await _reminders.SendAsync(_tenantId, [Reminder(first)]));
        // Another app instance with the same list sends nothing twice.
        Assert.Equal(0, await _reminders.SendAsync(_tenantId, [Reminder(first)]));
        Assert.Empty(await DueAsync(Days3));

        var second = Assert.Single(await DueAsync(Days7));
        Assert.Equal((first.SigningTokenId, 2), (second.SigningTokenId, second.ReminderNumber));
        Assert.Equal(1, await RemindAsync(Days7));
        Assert.Empty(await DueAsync(TimeSpan.FromDays(20)));

        Assert.Equal(3, await EmailsToAsync("ana"));   // the request and two reminders
        Assert.Equal(2, await LinksAsync(ana, "reminder"));
        await using (var connection = await Connections.OpenAsync())
        {
            var reminders = (await connection.QueryAsync<(int? Of, string SentTo, int CreatedBy)>(
                "SELECT ReminderOfTokenId, SentTo, CreatedByUserId FROM auth.SigningToken WHERE TenantId = @TenantId AND Channel = 'reminder'",
                new { TenantId = _tenantId })).ToList();
            Assert.All(reminders, r => Assert.Equal((first.SigningTokenId, Email("ana"), _userId), (r.Of!.Value, r.SentTo, r.CreatedBy)));
            Assert.Equal(2, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To AND Subject = 'Reminder' AND IsSensitive = 1 AND JurisdictionCode = 'ON'",
                new { To = Email("ana") }));
        }

        // "Signatures by person" shows the reminders sent since the owner's request, and when the last went.
        var person = Assert.Single(await _employees.PeopleToSignAsync(_tenantId));
        Assert.Equal(2, person.Reminders);
        Assert.NotNull(person.LastRemindedUtc);
        Assert.NotNull(person.LastRequestedUtc);
    }

    [Fact]
    public async Task A_new_emailed_link_starts_the_count_again_and_the_old_one_gets_no_more()
    {
        var ana = await AddAsync("Ana");
        await EmailLinkAsync(ana);
        Assert.Equal(1, await RemindAsync(Days3));
        var old = Assert.Single(await DueAsync(Days7));

        await EmailLinkAsync(ana);   // the owner sends again ("Remind" on the page)

        var fresh = Assert.Single(await DueAsync(Days3));
        Assert.NotEqual(old.SigningTokenId, fresh.SigningTokenId);
        Assert.Equal(1, fresh.ReminderNumber);
        Assert.Equal(0, await _reminders.SendAsync(_tenantId, [Reminder(old)]));   // no longer the latest link
        Assert.Equal(0, (await _employees.PeopleToSignAsync(_tenantId))[0].Reminders);
    }

    [Fact]
    public async Task Stops_when_everything_is_signed_or_the_person_is_archived_or_has_no_email()
    {
        var signed = await AddAsync("Signed");
        var archived = await AddAsync("Archived");
        var noEmail = await AddAsync("Later");
        var viaReminder = await AddAsync("Via");
        foreach (var id in new[] { signed, archived, noEmail, viaReminder }) await EmailLinkAsync(id);

        foreach (var policy in _policy)
            await _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(policy, signed, Today, "en", null));
        await _employees.SetArchivedAsync(_tenantId, archived, true);
        await _employees.SaveAsync(_tenantId, noEmail, "Later", null, "Clerk", "en");

        Assert.Equal(1, await RemindAsync(Days3));   // only "Via"
        Assert.Equal(1, await LinksAsync(viaReminder, "reminder"));

        // "Via" signs everything through the reminder's link: that link is used, so no second reminder.
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.SigningToken SET UsedUtc = SYSUTCDATETIME() WHERE TenantId = @TenantId AND Channel = 'reminder'",
                new { TenantId = _tenantId });
        // The list reads only the links (no names, no business): the others are still listed, and the business's own
        // connection sends nothing for them.
        Assert.DoesNotContain(await DueAsync(Days7), d => d.EmployeeId == viaReminder);
        Assert.Equal(0, await RemindAsync(Days7));
    }

    [Fact]
    public async Task Nothing_goes_when_the_owner_turned_them_off_or_the_business_is_on_the_free_plan()
    {
        Assert.True((await _business.GetAsync(_tenantId))!.StaffRemindersEnabled);
        var ana = await AddAsync("Ana");
        await EmailLinkAsync(ana);

        Assert.True(await _business.SetStaffRemindersAsync(_tenantId, false));
        Assert.False((await _business.GetAsync(_tenantId))!.StaffRemindersEnabled);
        Assert.Equal(0, await RemindAsync(Days3));

        Assert.True(await _business.SetStaffRemindersAsync(_tenantId, true));
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -30, CreatedUtc) WHERE TenantId = @TenantId", new { TenantId = _tenantId });
        Assert.Equal(0, await RemindAsync(Days3));   // the trial ended: a paid feature
        Assert.Equal(0, await LinksAsync(ana, "reminder"));
    }

    [Fact]
    public async Task Only_links_emailed_at_the_owners_request_are_followed_up()
    {
        var ana = await AddAsync("Ana", withEmail: false);
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, ana, LoginCodes.GenerateLinkToken())).Status);

        Assert.Empty(await DueAsync(Days7));
    }

    [Fact]
    public async Task Another_business_cannot_send_a_reminder_of_this_business_link()
    {
        var ana = await AddAsync("Ana");
        await EmailLinkAsync(ana);
        var due = Assert.Single(await DueAsync(Days3));

        var other = await new BusinessData(Connections).CreateAsync(await NewUserAsync(), "ON", "Other Business", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        });
        var otherTenant = other.User!.TenantId!.Value;
        try
        {
            Assert.Equal(0, await _reminders.SendAsync(otherTenant, [Reminder(due)]));
            Assert.Equal(0, await LinksAsync(ana, "reminder"));
        }
        finally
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
                """, new { UserId = other.User.UserId, TenantId = otherTenant });
        }
    }

    private async Task<int> NewUserAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("other" + Guid.NewGuid().ToString("N")[..6]) });
    }

    private SignatureRequest NewLink(int employeeId) => new(employeeId, LoginCodes.GenerateLinkToken(), "New link", "<p>new</p>", "new");

    private static OwnerNote[] Notes(string name) =>
        [new("en", $"{name} asked for a new link", "<p>en</p>", "en"), new("fr", $"{name} a demandé un nouveau lien", "<p>fr</p>", "fr")];

    [Fact]
    public async Task An_expired_link_is_renewed_by_email_to_the_address_on_file_within_the_limits()
    {
        var ana = await AddAsync("Ana");
        var old = await EmailLinkAsync(ana);

        // A valid link cannot be renewed.
        Assert.Equal(RenewOutcome.Nothing, await _employees.RenewLinkAsync(_tenantId, old, NewLink(ana), []));
        await ExpireAsync(old);

        Assert.Equal(RenewOutcome.Sent, await _employees.RenewLinkAsync(_tenantId, old, NewLink(ana), Notes("Ana")));
        Assert.Equal(1, await LinksAsync(ana, "renew"));
        Assert.Equal(2, await EmailsToAsync("ana"));
        Assert.Equal(0, await EmailsToAsync("owner"));
        await using (var connection = await Connections.OpenAsync())
            Assert.Equal(Email("ana"), await connection.ExecuteScalarAsync<string>(
                "SELECT SentTo FROM auth.SigningToken WHERE TenantId = @TenantId AND Channel = 'renew'", new { TenantId = _tenantId }));

        // At most one an hour, three a day.
        Assert.Equal(RenewOutcome.Limit, await _employees.RenewLinkAsync(_tenantId, old, NewLink(ana), []));
        for (var i = 0; i < 2; i++)
        {
            await BackdateRenewalsAsync(TimeSpan.FromHours(2));
            Assert.Equal(RenewOutcome.Sent, await _employees.RenewLinkAsync(_tenantId, old, NewLink(ana), []));
        }
        await BackdateRenewalsAsync(TimeSpan.FromHours(2));
        Assert.Equal(RenewOutcome.Limit, await _employees.RenewLinkAsync(_tenantId, old, NewLink(ana), []));
        Assert.Equal(3, await LinksAsync(ana, "renew"));
        Assert.Equal(4, await EmailsToAsync("ana"));

        // Nothing left to sign: nothing to renew.
        foreach (var policy in _policy)
            await _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(policy, ana, Today, "en", null));
        await BackdateRenewalsAsync(TimeSpan.FromDays(2));
        Assert.Equal(RenewOutcome.Nothing, await _employees.RenewLinkAsync(_tenantId, old, NewLink(ana), []));
    }

    private async Task BackdateRenewalsAsync(TimeSpan by)
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.SigningToken SET CreatedUtc = DATEADD(SECOND, -@Seconds, CreatedUtc) WHERE TenantId = @TenantId AND Channel = 'renew'",
            new { TenantId = _tenantId, Seconds = (int)by.TotalSeconds });
    }

    [Fact]
    public async Task Without_an_email_address_the_owners_are_told_at_most_once_a_day_in_their_language()
    {
        var cleo = await AddAsync("Cleo", withEmail: false);
        var token = LoginCodes.GenerateLinkToken();
        await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, cleo, token);
        await ExpireAsync(token);

        Assert.Equal(RenewOutcome.OwnersTold, await _employees.RenewLinkAsync(_tenantId, token, null, Notes("Cleo")));
        Assert.Equal(RenewOutcome.Limit, await _employees.RenewLinkAsync(_tenantId, token, null, Notes("Cleo")));

        await using var connection = await Connections.OpenAsync();
        var notes = (await connection.QueryAsync<(string Subject, bool IsSensitive)>(
            "SELECT Subject, IsSensitive FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("owner") })).ToList();
        Assert.Equal(("Cleo a demandé un nouveau lien", false), Assert.Single(notes));   // the owner reads French
        Assert.Equal(0, await LinksAsync(cleo, "renew"));   // no link is made, none is shown
    }

    [Fact]
    public async Task Another_business_cannot_renew_this_business_link()
    {
        var ana = await AddAsync("Ana");
        var old = await EmailLinkAsync(ana);
        await ExpireAsync(old);

        Assert.Equal(RenewOutcome.Nothing, await _employees.RenewLinkAsync(1, old, NewLink(ana), []));
        Assert.Equal(0, await LinksAsync(ana, "renew"));
    }
}
