using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Text;

namespace Complice.Tests;

/// <summary>
/// The fixes of QA round 2 (docs/qa/qa-report-round2-2026-12.md) that live in the pages and their texts. The ones
/// with data (paper signatures, links, imports, reminders, closing) are tested with their data classes.
/// </summary>
public class QaRound2Tests
{
    private static readonly CultureInfo En = new("en-CA");
    private static readonly CultureInfo Fr = new("fr-CA");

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

    /// <summary>QA2-001: adding someone asks for the first day; nothing fills it in with today.</summary>
    [Fact]
    public void The_add_form_asks_for_the_first_day_and_does_not_fill_it_in()
    {
        var model = Web("Pages", "App", "Employees.cshtml.cs");
        Assert.DoesNotContain("StartedOn = OntarioClock.Today", model);
        // Simplify review 2026-12-16 (change 2): the first day decides who is a new hire, and stays optional.
        Assert.Contains("var isNewHire = StartedOn is { } firstDay && firstDay >= OntarioClock.Today.AddDays(-NewHireData.NewHireWindowDays);", model);
        Assert.DoesNotContain("required=", Web("Pages", "App", "_EmployeeFields.cshtml").Split("id=\"StartedOn\"")[1].Split("/>")[0]);
    }

    /// <summary>QA2-004: 0 and 1 take the singular in French, and "1 policy" in English.</summary>
    [Fact]
    public void Counts_agree_with_their_number()
    {
        Assert.Equal("1 sur 5 a signé", TextFormat.Format(French["SignaturesCount"], [1, 5], Fr, Fr));
        Assert.Equal("3 sur 5 ont signé", TextFormat.Format(French["SignaturesCount"], [3, 5], Fr, Fr));
        Assert.Equal("1 sur 4 terminée", TextFormat.Format(French["ChecklistProgress"], [1, 4], Fr, Fr));
        Assert.Equal("Affichage noté\u00a0: 0 sur 7", TextFormat.Format(French["PostersProgress"], [0, 7], Fr, Fr));
        Assert.Equal("0 of 1 policy signed", TextFormat.Format(English["SignedCountLabel"], [0, 1], En, En));
        Assert.Equal("2 of 3 policies signed", TextFormat.Format(English["SignedCountLabel"], [2, 3], En, En));
    }

    /// <summary>QA2-005: the sentence an employee signs names "the document", whatever kind it is.</summary>
    [Fact]
    public void The_sign_off_sheet_names_the_document()
    {
        Assert.Contains("the document \"{0}\"", English["SignOffSheetStatement"]);
        Assert.Contains("le document « {0} »", French["SignOffSheetStatement"]);
        Assert.DoesNotContain("policy", English["SignOffSheetStatement"]);
        Assert.DoesNotContain("politique", French["SignOffSheetStatement"]);
    }

    /// <summary>QA2-011: staff without email sign too: the plans, the comparison and the employees page say so.</summary>
    [Fact]
    public void The_signature_texts_name_every_way_to_sign()
    {
        foreach (var key in new[] { "PlanFeatureSignatures", "CmpSignaturesComplice", "EmployeesIntro", "UgStaffDescription" })
        {
            Assert.Contains("QR", English[key]);
            Assert.Contains("paper", English[key]);
            Assert.Contains("QR", French[key]);
            Assert.Contains("papier", French[key]);
        }
    }

    /// <summary>QA2-013: the Ontario site names no Québec requirement on the incident register.</summary>
    [Fact]
    public void The_Ontario_incident_page_names_no_Quebec_rule()
    {
        Assert.DoesNotContain("Québec", English["IncidentsIntro"]);
        Assert.DoesNotContain("Québec", French["IncidentsIntro"]);
        Assert.Contains("IsQuebec ? T[\"IncidentsIntroQuebec\"] : T[\"IncidentsIntro\"]", Web("Pages", "App", "Incidents.cshtml"));
        // The Commission and the 5 years are Québec rules: an Ontario business sees the federal one (2026-12-26).
        Assert.Contains("IsQuebec ? T[\"IncidentsStep4\", Incidents.KeepYears] : T[\"IncidentsStep4Federal\"]", Web("Pages", "App", "Incidents.cshtml"));
        Assert.Contains("IsQuebec ? \"IncidentCaiNotifiedOn\" : \"IncidentAuthorityNotifiedOn\"", Web("Pages", "App", "_IncidentFields.cshtml"));
        Assert.DoesNotContain("Commission", English["IncidentsStep4Federal"]);
        Assert.DoesNotContain("Commission", French["IncidentsStep4Federal"]);
    }

