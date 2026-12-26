using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Guides;
using Complice.Core.Hiring;
using Complice.Core.Tenants;
using Complice.Core.Tools;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Roadmap #121, the Ontario job posting builder: the rules it applies (O. Reg. 476/24, s. 1: 25 employees; s. 4: a
/// range of at most $50,000 a year; s. 3: no pay needed above $200,000), the text it writes, and its page.
/// </summary>
public class JobPostingBuilderTests
{
    private static JobPostingInput Input(decimal? min = 55_000m, decimal? max = 65_000m, PayPeriod period = PayPeriod.Year,
        bool? vacancy = true, bool? ai = false, int? employees = 30, string? qualifications = null, decimal? hours = null) => new()
    {
        Title = "Line cook",
        Duties = "Prepare meals on the line.\nKeep the station clean.",
        Qualifications = qualifications,
        PayMin = min, PayMax = max, PayPeriod = period, HoursPerWeek = hours,
        ExistingVacancy = vacancy, UsesAi = ai, EmployeeCount = employees,
    };

    private static PostingItem Item(PostingAssessment a, string code) => a.Items.Single(i => i.Code == code);

    [Theory]
    [InlineData(null, PostingRulesApply.Unknown)]
    [InlineData(0, PostingRulesApply.No)]
    [InlineData(24, PostingRulesApply.No)]
    [InlineData(25, PostingRulesApply.Yes)]
    [InlineData(400, PostingRulesApply.Yes)]
    public void The_rules_apply_from_25_employees_on_the_posting_day(int? employees, PostingRulesApply expected)
    {
        Assert.Equal(25, JobPostingBuilder.EmployeeThreshold);
        Assert.Equal(expected, JobPostingBuilder.RulesApply(employees));
        Assert.Equal(expected, JobPostingBuilder.Assess(Input(employees: employees)).RulesApply);
    }

    [Theory]
    [InlineData("n20_24", 20)]
    [InlineData("n25_49", 25)]
    [InlineData("n100_plus", 100)]
    [InlineData("n1_5", 1)]
    [InlineData(null, null)]
    [InlineData("yes", null)]
    public void The_profile_band_gives_the_side_of_the_threshold(string? band, int? expected) =>
        Assert.Equal(expected, JobPostingBuilder.EmployeesFromBand(band));

    [Theory]
    [InlineData(50_000, 100_000, PayPeriod.Year, false)]    // exactly $50,000 wide: allowed ("shall not exceed")
    [InlineData(50_000, 100_000.01, PayPeriod.Year, true)]
    [InlineData(40_000, 95_000, PayPeriod.Year, true)]      // the guide's example: $55,000 wide
    [InlineData(85_000, 135_000, PayPeriod.Year, false)]    // ontario.ca's allowed example
    [InlineData(85_000, 140_000, PayPeriod.Year, true)]     // ontario.ca's refused example
    [InlineData(4_000, 8_000, PayPeriod.Month, false)]      // $48,000 a year
    [InlineData(4_000, 8_500, PayPeriod.Month, true)]       // $54,000 a year
    [InlineData(20, 44, PayPeriod.Hour, false)]             // $24 × 40 h × 52 = $49,920
    [InlineData(20, 45, PayPeriod.Hour, true)]              // $52,000
    public void A_range_wider_than_50000_a_year_is_flagged(double low, double high, PayPeriod period, bool tooWide)
    {
        var assessment = JobPostingBuilder.Assess(Input((decimal)low, (decimal)high, period));
        Assert.Empty(assessment.Errors);
        Assert.Equal(tooWide, assessment.RangeTooWide);
        Assert.Equal(tooWide ? PostingItemStatus.Warning : PostingItemStatus.Included, Item(assessment, "pay").Status);
    }

    [Fact]
    public void Fewer_hours_a_week_narrow_an_hourly_range()
    {
        Assert.True(JobPostingBuilder.Assess(Input(20, 45, PayPeriod.Hour)).RangeTooWide);
        Assert.False(JobPostingBuilder.Assess(Input(20, 45, PayPeriod.Hour, hours: 30)).RangeTooWide);   // $25 × 30 × 52 = $39,000
        Assert.Contains("hours_invalid", JobPostingBuilder.Assess(Input(20, 45, PayPeriod.Hour, hours: 90)).Errors);
    }

