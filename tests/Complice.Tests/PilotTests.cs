using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Support;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// The pilot program (roadmap #58): ops.PilotApplication_Create and ops.Admin_PilotApplications against the local
/// database, and the page, its texts and the banner: both languages, each province's own wording, explicit consent
/// only for the pilot, and the banner on public pages only.
/// </summary>
// ops.Retention_Purge runs here: one test class at a time in this collection (see RetentionPurge).
[Collection(RetentionPurge.Collection)]
public partial class PilotTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly PilotData _pilot = new(Connections);
    private readonly string _email = $"pilot-{Guid.NewGuid():N}@example.com";
    private readonly string _support = $"support-{Guid.NewGuid():N}@example.com";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.PilotApplication WHERE Email = @Email;
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Support;
            """, new { Email = _email, Support = _support });
    }

    private PilotApplication Application(string band = "n20_49", string sector = "food", string business = "Café Soleil") =>
        new("QC", "fr", business, "Alex Roy", _email, band, sector, "Nos politiques ne sont pas à jour.", "J'accepte que Complice me joigne.");

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<T>(sql, new { Email = _email, Support = _support });
    }

    [Fact]
    public async Task Saves_the_application_with_its_consent_and_notifies_the_support_address_only()
    {
        Assert.Equal(PilotOutcome.Saved, await _pilot.CreateAsync(Application(), new EmailMessage(_support, "Pilot application", "<p>x</p>", "x")));

        Assert.Equal("QC|fr|Café Soleil|Alex Roy|n20_49|food|J'accepte que Complice me joigne.", await ScalarAsync<string>(
            "SELECT JurisdictionCode + '|' + Culture + '|' + BusinessName + '|' + ContactName + '|' + EmployeeBand + '|' + Sector + '|' + ConsentText FROM ops.PilotApplication WHERE Email = @Email"));
        Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Support"));
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Email"));
    }

    [Fact]
    public async Task One_address_applies_at_most_three_times_a_day()
    {
        for (var i = 0; i < 3; i++) Assert.Equal(PilotOutcome.Saved, await _pilot.CreateAsync(Application(business: $"Café {i}"), null));
        Assert.Equal(PilotOutcome.Limited, await _pilot.CreateAsync(Application(business: "Café 4"), null));
        Assert.Equal(3, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.PilotApplication WHERE Email = @Email"));
    }

    /// <summary>Pilot ads QA 2026-12-25 m2: Back, then Send again, answers sent without a second row or a second notice.</summary>
    [Fact]
    public async Task The_same_application_sent_again_is_not_saved_twice()
    {
        var notice = new EmailMessage(_support, "Pilot application", "<p>x</p>", "x");
        Assert.Equal(PilotOutcome.Saved, await _pilot.CreateAsync(Application(), notice));
        Assert.Equal(PilotOutcome.Saved, await _pilot.CreateAsync(Application(), notice));
        Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.PilotApplication WHERE Email = @Email"));
        Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Support"));
    }

    [Fact]
    public async Task Refuses_unknown_bands_and_sectors()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _pilot.CreateAsync(Application(band: "n1000"), null));
        await Assert.ThrowsAsync<ArgumentException>(() => _pilot.CreateAsync(Application(sector: "mining"), null));
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.PilotApplication WHERE Email = @Email"));
    }

    [Fact]
    public async Task The_admin_list_shows_the_newest_first()
    {
        await _pilot.CreateAsync(Application(business: "First"), null);
        await _pilot.CreateAsync(Application(business: "Second"), null);
        var mine = (await _pilot.ListAsync(500)).Where(a => a.Email == _email).ToList();
        Assert.Equal(["Second", "First"], mine.Select(a => a.BusinessName));
        Assert.Equal("Nos politiques ne sont pas à jour.", mine[0].Hope);
        Assert.Equal("n20_49", mine[0].EmployeeBand);
    }

    [Fact]
    public async Task Applications_older_than_a_year_are_purged()
    {
        await _pilot.CreateAsync(Application(), null);
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE ops.PilotApplication SET CreatedUtc = DATEADD(DAY, -366, SYSUTCDATETIME()) WHERE Email = @Email", new { Email = _email });

        Assert.True((await new RetentionData(Connections).PurgeAsync()).PilotApplications >= 1);
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.PilotApplication WHERE Email = @Email"));
    }

    [Fact]
    public async Task Keeps_the_source_label_of_the_link_and_shows_it_on_the_admin_list()
    {
        await _pilot.CreateAsync(Application() with { Source = "GAds-Jan" }, null);
        await _pilot.CreateAsync(Application(business: "Sans lien"), null);
        await _pilot.CreateAsync(Application(business: "Bad label") with { Source = "<script>" }, null);

        var mine = (await _pilot.ListAsync(500)).Where(a => a.Email == _email).ToDictionary(a => a.BusinessName, a => a.Source);
        Assert.Equal("gads-jan", mine["Café Soleil"]);
        Assert.Null(mine["Sans lien"]);
        Assert.Null(mine["Bad label"]);
    }

    [Fact]
    public async Task The_database_refuses_a_label_that_is_not_clean()
    {
        await _pilot.CreateAsync(Application(), null);
        await using var connection = await Connections.OpenAsync();
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => connection.ExecuteAsync(
            "UPDATE ops.PilotApplication SET Source = 'Gads Jan' WHERE Email = @Email", new { Email = _email }));
    }

    [Fact]
    public void Cleans_the_source_label()
    {
        Assert.Equal("gads-jan", PilotData.CleanSource("  GADS-jan "));
        Assert.Equal("newsletter-cfib-2027", PilotData.CleanSource("newsletter-cfib-2027"));
        Assert.Null(PilotData.CleanSource(null));
        Assert.Null(PilotData.CleanSource(""));
        Assert.Null(PilotData.CleanSource("gads jan"));
        Assert.Null(PilotData.CleanSource("gads_jan"));
        Assert.Null(PilotData.CleanSource("émission"));
        Assert.Null(PilotData.CleanSource(new string('a', PilotData.MaxSourceLength + 1)));
    }

    [Fact]
    public void The_form_carries_the_label_in_a_hidden_field_and_the_notice_shows_it()
    {
        var page = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "Pilot.cshtml"));
        Assert.Contains("""<input type="hidden" name="src" value="@source" />""", page);
        var model = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "Pilot.cshtml.cs"));
        Assert.Contains("""[BindProperty(SupportsGet = true, Name = "src")]""", model);
        Assert.Contains("""Source: {a.Source ?? "none"}""", model);
        Assert.Contains("t[\"PilotConsent\"].Value, CleanSource)", model);
    }

    [Fact]
    public void Cleans_the_form()
    {
        Assert.Null(PilotData.CleanLine("   ", 100));
        Assert.Equal("Café Soleil inc.", PilotData.CleanLine("  Café   Soleil inc. ", 100));
        Assert.Equal(PilotData.MaxBusinessNameLength, PilotData.CleanLine(new string('a', 500), PilotData.MaxBusinessNameLength)!.Length);
        Assert.True(PilotData.TryCleanHope("  Nos politiques,\r\n\r\n\r\n  le registre.  ", out var hope));
        Assert.Equal("Nos politiques,\n\nle registre.", hope);
        Assert.False(PilotData.TryCleanHope("court", out _));
    }

    [Fact]
    public void The_codes_match_the_database_checks()
    {
        var table = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "ops", "Tables", "PilotApplication.sql"));
        Assert.Contains(string.Join(", ", PilotData.EmployeeBands.Select(b => $"'{b}'")), table);
        Assert.Contains(string.Join(", ", PilotData.Sectors.Select(s => $"'{s}'")), table);
    }

    // --- The page, its texts and the banner ---

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    /// <summary>Every text key the page and the banner use, with the bands and sectors built from codes.</summary>
    private static List<string> KeysUsed() =>
        KeyPattern().Matches(Web("Pages", "Pilot.cshtml")).Select(m => m.Groups[1].Value).Where(k => !k.EndsWith('_'))
            .Concat(["PilotBannerText", "PilotBannerLink", "PilotBannerClose", "FooterPilot", "PilotConsent", "PilotMissing",
                     "PilotHopeTooShort", "PilotConsentMissing", "PilotLimited", "AdminPilotTitle"])
            .Concat(PilotData.EmployeeBands.Select(b => "PilotBand_" + b))
            .Concat(PilotData.Sectors.Select(s => "PilotSector_" + s))
            .Distinct().ToList();

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void Every_text_exists_and_each_province_has_its_own_wording(string file)
    {
        var texts = Texts(file);
        foreach (var key in KeysUsed())
        {
            Assert.True(texts.ContainsKey(key), $"{key} missing in {file}");
            // What the Québec site shows: the Québec text when there is one. Québec content never on the Ontario site.
            var quebec = texts.GetValueOrDefault(key + "__QC") ?? texts[key];
            Assert.DoesNotContain("Ontario", quebec);
            Assert.DoesNotContain("Québec", texts[key]);
        }
        Assert.Contains("Québec", texts["PilotIntro__QC"]);
        Assert.Contains("Ontario", texts["PilotIntro"]);
        Assert.Contains("4", texts["PilotIntro"]);
    }

    /// <summary>The page says what the pilot terms say (docs/marketing/pilot-terms.md): two calls of about 20 minutes.</summary>
    [Theory]
    [InlineData("SharedResource.resx", "Two calls of about 20 minutes: one at the start, one at the end.")]
    [InlineData("SharedResource.fr.resx", "Deux appels d'environ 20 minutes : un au début, un à la fin.")]
    public void The_page_matches_the_pilot_terms(string file, string calls)
    {
        var texts = Texts(file);
        // The page uses a non-breaking space before ":" in French (typography); the terms file a plain one.
        Assert.Equal(calls, texts["PilotAsk2"].Replace('\u00a0', ' '));
        Assert.Contains(calls, File.ReadAllText(Path.Combine(Root(), "docs", "marketing", "pilot-terms.md")));
        foreach (var key in KeysUsed().Where(texts.ContainsKey))
            Assert.DoesNotMatch(@"\b(15|30)[- ]minute", texts[key]);
        foreach (var key in KeysUsed().Select(k => k + "__QC").Where(texts.ContainsKey))
            Assert.DoesNotMatch(@"\b(15|30)[- ]minute", texts[key]);
    }

    /// <summary>
    /// QA2-010: what the page offers and asks is what the terms say, in their words: reports and suggestions read first
    /// (not "go first"), 4 weeks from the first call, quotes without a name, the steps we look at, and the end of the
    /// pilot (no automatic charge, the 3 choices, either side can end it).
    /// </summary>
    [Theory]
    [InlineData("SharedResource.resx", "English")]
    [InlineData("SharedResource.fr.resx", "Français (Québec)")]
    public void The_offer_and_the_asks_are_the_pilot_terms(string file, string section)
    {
        var all = File.ReadAllText(Path.Combine(Root(), "docs", "marketing", "pilot-terms.md")).Replace("\r\n", "\n");
        var start = all.IndexOf("## " + section, StringComparison.Ordinal);
        var end = all.IndexOf("\n## ", start + 3, StringComparison.Ordinal);
        var terms = Plain(end < 0 ? all[start..] : all[start..end]);
        var texts = Texts(file);
        foreach (var key in new[] { "PilotGet1", "PilotGet2", "PilotGet3", "PilotAsk1", "PilotAsk2", "PilotAsk3", "PilotEnd2", "PilotEnd3" })
            Assert.True(terms.Contains(Plain(texts[key]), StringComparison.Ordinal),
                $"{file} {key} is not the terms' wording: {texts[key]}");
        foreach (var key in new[] { "PilotAsk4", "PilotAsk5", "PilotEnd1" })
            Assert.False(string.IsNullOrWhiteSpace(texts[key]));
        Assert.Matches("without your name|sans votre nom", texts["PilotAsk4"]);
        Assert.Matches("which steps|quelles étapes", texts["PilotAsk5"]);
        Assert.Matches("No automatic charge|Aucun prélèvement automatique", texts["PilotEnd1"]);
        Assert.DoesNotMatch("go first|passent en premier|testimonial|témoignage", string.Join(" ", KeysUsed().Where(texts.ContainsKey).Select(k => texts[k])));
        Assert.Contains("PilotEnd3", Web("Pages", "Pilot.cshtml"));
    }

    /// <summary>The words without markdown, quotes or line breaks, with plain spaces.</summary>
    private static string Plain(string text) =>
        Regex.Replace(text.Replace("**", "").Replace(' ', ' ').Replace("“", "\"").Replace("”", "\""), @"\s+", " ");

    [Theory]
    [InlineData("SharedResource.resx", "pilot")]
    [InlineData("SharedResource.fr.resx", "programme pilote")]
    public void Consent_is_only_for_the_pilot_and_nothing_promises_compliance(string file, string pilot)
    {
        var texts = Texts(file);
        Assert.Contains(pilot, texts["PilotConsent"]);
        Assert.Matches("newsletter|infolettre", texts["PilotConsent"]);
        foreach (var key in KeysUsed().Where(k => k != "PilotLimits"))
            Assert.DoesNotMatch(@"(?i)\b(compliant|conforme|guarantee|garanti)", texts[key]);
        Assert.Matches(@"not legal advice|non des conseils juridiques", texts["PilotLimits"]);
    }

    [Fact]
    public void The_consent_box_is_required_and_unchecked_and_the_form_has_the_honeypot()
    {
        var page = Web("Pages", "Pilot.cshtml");
        Assert.Contains("@page \"/pilot\"", page);
        Assert.Matches("<input asp-for=\"Consent\"[^>]*type=\"checkbox\" required", page);
        Assert.DoesNotContain("checked", page);
        Assert.Contains("asp-for=\"Website\"", page);
        var model = Web("Pages", "Pilot.cshtml.cs");
        Assert.Contains("[EnableRateLimiting(\"contact\")]", model);
        Assert.Contains("if (!Consent) return Fail(\"PilotConsentMissing\")", model);
        // The words agreed to are stored with the application, in the language they were shown in.
        Assert.Contains("t[\"PilotConsent\"].Value", model);
    }

    [Fact]
    public void The_banner_is_on_public_pages_only_and_never_printed()
    {
        var layout = Web("Pages", "Shared", "_Layout.cshtml");
        Assert.Contains("var showPilotBanner = Pilot.Open && !signedIn", layout);
        foreach (var excluded in new[] { "\"/App/\"", "\"/Admin/\"", "\"/Account/\"", "\"/Pilot\"", "\"/Sign\"", "\"/EmailPreferences\"" })
            Assert.Contains(excluded, layout);
        // Inside the header, which is never printed, after the skip link, and hidden until page.js shows it.
        var header = layout.IndexOf("<header class=\"d-print-none\">", StringComparison.Ordinal);
        var banner = layout.IndexOf("id=\"pilot-banner\"", StringComparison.Ordinal);
        Assert.True(layout.IndexOf("skip-link", StringComparison.Ordinal) < header && header < banner);
        Assert.Matches("id=\"pilot-banner\"[^>]* hidden>", layout);
        Assert.Contains("aria-label=\"@T[\"PilotBannerClose\"]\"", layout);
        Assert.Contains("getElementById(\"pilot-banner\")", Web("wwwroot", "js", "page.js"));
        Assert.Contains(".pilot-banner[hidden]", Web("wwwroot", "css", "site.css"));
    }

    [Theory]
    [InlineData("_PrivacyEn.cshtml", "Pilot program application", "Pilot program applications</th><td>1 year")]
    [InlineData("_PrivacyFr.cshtml", "Demande au programme pilote", "Demandes au programme pilote</th><td>1 an")]
    public void The_privacy_policy_lists_pilot_applications_and_their_retention(string file, string item, string retention)
    {
        var privacy = Web("Pages", "Legal", file);
        Assert.Contains(item, privacy);
        Assert.Contains(retention, privacy);
        Assert.Contains("DATEADD(YEAR, -1, @Now)", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "ops", "Procedures", "Retention_Purge.sql")));
    }

    [GeneratedRegex("T\\[\"([A-Za-z_0-9]+)\"")]
    private static partial Regex KeyPattern();
}
