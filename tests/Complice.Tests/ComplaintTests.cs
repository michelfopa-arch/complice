using Complice.Core.Complaints;
using Complice.Core.Data;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>The next step of a complaint case and when it is due (roadmap #25). No database.</summary>
public class ComplaintStepTests
{
    private static readonly DateTime Received = new(2026, 9, 1);

    private static ComplaintCase Case(DateTime? started = null, DateTime? ended = null, DateTime? sent = null) => new()
    {
        ComplaintCaseId = 1, Reference = "2026-01", ReceivedOn = Received,
        InvestigationStartedOn = started, InvestigationEndedOn = ended, ResultsSentOn = sent,
    };

    [Fact]
    public void The_investigation_aims_to_end_90_days_after_the_complaint_and_the_results_10_days_after_it_ends()
    {
        var opened = Case();
        Assert.Equal((ComplaintStep.StartInvestigation, new DateOnly(2026, 11, 30)), (opened.NextStep, opened.NextDueOn!.Value));

        var started = Case(started: Received.AddDays(2));
        Assert.Equal((ComplaintStep.FinishInvestigation, new DateOnly(2026, 11, 30)), (started.NextStep, started.NextDueOn!.Value));

        var ended = Case(started: Received.AddDays(2), ended: new DateTime(2026, 10, 15));
        Assert.Equal((ComplaintStep.SendResults, new DateOnly(2026, 10, 25)), (ended.NextStep, ended.NextDueOn!.Value));
        Assert.True(ended.IsOpen);
    }

    [Fact]
    public void A_case_is_late_only_after_its_target_and_never_once_the_results_are_sent()
    {
        var open = Case();
        Assert.False(open.IsLate(new DateOnly(2026, 11, 30)));
        Assert.True(open.IsLate(new DateOnly(2026, 12, 1)));

        var done = Case(Received.AddDays(1), Received.AddDays(20), Received.AddDays(25));
        Assert.Equal(ComplaintStep.Done, done.NextStep);
        Assert.Null(done.NextDueOn);
        Assert.False(done.IsOpen);
        Assert.False(done.IsLate(new DateOnly(2030, 1, 1)));
    }

    [Fact]
    public void Open_cases_count_in_the_weekly_reminder()
    {
        var digest = ReminderDigest.Build([], [], new DateOnly(2026, 12, 12)) with { Complaints = [Case()] };
        Assert.False(digest.IsEmpty);
        Assert.Equal(1, digest.ItemCount);
    }

    [Fact]
    public void Only_the_five_forms_of_the_kit_exist()
    {
        Assert.All(Complaints.Forms, f => Assert.True(Complaints.IsForm(f)));
        Assert.False(Complaints.IsForm("other"));
        Assert.False(Complaints.IsForm(null));
    }
}

/// <summary>
/// The Québec complaint kit (roadmap #70): its own guide, forms and letters on the Québec site only, complete in French
/// and English, gender-neutral French. Ontario keeps its five forms and its Ontario guide.
/// </summary>
public class QuebecComplaintKitTests
{
    private static readonly Complice.Core.Guides.GuideLibrary Guides = new();

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Partial(string name) => File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", name));

    [Fact]
    public void Quebec_has_its_own_forms_with_the_acknowledgement_and_Ontario_never_gets_them()
    {
        Assert.Equal(["complaint", "acknowledgement", "interview", "results-complainant", "results-respondent", "file-checklist"], Complaints.FormsFor("QC"));
        Assert.True(Complaints.IsForm("acknowledgement", "QC"));
        Assert.False(Complaints.IsForm("acknowledgement", "ON"));
        Assert.False(Complaints.IsForm("acknowledgement"));
        Assert.Equal(Complaints.Forms, Complaints.FormsFor("ON"));
    }

    [Fact]
    public void Each_site_shows_the_steps_of_its_own_province()
    {
        var quebec = Guides.Find(Complaints.GuideSlugFor("QC"), "QC");
        Assert.NotNull(quebec);
        Assert.Equal("plainte-harcelement-quebec", quebec!.SlugFr);
        Assert.Null(Guides.Find(Complaints.GuideSlugFor("QC"), "ON"));    // never on the Ontario domain
        Assert.Null(Guides.Find(Complaints.GuideSlugFor("ON"), "QC"));    // Ontario guidance never on the Québec site
        Assert.NotNull(Guides.Find(Complaints.GuideSlugFor("ON"), "ON"));
    }

    [Fact]
    public void The_Quebec_guide_gives_the_law_and_the_CNESST_dates_in_both_languages_from_Quebec_sources()
    {
        var guide = Guides.Find("quebec-harassment-complaint", "QC")!;
        Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/", s.Url));
        Assert.Contains("81.19", guide.Fr.Answer);
        Assert.Contains("81.19", guide.En.Answer);
        Assert.Contains(guide.Fr.Notes!, n => n.Contains("2 ans suivant la dernière manifestation") && n.Contains("123.7"));
        Assert.Contains(guide.En.Notes!, n => n.Contains("2 years of the last incident") && n.Contains("123.7"));
        Assert.Contains(guide.Fr.Notes!, n => n.Contains("45 jours"));
        Assert.Contains(guide.Fr.Steps, s => s.Contains("au moins 2 ans"));
        Assert.Contains(guide.En.Steps, s => s.Contains("at least 2 years"));
        Assert.DoesNotContain("Ontario", guide.Fr.Answer + guide.En.Answer + string.Join(" ", guide.Fr.Steps.Concat(guide.En.Steps)));
        var french = string.Join("\n", new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes!));
        Assert.Empty(GenderNeutralFrenchTests.Problems("guide", french));
    }

    [Fact]
    public void The_Quebec_numbers_follow_the_CNESST()
    {
        Assert.Equal((2, 2, 45), (Complaints.QuebecKeepYears, Complaints.QuebecCnesstYears, Complaints.QuebecReprisalDays));
        var closed = new ComplaintCase { ReceivedOn = new(2026, 9, 1), ResultsSentOn = new(2026, 11, 2) };
        Assert.Equal(new DateOnly(2028, 11, 2), closed.KeepUntilQuebec);
        Assert.Null(new ComplaintCase { ReceivedOn = new(2026, 9, 1) }.KeepUntilQuebec);
    }

    [Fact]
    public void Each_Quebec_form_exists_in_French_and_English_and_the_French_is_gender_neutral()
    {
        var fr = Partial("_ComplaintFormQuebecFr.cshtml");
        var en = Partial("_ComplaintFormQuebecEn.cshtml");
        foreach (var code in Complaints.QuebecForms.Where(c => c != "file-checklist"))   // the checklist is the default case
        {
            Assert.Contains($"case \"{code}\":", fr);
            Assert.Contains($"case \"{code}\":", en);
        }
        Assert.Contains("Accusé de réception", fr);
        Assert.Contains("Acknowledgement of receipt", en);
        Assert.Contains("CNESST", fr);
        Assert.DoesNotContain("Ontario", fr + en);
        Assert.DoesNotContain("32.0.7", fr + en);
        var text = System.Text.RegularExpressions.Regex.Replace(fr, @"@\w+[^\s<]*|\b(Line|Box|Check)\(", " ");
        Assert.Empty(GenderNeutralFrenchTests.Problems("_ComplaintFormQuebecFr", text));
    }
}