    [Fact]
    public void Above_200000_a_year_the_pay_is_exempt_and_no_width_warning_shows()
    {
        var top = JobPostingBuilder.Assess(Input(150_000, 210_000));   // ontario.ca's example: ends above $200,000
        Assert.False(top.RangeTooWide);
        Assert.Equal("exempt", Item(top, "pay").Detail);
        var atLimit = JobPostingBuilder.Assess(Input(200_000, null));
        Assert.Null(Item(atLimit, "pay").Detail);   // "more than $200,000": $200,000 itself is not exempt
    }

    [Fact]
    public void Missing_answers_are_listed_and_never_reported_as_included()
    {
        var a = JobPostingBuilder.Assess(Input(min: null, max: null, vacancy: null, ai: null));
        Assert.Equal(PostingItemStatus.Missing, Item(a, "pay").Status);
        Assert.Equal(PostingItemStatus.Missing, Item(a, "vacancy").Status);
        Assert.Equal(PostingItemStatus.Missing, Item(a, "ai").Status);
        Assert.Equal(3, a.ToFix);

        var none = JobPostingBuilder.Assess(Input(ai: false));
        Assert.Equal(PostingItemStatus.NotNeeded, Item(none, "ai").Status);
        Assert.Equal(0, none.ToFix);
    }

    [Fact]
    public void Wrong_pay_and_empty_fields_are_errors()
    {
        Assert.Contains("pay_order", JobPostingBuilder.Assess(Input(70_000, 60_000)).Errors);
        Assert.Contains("pay_invalid", JobPostingBuilder.Assess(Input(-1, 10)).Errors);
        var empty = JobPostingBuilder.Assess(new JobPostingInput());
        Assert.Contains("title_required", empty.Errors);
        Assert.Contains("duties_required", empty.Errors);
    }

    [Fact]
    public void Canadian_experience_in_the_owner_s_text_is_flagged()
    {
        var a = JobPostingBuilder.Assess(Input(qualifications: "Two years of Canadian experience required."));
        Assert.Equal(PostingItemStatus.Warning, Item(a, "canadian_experience").Status);
        Assert.Contains("Canadian experience", Item(a, "canadian_experience").Detail);
        Assert.Equal(PostingItemStatus.Included, Item(JobPostingBuilder.Assess(Input(qualifications: "Two years in a kitchen.")), "canadian_experience").Status);
    }

    [Fact]
    public void The_text_includes_the_statements_in_each_language()
    {
        var input = Input(18.5m, 21m, PayPeriod.Hour, vacancy: true, ai: true);
        var en = JobPostingBuilder.Compose(input, "en");
        Assert.StartsWith("Line cook\n\nPrepare meals on the line.\nKeep the station clean.", en);
        Assert.Contains("Pay: $18.50 to $21 an hour.", en);
        Assert.Contains("This posting is for an existing vacancy.", en);
        Assert.Contains("We use artificial intelligence to screen, assess or select applicants for this position.", en);

        var fr = JobPostingBuilder.Compose(input with { ExistingVacancy = false, PayMin = 55_000m, PayMax = 65_000m, PayPeriod = PayPeriod.Year }, "fr");
        Assert.Contains("Rémunération\u00A0: de 55\u00A0000\u00A0$ à 65\u00A0000\u00A0$ par année.", fr);
        Assert.Contains("Cette offre ne vise pas un poste vacant existant.", fr);
        Assert.Contains("intelligence artificielle", fr);

        // No AI used, no vacancy answer, no pay: no statement is invented.
        var bare = JobPostingBuilder.Compose(Input(null, null, vacancy: null, ai: false), "en");
        Assert.DoesNotContain("Pay:", bare);
        Assert.DoesNotContain("vacancy", bare);
        Assert.DoesNotContain("artificial intelligence", bare);
        Assert.Equal("$22.50", JobPostingBuilder.Money(22.5m, false));
        Assert.Equal("4\u00A0500\u00A0$", JobPostingBuilder.Money(4500m, true));
    }

