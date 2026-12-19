using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Text;

namespace Complice.Tests;

/// <summary>
/// The fixes of the timed QA scenarios (docs/qa/qa-report-timed-2026-12-15.md): an owner answers an inspector in
/// seconds. The pages themselves are played in tools/browser/paths.mjs; these check the code and the texts.
/// </summary>
public class QaTimedTests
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

    /// <summary>QT-01, then the simplify review 2026-12-16 (change 2): no "already working here / new hire" question; errors in words by the field.</summary>
    [Fact]
    public void Adding_staff_asks_no_hire_question_and_says_what_is_missing()
    {
        var model = Web("Pages", "App", "Employees.cshtml.cs");
        Assert.DoesNotContain("Hire = TempData", model);
        Assert.DoesNotContain("data-hire-choice", Web("Pages", "App", "_EmployeeFields.cshtml"));
        Assert.Contains("novalidate", Web("Pages", "App", "Employees.cshtml"));
        var fields = Web("Pages", "App", "_EmployeeFields.cshtml");
        Assert.Contains("data-field-error=\"StartedOn\"", fields);
        Assert.Contains("autofocus=\"@(firstError == \"StartedOn\")\"", fields);
    }

    /// <summary>QT-04: back to the list with a confirmation and a link to the person, not their edit page.</summary>
    [Fact]
    public void Adding_staff_returns_to_the_list_with_a_confirmation()
    {
        var model = Web("Pages", "App", "Employees.cshtml.cs");
        Assert.DoesNotContain("added = true", model);
        Assert.Contains("return RedirectToPage(new { culture = Culture });", model);
        Assert.Contains("data-added=", Web("Pages", "App", "Employees.cshtml"));
        Assert.Equal("Léa Côté added to your staff.", TextFormat.Format(English["EmployeeAdded"], ["Léa Côté"], En, En));
        Assert.Equal("Léa Côté fait maintenant partie de votre personnel.", TextFormat.Format(French["EmployeeAdded"], ["Léa Côté"], Fr, Fr));
    }

    /// <summary>QT-02, QT-06: the person's page and the policy page show the binder's proof, from one place.</summary>
    [Fact]
    public void The_screens_and_the_binder_write_the_same_proof()
    {
        foreach (var page in new[] { Web("Pages", "App", "Employee.cshtml"), Web("Pages", "App", "PolicyDocument.cshtml") })
            Assert.Contains("SignatureProof.Text(T, signature)", page);
        Assert.Contains("SignatureProof.Text(t, s)", Web("Pages", "App", "Binder.cshtml.cs"));
        // One wording for the screens, the binder and the signature certificate (roadmap #93).
        Assert.Contains("ProofWording.", Web("Signing", "SignatureProof.cs"));
        var proof = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Core", "Proof", "ProofWording.cs"));
        Assert.Contains("{local:HH:mm}", proof);   // the time, not only the date
        Assert.Contains("BinderLinkEmailed", proof);
        Assert.Contains("asp-fragment=\"signatures\"", Web("Pages", "App", "Employees.cshtml"));   // "N of M policies signed" opens them
        Assert.Contains("id=\"signatures\"", Web("Pages", "App", "Employee.cshtml"));
        Assert.Contains("data-signatures-glance", Web("Pages", "App", "PolicyDocument.cshtml"));
    }

    /// <summary>QT-03, QT-07, QT-09: a read-only list, from the dashboard and the menu, reading the sending page's data.</summary>
    [Fact]
    public void Who_has_not_signed_is_read_only_and_one_tap_away()
    {
        var view = Web("Pages", "App", "Unsigned.cshtml");
        Assert.DoesNotContain("<form", view);
        Assert.DoesNotContain("checkbox", view);
        Assert.Contains("asp-page=\"/App/Signatures\"", view);   // sending stays on its own page, as a secondary button
        Assert.Contains("employees.PeopleToSignAsync", Web("Pages", "App", "Unsigned.cshtml.cs"));
        // QT18-03: the dashboard's "See who has not signed" opens this list; the menu goes to Signatures, which links here.
        Assert.Contains("asp-page=\"@(Model.PeopleToSign > 0 ? \"/App/Unsigned\" : \"/App/Signatures\")\" asp-route-culture=\"@culture\" class=\"small\" data-see-unsigned", Web("Pages", "App", "Index.cshtml"));
        Assert.Contains("asp-page=\"/App/Unsigned\"", Web("Pages", "App", "Signatures.cshtml"));
        var layout = Web("Pages", "Shared", "_Layout.cshtml");
        Assert.Contains("asp-page=\"/App/Signatures\" asp-route-culture=\"@language\" data-nav-signatures", layout);
        Assert.Contains("asp-page=\"/App/Binder\"", layout);
        Assert.Equal("link emailed on {0}", English["PersonEmailedRecently"]);
        Assert.Contains("24 hours", English["SignaturesRecentUnchecked"]);   // QT18-05: above the list, no longer under the button
        Assert.Contains("24\u00a0heures", French["SignaturesRecentUnchecked"]);
    }

    /// <summary>QT-10: what "8 / 15" counts, with the number of people, singular and plural.</summary>
    [Fact]
    public void The_signatures_count_says_what_it_counts()
    {
        Assert.Equal("8 of 15 signatures · 3 people still to sign", TextFormat.Format(English["SignaturesProgress"], [8, 15, 3], En, En));
        Assert.Equal("0 of 1 signature · 1 person still to sign", TextFormat.Format(English["SignaturesProgress"], [0, 1, 1], En, En));
        Assert.Equal("8 signatures sur 15 · 3 personnes doivent encore signer", TextFormat.Format(French["SignaturesProgress"], [8, 15, 3], Fr, Fr));
        Assert.Equal("1 signature sur 3 · 1 personne doit encore signer", TextFormat.Format(French["SignaturesProgress"], [1, 3, 1], Fr, Fr));
    }

    /// <summary>QT-05, QT-13: after adopting, the next step is the main button; Print is secondary; no "#form-errors".</summary>
    [Fact]
    public void After_adopting_the_next_step_comes_first()
    {
        var page = Web("Pages", "App", "PolicyDocument.cshtml");
        Assert.Contains("data-next-step", page);
        Assert.Contains("class=\"btn btn-sm btn-outline-secondary\" data-print", page);
        Assert.True(page.IndexOf("data-next-step", StringComparison.Ordinal) < page.IndexOf("_PolicyDocument", StringComparison.Ordinal));
        Assert.Contains("\"adopted\");", Web("Pages", "App", "Policy.cshtml.cs"));
    }

    /// <summary>QT-11, QT-12, QT-14, QT-15: the smaller fixes.</summary>
    [Fact]
    public void The_smaller_fixes_are_in_place()
    {
        Assert.DoesNotContain("LegalInfoOnly", Web("Pages", "App", "Policies.cshtml"));   // simplification 16
        Assert.Contains("TranslateHintAbove", Web("Pages", "App", "_PolicyField.cshtml"));
        Assert.Contains("data-translate-hint", Web("Pages", "App", "Policy.cshtml"));
        var obligation = Web("Pages", "App", "Obligation.cshtml");
        Assert.DoesNotContain("ToString(\"g\")", obligation);
        Assert.Contains("RecordedByName", obligation);
        Assert.Contains("PaperSignedOnRange", Web("Pages", "App", "PolicyDocument.cshtml"));
    }
}