    /// <summary>QA2-014: one apostrophe in the interface texts, the straight one of the guides and policies.</summary>
    [Fact]
    public void One_apostrophe_everywhere()
    {
        Assert.DoesNotContain(French.Values, v => v.Contains('’'));
        Assert.DoesNotContain(English.Values, v => v.Contains('’'));
        foreach (var form in new[] { "_ComplaintFormFr.cshtml", "_ComplaintFormQuebecFr.cshtml", "_ComplaintFormQuebecEn.cshtml" })
            Assert.DoesNotContain('’', Web("Pages", "App", form));
    }

    /// <summary>QA2-018: the paper signature form names the languages as the employee form does.</summary>
    [Fact]
    public void Both_forms_name_the_languages_the_same_way()
    {
        var policy = Web("Pages", "App", "PolicyDocument.cshtml");
        Assert.Contains("@T[\"LanguageEnglish\"]</option>", policy);
        Assert.Contains("@T[\"LanguageFrench\"]</option>", policy);
        Assert.DoesNotContain(">English</option>", policy);
    }

    /// <summary>QA2-017 and QA2-021: the link to one person opens their section; no "(0)" before a policy is adopted.</summary>
    [Fact]
    public void The_employee_page_links_and_hints_are_right()
    {
        Assert.Contains("data-open-on-anchor", Web("Pages", "App", "PolicyDocument.cshtml"));
        Assert.Contains("details[data-open-on-anchor]", Web("wwwroot", "js", "page.js"));
        Assert.Contains("NewHirePackHintAllSigned", Web("Pages", "App", "Employee.cshtml"));   // NH-12: all signed is not "no policy"
        Assert.DoesNotContain("{0}", English["NewHirePackHintNoPolicy"] + French["NewHirePackHintNoPolicy"]);
        Assert.DoesNotContain("CNESST", English["NewHirePackHintNoPolicy"] + French["NewHirePackHintNoPolicy"]);
    }

    /// <summary>QA2-020: "toutes les politiques" takes "les"; Plus says it has the same features as Essentials.</summary>
    [Fact]
    public void The_pricing_texts_agree()
    {
        Assert.Contains("vous les remplissez", French["PrOnce"]);
        Assert.DoesNotContain("vous la remplissez", French["PrOnce"]);
        Assert.Contains("PlanSameFeatures", Web("Pages", "Pricing.cshtml"));
        Assert.Contains("PlanSameFeatures", Web("Pages", "App", "Billing.cshtml"));
    }

    /// <summary>Director decision 2026-12-14: the proof is offered before closing, and the closing email links to it.</summary>
    [Fact]
    public void Closing_offers_the_proof_first_and_emails_the_link()
    {
        var page = Web("Pages", "App", "Account.cshtml");
        var keep = page.IndexOf("id=\"close-keep-proof\"", StringComparison.Ordinal);
        Assert.True(keep > 0 && keep < page.IndexOf("asp-page-handler=\"Close\"", StringComparison.Ordinal));
        Assert.Contains("asp-page=\"/App/Binder\"", page);
        var model = Web("Pages", "App", "Account.cshtml.cs");
        Assert.Contains("AccountEmails.Closing(", model);
        Assert.Contains("new ClosingNotice(", model);
        // The token is case-sensitive and the routing writes lowercase URLs: the links are built by hand.
        Assert.DoesNotContain("Url.Page(\"/Account/ClosedDownload\"", model);
        Assert.DoesNotContain("asp-route-token", Web("Pages", "Account", "ClosedDownload.cshtml"));
        Assert.Contains("@page \"/closed-download/{token}\"", Web("Pages", "Account", "ClosedDownload.cshtml"));
        foreach (var texts in new[] { English, French })
        {
            Assert.Contains("{0}", texts["ClosingEmailDelete"]);   // the date the records are deleted
            Assert.Contains("{1}", texts["ClosingEmailDelete"]);   // and after how many days
        }
    }
}