    [Fact]
    public void The_pdf_is_a_pdf()
    {
        var pdf = JobPostingPdf.Generate("Bistro Test", JobPostingBuilder.Compose(Input(), "fr"), "Brouillon");
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    [Fact]
    public void The_page_shows_the_notice_the_sources_and_never_says_complies()
    {
        var page = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "JobPostings.cshtml"));
        var model = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "JobPostings.cshtml.cs"));
        Assert.Contains("data-job-post-notice", page);
        Assert.Contains("T[\"JobPostNotice\"]", page);
        Assert.Contains("https://www.ontario.ca/laws/statute/00e41", page);
        Assert.Contains("https://www.ontario.ca/laws/regulation/r24476", page);
        Assert.Contains("https://www.ontario.ca/fr/lois/reglement/r24476", page);
        Assert.Contains("profile.JurisdictionCode != \"ON\"", model);   // Ontario businesses only: others get 404

        // Each item has a rule, a status, an act source; pay, AI and the follow-up a regulation source too; in both languages.
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var texts = Texts(file);
            foreach (var code in new[] { "pay", "vacancy", "ai", "canadian_experience", "interview_follow_up", "keep_copies" })
            {
                Assert.True(texts.ContainsKey("JobPostItem_" + code), $"{file}: JobPostItem_{code}");
                Assert.True(texts.ContainsKey("JobPostRule_" + code), $"{file}: JobPostRule_{code}");
                Assert.Matches(@"(s\.|art\.|par\.) (8\.[2-6]|15 \(7\.1\))", texts["JobPostSourceAct_" + code]);
            }
            foreach (var code in new[] { "pay", "ai", "interview_follow_up" })
                Assert.Contains("476/24", texts["JobPostSourceReg_" + code]);
            foreach (var status in Enum.GetNames<PostingItemStatus>())
                Assert.True(texts.ContainsKey("JobPostStatus_" + status), $"{file}: JobPostStatus_{status}");
            foreach (var band in new[] { "n1_5", "n6_9", "n10_19", "n20_24", "n25_49", "n50_99", "n100_plus" })
                Assert.True(texts.ContainsKey("JobPostBand_" + band), $"{file}: JobPostBand_{band}");

            // A tool, not a review: no text of the builder says the posting complies or is compliant.
            foreach (var (key, value) in texts.Where(kv => kv.Key.StartsWith("JobPost") || kv.Key.StartsWith("DashJobPost")))
            {
                var claim = System.Text.RegularExpressions.Regex.Replace(value, @"(not a statement that the posting complies|n'affirme pas que l'offre est conforme|ne dit pas qu'une offre est conforme|or say that a posting complies|garantie de conformité|guarantee of compliance)", "");
                Assert.DoesNotMatch(@"(?i)\bcompl(y|ies|iant)\b|\bconforme\b", claim);
            }
            Assert.Contains(file.Contains(".fr.") ? "aucune garantie de conformité" : "no guarantee of compliance", texts["JobPostNotice"]);
        }

        // The "?" link opens the guide's contents (no user guide page covers the builder yet) and the dashboard and the
        // job posting rule link to it.
        Assert.Equal("/en/user-guide", UserGuide.HelpPath("/App/JobPostings", "en"));
        Assert.Contains("asp-page=\"/App/JobPostings\"", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Index.cshtml")));
        Assert.Contains("asp-page=\"/App/JobPostings\"", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Obligation.cshtml")));
    }
}

