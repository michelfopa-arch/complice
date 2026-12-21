using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Legal;
using Complice.Core.News;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>
/// Director decisions 2026-12-16: the platform names the brand and where it is based, never the company's street address
/// (contact by email only); the company's legal name is optional, per province, and shows only in the terms' "Who we
/// are" line. Two trust pages like a comparable Canadian SaaS: the information security policy and the data retention
/// and disposal policy. With no mailing address, no newsletter is sent (CASL).
/// </summary>
public class TrustPagesTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Web(params string[] path) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. path]));

    private static string Value(string file, string key) =>
        (string)XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .Single(d => (string)d.Attribute("name")! == key).Element("value")!;

    // --- Identity ---

    [Theory]
    [InlineData("QC", "en", "Complice, a Canadian service based in Québec")]
    [InlineData("QC", "fr", "Complice, un service canadien établi au Québec")]
    [InlineData("ON", "en", "Complice, a Canadian service")]   // one Québec company serves Ontario too: no province named
    [InlineData("ON", "fr", "Complice, un service canadien")]
    public void The_identity_line_names_the_brand_and_where_it_is_based(string jurisdiction, string culture, string expected) =>
        Assert.Equal(expected, OperatorIdentity.Line(jurisdiction, culture));

    [Fact]
    public void The_operator_name_is_per_province_and_falls_back_to_the_shared_one()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["QC"] = "9999-9999 Québec inc." };
        Assert.Equal("9999-9999 Québec inc.", OperatorIdentity.OperatorName(names, null, "QC"));
        Assert.Null(OperatorIdentity.OperatorName(names, null, "ON"));
        Assert.Equal("Shared inc.", OperatorIdentity.OperatorName(names, "Shared inc.", "ON"));
        Assert.Equal("9999-9999 Québec inc.", OperatorIdentity.OperatorName(names, "Shared inc.", "qc"));
        Assert.Equal("Ontario inc.", OperatorIdentity.OperatorName(new Dictionary<string, string> { ["ON"] = " Ontario inc. ", ["QC"] = "  " }, null, "ON"));
        Assert.Null(OperatorIdentity.OperatorName(new Dictionary<string, string> { ["QC"] = "  " }, " ", "QC"));
        Assert.Null(OperatorIdentity.OperatorName(null, null, "QC"));
    }

    [Theory]
    [InlineData(null, "en", "")]
    [InlineData("  ", "fr", "")]
    [InlineData("9999-9999 Québec inc.", "en", ", operated by 9999-9999 Québec inc.")]
    [InlineData("9999-9999 Québec inc.", "fr", ", exploité par 9999-9999 Québec inc.")]
    public void Operated_by_shows_only_when_a_name_is_set(string? name, string culture, string expected) =>
        Assert.Equal(expected, OperatorIdentity.OperatedBy(name, culture));

    [Theory]
    [InlineData("QC", "support@complicequebec.ca")]
    [InlineData("ON", "support@compliceontario.ca")]
    public void Security_reports_go_to_the_provinces_support_address(string jurisdiction, string expected) =>
        Assert.Equal(expected, OperatorIdentity.SupportAddress(jurisdiction));

    [Fact]
    public void No_legal_page_shows_an_address_marker_and_only_the_terms_name_the_operator()
    {
        var info = Web("Legal", "LegalInfo.cs");
        Assert.DoesNotContain("MailingAddress", info);
        Assert.DoesNotContain("legal name of the operator", info);
        Assert.Contains("Dictionary<string, string> OperatorNames", info);

        foreach (var file in Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages", "Legal"), "*.cshtml"))
        {
            var text = File.ReadAllText(file);
            var name = Path.GetFileName(file);
            Assert.False(text.Contains("MailingAddress") || text.Contains("Legal.OperatorName"), $"{name} shows the operator name or an address");
            Assert.False(Regex.IsMatch(text, "by mail at|par la poste", RegexOptions.IgnoreCase), $"{name} gives a mailing address");
            if (name.StartsWith("_Terms", StringComparison.Ordinal))
                Assert.Single(Regex.Matches(text, @"@Legal\.OperatedBy\("));
            else
                Assert.DoesNotContain("OperatedBy", text);
        }
        Assert.Contains("<p>@Legal.Identity(\"en\")@Legal.OperatedBy(\"en\") (“Complice”, “we”, “us”).", Web("Pages", "Legal", "_TermsEn.cshtml"));
        Assert.Contains("<p>@Legal.Identity(\"fr\")@Legal.OperatedBy(\"fr\") (« Complice », « nous »).", Web("Pages", "Legal", "_TermsFr.cshtml"));
        Assert.Contains("<p>@Legal.Identity(\"en\"), is responsible", Web("Pages", "Legal", "_PrivacyEn.cshtml"));
        Assert.Contains("<p>@Legal.Identity(\"fr\"), est responsable", Web("Pages", "Legal", "_PrivacyFr.cshtml"));
        // Law 25: the person with the highest authority is in charge, without naming the company.
        Assert.Contains("the person with the highest authority in the business that operates Complice", Web("Pages", "Legal", "_PrivacyEn.cshtml"));
        Assert.Contains("la personne ayant la plus haute autorité au sein de l'entreprise qui exploite Complice", Web("Pages", "Legal", "_PrivacyFr.cshtml"));
    }

    [Fact]
    public void The_operator_name_is_never_in_the_repository_settings()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web"), "appsettings*.json"))
            Assert.DoesNotContain("OperatorName", File.ReadAllText(file));
    }

    // --- Newsletter (CASL) ---

    [Fact]
    public void Without_a_mailing_address_no_newsletter_is_sent_and_no_one_can_sign_up()
    {
        Assert.False(new NewsletterOptions().IsReady);
        var service = Web("News", "NewsletterService.cs");
        var guard = service.IndexOf("if (!options.IsReady)", StringComparison.Ordinal);
        Assert.True(guard > 0, "NewsletterService has no mailing address guard");
        Assert.Contains("return [];", service.Substring(guard, 300));
        Assert.True(guard < service.IndexOf("QueueIssueAsync", StringComparison.Ordinal), "the guard must come before any issue is queued");
        Assert.Contains("if (!options.IsReady) return;", Web("News", "NewsletterSignup.cs"));
        Assert.Equal(2, Regex.Matches(Web("Pages", "News", "Subscribe.cshtml.cs"), @"if \(!options\.IsReady\) return NotFound\(\);").Count);
        Assert.Contains("@if (NewsletterOptions.IsReady)", Web("Pages", "News", "_NewsletterSignup.cshtml"));
    }

    // --- The two new pages ---

    [Theory]
    [InlineData("InformationSecurity", "/information-security", "LegalSecurity", "_Security")]
    [InlineData("DataRetention", "/data-retention", "LegalRetention", "_Retention")]
    public void Each_trust_page_exists_in_both_languages_with_its_title_and_description(string page, string route, string key, string partial)
    {
        var text = Web("Pages", "Legal", page + ".cshtml");
        Assert.StartsWith($"@page \"{route}\"", text);
        Assert.Contains($"ViewData[\"Title\"] = T[\"{key}Title\"]", text);
        Assert.Contains($"ViewData[\"Description\"] = T[\"{key}Description\"]", text);
        Assert.Contains("<partial name=\"_LegalHeader\" />", text);   // date, "not legal advice" notice, links
        Assert.Contains($"\"{partial}Fr\" : \"{partial}En\"", text);
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            Assert.False(string.IsNullOrWhiteSpace(Value(file, key + "Title")));
            Assert.InRange(Value(file, key + "Description").Length, 50, SeoRules.MaxDescription);
        }
        Assert.Contains(route, Sitemap.LegalPaths);
    }

    [Fact]
    public void The_titles_are_the_ones_decided()
    {
        Assert.Equal("Information security policy", Value("SharedResource.resx", "LegalSecurityTitle"));
        Assert.Equal("Politique de sécurité de l'information", Value("SharedResource.fr.resx", "LegalSecurityTitle"));
        Assert.Equal("Data retention and disposal policy", Value("SharedResource.resx", "LegalRetentionTitle"));
        Assert.Equal("Politique de conservation et de destruction des données", Value("SharedResource.fr.resx", "LegalRetentionTitle"));
    }

    [Fact]
    public void The_footer_and_the_legal_header_link_to_both_pages_next_to_privacy()
    {
        var layout = Web("Pages", "Shared", "_Layout.cshtml");
        var footer = layout[layout.IndexOf("<footer", StringComparison.Ordinal)..];
        var header = Web("Pages", "Legal", "_LegalHeader.cshtml");
        foreach (var text in new[] { footer, header })
        {
            var privacy = text.IndexOf("asp-page=\"/Legal/Privacy\"", StringComparison.Ordinal);
            var security = text.IndexOf("asp-page=\"/Legal/InformationSecurity\"", StringComparison.Ordinal);
            var retention = text.IndexOf("asp-page=\"/Legal/DataRetention\"", StringComparison.Ordinal);
            Assert.True(privacy > 0 && privacy < security && security < retention, "the two policies must follow the privacy link");
        }
        foreach (var file in new[] { "_PrivacyEn.cshtml", "_PrivacyFr.cshtml" })
        {
            var privacy = Web("Pages", "Legal", file);
            Assert.Contains("asp-page=\"/Legal/InformationSecurity\"", privacy);
            Assert.Contains("asp-page=\"/Legal/DataRetention\"", privacy);
        }
    }

    [Theory]
    [InlineData("_SecurityEn.cshtml", "_SecurityFr.cshtml")]
    [InlineData("_RetentionEn.cshtml", "_RetentionFr.cshtml")]
    public void Both_languages_have_the_same_sections_rows_and_links(string en, string fr)
    {
        static string[] Headings(string text) => Regex.Matches(text, @"<h2[^>]*>(\d+)\.").Select(m => m.Groups[1].Value).ToArray();
        var english = Web("Pages", "Legal", en);
        var french = Web("Pages", "Legal", fr);
        Assert.Equal(Headings(english), Headings(french));
        foreach (var pattern in new[] { "<li>", "<tr>", "<h3", "href=\"https://", "asp-page=", "@Legal." })
            Assert.Equal(Regex.Matches(english, Regex.Escape(pattern)).Count, Regex.Matches(french, Regex.Escape(pattern)).Count);
    }

    [Theory]
    [InlineData("_SecurityFr.cshtml")]
    [InlineData("_RetentionFr.cshtml")]
    [InlineData("_PrivacyFr.cshtml")]
    public void French_text_uses_non_breaking_spaces_and_no_point_median(string file)
    {
        var text = Web("Pages", "Legal", file);
        Assert.DoesNotContain("·", text);
        Assert.DoesNotContain("« ", text);
        Assert.DoesNotContain(" »", text);
        // " :" may appear only in Razor ternaries (qc ? "..." : "...").
        foreach (var line in text.Split('\n').Where(l => l.Contains(" :")))
            Assert.Contains("? \"", line);
    }

    [Fact]
    public void The_security_policy_cites_the_official_incident_rules_and_says_how_to_report_a_vulnerability()
    {
        var en = Web("Pages", "Legal", "_SecurityEn.cshtml");
        var fr = Web("Pages", "Legal", "_SecurityFr.cshtml");
        Assert.Contains("https://www.legisquebec.gouv.qc.ca/en/document/cs/P-39.1", en);
        Assert.Contains("https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1", fr);
        Assert.Contains("https://www.priv.gc.ca/en/", en);
        Assert.Contains("https://www.priv.gc.ca/fr/", fr);
        Assert.Contains("@Legal.SupportEmail(\"Security\")", en);
        Assert.Contains("@Legal.SupportEmail(\"Sécurité\")", fr);
        Assert.Contains("https://www.canada.ca/en/revenue-agency/", Web("Pages", "Legal", "_RetentionEn.cshtml"));
        Assert.Contains("https://www.canada.ca/fr/agence-revenu/", Web("Pages", "Legal", "_RetentionFr.cshtml"));
    }

    [Fact]
    public void The_retention_policy_matches_the_purge_and_the_backup_settings()
    {
        var purge = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "ops", "Procedures", "Retention_Purge.sql"));
        Assert.Contains("[auth].[LoginCode] WHERE [ExpiresUtc] < DATEADD(DAY, -30", purge);
        Assert.Contains("[ops].[EmailOutbox] WHERE [Status] IN ('S', 'F') AND [CreatedUtc] < DATEADD(DAY, -90", purge);
        Assert.Contains("[ops].[ContactMessage] WHERE [CreatedUtc] < DATEADD(YEAR, -1", purge);
        Assert.Contains("[ops].[AppError] WHERE [LastSeenUtc] < DATEADD(DAY, -30", purge);
        var provision = File.ReadAllText(Path.Combine(Root(), "scripts", "azure-provision.ps1"));
        Assert.Contains("--weekly-retention P5W --monthly-retention P12M --yearly-retention P7Y", provision);
        Assert.Contains("--retention-days 7", provision);
        Assert.Contains("--delete-retention-days 30", provision);
        Assert.Contains("daysAfterCreationGreaterThan = 30", provision);
        Assert.Contains("--allow-shared-key-access false", provision);
        Assert.Contains("--enable-ad-only-auth", provision);
        var en = Web("Pages", "Legal", "_RetentionEn.cshtml");
        foreach (var phrase in new[] { "weekly for 5 weeks, monthly for 12 months, yearly for 7 years", "Any moment of the last 7 days", "Recoverable for 30 days", "Deleted 90 days after sending", "30 days, then deleted" })
            Assert.Contains(phrase, en);
    }
}
