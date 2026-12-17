using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 1, UI review (docs/qa/quality-loop.md): five changes that make a new owner's first hour simpler,
/// two layout fixes seen on a 390 px phone, and the "Need a lawyer?" link of the Québec site.
/// </summary>
public class QualityRound1Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly Dictionary<string, string> English = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> French = Texts("SharedResource.fr.resx");

    /// <summary>Change 1: during set-up the dashboard is the checklist; the poster warning and the three tiles wait
    /// until it is done.</summary>
    [Fact]
    public void Change1_the_setup_dashboard_has_no_tiles_or_poster_warning()
    {
        var page = Web("Pages", "App", "Index.cshtml");
        Assert.Contains("@if (Model.Posters.Missing > 0 && !setup)", page);
        var tiles = page.IndexOf("data-dashboard-tiles", StringComparison.Ordinal);
        Assert.True(tiles > 0);
        Assert.Contains("@if (!setup)", page[(tiles - 80)..tiles]);
    }

    /// <summary>Change 2: no summary paragraph in the dashboard's obligation list (it opens the obligation's page); the
    /// why line with its official source stays.</summary>
    [Fact]
    public void Change2_the_dashboard_list_has_no_summary_paragraph()
    {
        var page = Web("Pages", "App", "Index.cshtml");
        Assert.DoesNotContain("obligation.Summary(culture)", page);
        Assert.Contains("<partial name=\"_ObligationWhy\" model=\"obligation\" />", page);
        Assert.Contains("Information, not legal advice.", English["ObligationsIntro"]);
        Assert.Contains("@obligation.Summary(culture)", Web("Pages", "App", "Obligation.cshtml"));
    }

    /// <summary>Change 3: no "Not adopted" badge on each policy card; the button says it.</summary>
    [Fact]
    public void Change3_the_policies_list_has_no_not_adopted_badge()
    {
        Assert.DoesNotContain("PolicyNotAdopted", Web("Pages", "App", "Policies.cshtml"));
        Assert.False(English.ContainsKey("PolicyNotAdopted"));
        Assert.False(French.ContainsKey("PolicyNotAdopted"));
    }

    /// <summary>Change 4: the signatures page always leads back to the dashboard, and after a send says what happens
    /// next.</summary>
    [Fact]
    public void Change4_the_signatures_page_says_what_comes_next()
    {
        var page = Web("Pages", "App", "Signatures.cshtml");
        Assert.Contains("data-back-dashboard", page);
        Assert.DoesNotContain("← @T[\"PoliciesTitle\"]", page);
        // QA pre-pilot M-01: the sentences come from SendOutcome; "what comes next" only once someone was emailed.
        Assert.Contains("SendOutcome.Of(", Web("Pages", "App", "Signatures.cshtml.cs"));
        var outcome = Complice.Core.Employees.SendOutcome.Of(1, 0, [], []);
        Assert.Equal(["SendAllSent", "SendAllNext"], outcome.Sentences.Select(s => s.Key));
        Assert.DoesNotContain(Complice.Core.Employees.SendOutcome.Of(0, 0, [], []).Sentences, s => s.Key == "SendAllNext");
        Assert.Equal("Each signature will show here and on the dashboard.", English["SendAllNext"]);
        Assert.Equal("Chaque signature s'affichera ici et au tableau de bord.", French["SendAllNext"]);
    }

    /// <summary>Change 5: on the signing page the filled-in blanks are not tinted: the person reads a finished document.</summary>
    [Fact]
    public void Change5_the_signing_page_shows_a_finished_document()
    {
        Assert.Contains("signed-text\" data-signed-document", Web("Pages", "Sign.cshtml"));
        Assert.Contains(".signed-text .policy-document .policy-field { background: none; padding: 0; }", Web("wwwroot", "css", "site.css"));
    }

    /// <summary>Layout fixes at 390 px: the optional "How did you hear" list no longer makes the adopted policy page
    /// wider than the phone, and each checklist step's mark sits on the line of its text.</summary>
    [Fact]
    public void Phone_layout_fixes()
    {
        Assert.Contains("form-select form-select-sm w-auto mw-100\" id=\"heard-from-choice\"", Web("Pages", "App", "PolicyDocument.cshtml"));
        Assert.Contains(".checklist-step > .flex-grow-1 { flex: 1 1 0; min-width: 0; }", Web("wwwroot", "css", "site.css"));
    }

    /// <summary>"Need a lawyer?": the Québec site links the Barreau du Québec referral services (read 2026-12-16) in
    /// the footer, next to "check with a lawyer" on the home and pricing pages, and on "Where to get a person". Never
    /// on the Ontario site (the LSO page refused automated reading), and never a fee or a recommendation.</summary>
    [Fact]
    public void Lawyer_link_is_the_quebec_referral_service_on_the_quebec_site_only()
    {
        var partial = Web("Pages", "Shared", "_LawyerLink.cshtml");
        Assert.Contains("RequestJurisdiction.Get(ViewContext.HttpContext) == \"QC\"", partial);
        Assert.Contains("https://www.barreau.qc.ca/fr/grand-public/acces-justice/services-reference/", partial);
        Assert.Contains("https://www.barreau.qc.ca/en/general-public/access-justice/referral-services/", partial);
        Assert.DoesNotContain("lso.ca", partial);
        Assert.Contains("@T[\"Disclaimer\"] <partial name=\"_LawyerLink\" />", Web("Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("@T[\"NotLawFirm\"] <partial name=\"_LawyerLink\" />", Web("Pages", "Pricing.cshtml"));
        Assert.Equal("Need a lawyer?", English["LawyerLink"]);
        Assert.Equal("Besoin d'une avocate ou d'un avocat?", French["LawyerLink"]);
        foreach (var file in new[] { "_GetAPersonQcFr.cshtml", "_GetAPersonQcEn.cshtml" })
        {
            var page = Web("Pages", file);
            Assert.Contains("data-lawyer-referral", page);
            Assert.Contains("https://www.barreau.qc.ca/", page);
            Assert.DoesNotContain("$", page[page.IndexOf("data-lawyer-referral", StringComparison.Ordinal)..]);
        }
        foreach (var file in new[] { "_GetAPersonOnFr.cshtml", "_GetAPersonOnEn.cshtml" })
            Assert.DoesNotContain("barreau.qc.ca", Web("Pages", file));
        Assert.Contains("pour cette référence", Web("Pages", "_GetAPersonQcFr.cshtml"));
        Assert.Contains("Pour en trouver une :", Web("Pages", "_GetAPersonQcFr.cshtml"));
    }

    /// <summary>The two resource files keep the same keys.</summary>
    [Fact]
    public void Resource_files_have_the_same_keys()
    {
        Assert.Equal(English.Keys.OrderBy(k => k, StringComparer.Ordinal), French.Keys.OrderBy(k => k, StringComparer.Ordinal));
    }
}