/// <summary>Complaint cases in the database, for a new test business each time: owner only, paid only, dates checked.</summary>
public class ComplaintDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly ComplaintData _complaints = new(Connections);
    private readonly ReminderData _reminders = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];
    private int _ownerId;
    private int _managerId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_ownerId, _tenantId) = await BusinessAsync("owner");
        await using var connection = await Connections.OpenAsync();
        _managerId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, TenantId, Role) OUTPUT inserted.UserId VALUES (@Email, @TenantId, 'manager')",
            new { Email = Email("manager"), TenantId = _tenantId });
        _users.Add(_managerId);
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        _users.Add(userId);
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Complaint Test {name}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.AppUser SET TenantId = NULL WHERE UserId IN @Users", new { Users = _users });
        foreach (var tenantId in _tenants)
        {
            await connection.ExecuteAsync("""
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.ComplaintCase WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = _users });
    }

    private static ComplaintCaseInput Input(string reference, DateOnly received, DateOnly? started = null, DateOnly? ended = null, DateOnly? sent = null) =>
        new(reference, received, "internal", started, ended, sent);

    [Fact]
    public async Task The_owner_opens_a_case_updates_its_dates_and_deletes_it()
    {
        var opened = await _complaints.SaveAsync(_tenantId, _ownerId, null, Input(" 2026-01 ", Today.AddDays(-30)));
        Assert.Equal(SaveCaseStatus.Saved, opened.Status);
        var id = opened.ComplaintCaseId!.Value;

        var listed = Assert.Single(await _complaints.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("2026-01", ComplaintStep.StartInvestigation, "internal"), (listed.Reference, listed.NextStep, listed.InvestigatorKind));
        Assert.Single(await _complaints.ListOpenAsync(_tenantId));

        var done = Input("2026-01", Today.AddDays(-30), Today.AddDays(-28), Today.AddDays(-5), Today);
        Assert.Equal(SaveCaseStatus.Saved, (await _complaints.SaveAsync(_tenantId, _ownerId, id, done)).Status);
        Assert.Equal(ComplaintStep.Done, Assert.Single(await _complaints.ListAsync(_tenantId, _ownerId)).NextStep);
        Assert.Empty(await _complaints.ListOpenAsync(_tenantId));

        Assert.True(await _complaints.DeleteAsync(_tenantId, _ownerId, id));
        Assert.False(await _complaints.DeleteAsync(_tenantId, _ownerId, id));
        Assert.Empty(await _complaints.ListAsync(_tenantId, _ownerId));
    }

    [Fact]
    public async Task A_manager_neither_sees_nor_changes_cases()
    {
        var id = (await _complaints.SaveAsync(_tenantId, _ownerId, null, Input("A", Today))).ComplaintCaseId!.Value;

        Assert.Empty(await _complaints.ListAsync(_tenantId, _managerId));
        Assert.Equal(SaveCaseStatus.OwnerRequired, (await _complaints.SaveAsync(_tenantId, _managerId, null, Input("B", Today))).Status);
        Assert.Equal(SaveCaseStatus.OwnerRequired, (await _complaints.SaveAsync(_tenantId, _managerId, id, Input("A", Today))).Status);
        Assert.False(await _complaints.DeleteAsync(_tenantId, _managerId, id));
        Assert.Single(await _complaints.ListAsync(_tenantId, _ownerId));
    }

    [Fact]
    public async Task Dates_must_follow_each_other_and_none_may_be_in_the_future()
    {
        async Task<SaveCaseStatus> Save(ComplaintCaseInput input) => (await _complaints.SaveAsync(_tenantId, _ownerId, null, input)).Status;

        Assert.Equal(SaveCaseStatus.DatesInvalid, await Save(Input("A", Today.AddDays(1))));
        Assert.Equal(SaveCaseStatus.DatesInvalid, await Save(Input("A", Today, started: Today.AddDays(-1))));
        Assert.Equal(SaveCaseStatus.DatesInvalid, await Save(Input("A", Today.AddDays(-9), ended: Today)));                 // ended, never started
        Assert.Equal(SaveCaseStatus.DatesInvalid, await Save(Input("A", Today.AddDays(-9), Today.AddDays(-5), Today.AddDays(-6))));
        Assert.Equal(SaveCaseStatus.DatesInvalid, await Save(Input("A", Today.AddDays(-9), Today.AddDays(-5), Today.AddDays(-2), Today.AddDays(-3))));
        Assert.Equal(SaveCaseStatus.ReferenceRequired, await Save(Input("  ", Today)));
        Assert.Equal(SaveCaseStatus.NotFound, (await _complaints.SaveAsync(_tenantId, _ownerId, int.MaxValue, Input("A", Today))).Status);
        Assert.Empty(await _complaints.ListAsync(_tenantId, _ownerId));
    }

    [Fact]
    public async Task After_the_trial_the_free_plan_cannot_open_cases()
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
                new { TenantId = _tenantId });
        }
        Assert.Equal(SaveCaseStatus.PlanRequired, (await _complaints.SaveAsync(_tenantId, _ownerId, null, Input("A", Today))).Status);
    }

    [Fact]
    public async Task One_business_never_sees_or_deletes_another_business_cases()
    {
        var (otherOwner, otherTenant) = await BusinessAsync("other");
        var id = (await _complaints.SaveAsync(_tenantId, _ownerId, null, Input("Mine", Today))).ComplaintCaseId!.Value;

        Assert.Empty(await _complaints.ListAsync(otherTenant, otherOwner));
        Assert.Empty(await _complaints.ListOpenAsync(otherTenant));
        Assert.False(await _complaints.DeleteAsync(otherTenant, otherOwner, id));
        Assert.Equal(SaveCaseStatus.NotFound, (await _complaints.SaveAsync(otherTenant, otherOwner, id, Input("Theirs", Today))).Status);
        Assert.Equal("Mine", Assert.Single(await _complaints.ListAsync(_tenantId, _ownerId)).Reference);
    }

    [Fact]
    public async Task Reminder_recipients_carry_their_role_so_only_the_owner_hears_of_cases()
    {
        var roles = (await _reminders.RecipientsAsync(_tenantId)).ToDictionary(r => r.Email, r => r.Role);
        Assert.Equal("owner", roles[Email("owner")]);
        if (roles.TryGetValue(Email("manager"), out var manager)) Assert.Equal("manager", manager);
    }
}