/// <summary>Roadmap #121: saved job postings, per business, Ontario only, with Row-Level Security.</summary>
public class JobPostingDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly JobPostingData _postings = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];
    private int _ownerId, _tenantId, _otherOwnerId, _otherTenantId, _quebecOwnerId, _quebecTenantId;

    public async Task InitializeAsync()
    {
        (_ownerId, _tenantId) = await BusinessAsync("owner", "ON");
        (_otherOwnerId, _otherTenantId) = await BusinessAsync("other", "ON");
        (_quebecOwnerId, _quebecTenantId) = await BusinessAsync("quebec", "QC");
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name, string province)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"{name}-{_suffix}@test.complice.local" });
        _users.Add(userId);
        var answers = province == "ON"
            ? new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n25_49", ["sector"] = "retail", ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no" }
            : new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n25_49", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no" };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, province, $"Job Posting Test {name}", "en", answers)).User!.TenantId!.Value;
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
                DELETE FROM tenant.JobPosting WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = _users });
    }

    private static JobPostingInput Posting(string title = "Server") => new()
    {
        Title = title, Duties = "Serve tables.", PayMin = 18.5m, PayMax = 21m, PayPeriod = PayPeriod.Hour, HoursPerWeek = 30,
        ExistingVacancy = true, UsesAi = false, EmployeeCount = 30,
    };

    [Fact]
    public async Task A_posting_is_saved_reopened_updated_and_deleted()
    {
        var saved = await _postings.SaveAsync(_tenantId, _ownerId, null, Posting());
        Assert.Equal(SaveJobPostingStatus.Saved, saved.Status);
        var id = saved.JobPostingId!.Value;

        var listed = Assert.Single(await _postings.ListAsync(_tenantId, _ownerId));
        Assert.Equal("Server", listed.Title);
        Assert.Equal(PayPeriod.Hour, listed.ToInput().PayPeriod);
        Assert.Equal(30m, listed.HoursPerWeek);
        Assert.True(listed.ExistingVacancy);
        Assert.Equal(Posting() with { Qualifications = null }, listed.ToInput());

        Assert.Equal(SaveJobPostingStatus.Saved, (await _postings.SaveAsync(_tenantId, _ownerId, id, Posting("Head server") with { PayPeriod = PayPeriod.Year, PayMin = 50_000, PayMax = 60_000 })).Status);
        var updated = Assert.Single(await _postings.ListAsync(_tenantId, _ownerId));
        Assert.Equal("Head server", updated.Title);
        Assert.Null(updated.HoursPerWeek);   // hours only for hourly pay

        Assert.True(await _postings.DeleteAsync(_tenantId, _ownerId, id));
        Assert.Empty(await _postings.ListAsync(_tenantId, _ownerId));
        Assert.False(await _postings.DeleteAsync(_tenantId, _ownerId, id));
    }

    [Fact]
    public async Task The_procedure_refuses_quebec_businesses_empty_titles_and_bad_pay()
    {
        Assert.Equal(SaveJobPostingStatus.OntarioOnly, (await _postings.SaveAsync(_quebecTenantId, _quebecOwnerId, null, Posting())).Status);
        Assert.Equal(SaveJobPostingStatus.TitleRequired, (await _postings.SaveAsync(_tenantId, _ownerId, null, Posting("  "))).Status);
        Assert.Equal(SaveJobPostingStatus.PayInvalid, (await _postings.SaveAsync(_tenantId, _ownerId, null, Posting() with { PayMin = 30, PayMax = 20 })).Status);
        Assert.Equal(SaveJobPostingStatus.NotAllowed, (await _postings.SaveAsync(_tenantId, _otherOwnerId, null, Posting())).Status);
    }

    [Fact]
    public async Task One_business_never_sees_changes_or_deletes_another_business_postings()
    {
        var id = (await _postings.SaveAsync(_tenantId, _ownerId, null, Posting("Mine"))).JobPostingId!.Value;
        Assert.Empty(await _postings.ListAsync(_otherTenantId, _otherOwnerId));
        Assert.Empty(await _postings.ListAsync(_tenantId, _otherOwnerId));   // another business's person, this business's id
        Assert.Equal(SaveJobPostingStatus.NotFound, (await _postings.SaveAsync(_otherTenantId, _otherOwnerId, id, Posting("Theirs"))).Status);
        Assert.False(await _postings.DeleteAsync(_otherTenantId, _otherOwnerId, id));
        Assert.False(await _postings.DeleteAsync(_tenantId, _otherOwnerId, id));
        Assert.Equal("Mine", Assert.Single(await _postings.ListAsync(_tenantId, _ownerId)).Title);
    }
}
