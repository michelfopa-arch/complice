using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 2, UI review (docs/qa/quality-loop.md): email is the obvious way to send something to sign and
/// paper a small "No email?" path (Director decision 2026-12-16); the trial welcome email's "Send a policy to sign"
/// lands on the send screen; and a new owner's path to a first signature is 10 screens and 9 clicks instead of 13 and 12.
/// The browser path "Quality loop round 2: checklist, policy, first person and send in four screens" runs it for real.
/// </summary>
public class QualityRound2Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static List<(string Name, string Value)> Entries(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .Select(d => ((string)d.Attribute("name")!, (string?)d.Element("value") ?? "")).ToList();

    private static readonly Dictionary<string, string> English = Entries("SharedResource.resx").ToDictionary(e => e.Name, e => e.Value);
    private static readonly Dictionary<string, string> French = Entries("SharedResource.fr.resx").ToDictionary(e => e.Name, e => e.Value);

    /// <summary>Must-do 1: the email box is not marked optional, says the link goes there, and offers "No email?".</summary>
    [Fact]
    public void Email_is_the_obvious_way_and_paper_the_no_email_path()
    {
        Assert.Equal("Email", English["EmployeeEmailLabel"]);
        Assert.Equal("Courriel", French["EmployeeEmailLabel"]);
        Assert.Contains("No email?", English["EmployeeEmailHint"]);
        Assert.Contains("Pas de courriel?", French["EmployeeEmailHint"]);
        foreach (var key in new[] { "OtherWaysToSign", "SignOffSheetAll", "NewHireNoEmailWays" })
        {
            Assert.StartsWith("No email?", English[key]);
            Assert.StartsWith("Pas de courriel?", French[key]);
        }
        // The long note that explained the paper path under the list is gone; the summary under each name says it.
        Assert.False(English.ContainsKey("SignaturesNoEmailNote"));
        Assert.False(French.ContainsKey("SignaturesNoEmailNote"));
        Assert.DoesNotContain("SignaturesNoEmailNote", Web("Pages", "App", "PolicyDocument.cshtml"));
        // The staff list says email first; QR code and paper stay named (QA2-011).
        Assert.True(English["EmployeesIntro"].IndexOf("email", StringComparison.Ordinal) < English["EmployeesIntro"].IndexOf("paper", StringComparison.Ordinal));
        Assert.True(French["EmployeesIntro"].IndexOf("courriel", StringComparison.Ordinal) < French["EmployeesIntro"].IndexOf("papier", StringComparison.Ordinal));
        // Someone without an address: adding one is offered first, on their page and on "Signatures by person".
        Assert.Contains("data-add-email", Web("Pages", "App", "_NoEmailWays.cshtml"));
        Assert.Contains("data-add-email", Web("Pages", "App", "Signatures.cshtml"));
        Assert.Contains("id=\"details\"", Web("Pages", "App", "Employee.cshtml"));
        // Optional for employees, never a personal address asked for.
        foreach (var (_, value) in English.Where(e => e.Key is "EmployeeEmailHint" or "EmployeesIntro" or "NoEmailAddEmail" or "SignaturesNoEmailHint" or "SendAllNoEmail"))
            Assert.DoesNotContain("personal", value);
        foreach (var (_, value) in French.Where(e => e.Key is "EmployeeEmailHint" or "EmployeesIntro" or "NoEmailAddEmail" or "SignaturesNoEmailHint" or "SendAllNoEmail"))
            Assert.DoesNotContain("personnel", value);
        Assert.DoesNotContain("required", Web("Pages", "App", "_EmployeeFields.cshtml")[..Web("Pages", "App", "_EmployeeFields.cshtml").IndexOf("id=\"EmailHelp\"", StringComparison.Ordinal)]
            .Split("id=\"Email\"")[1]);
    }

    /// <summary>Must-do 2: the trial emails' "Send a policy to sign" opens "Signatures by person" (it opened the
    /// policies list), and "Adopt your first policy" opens that policy's form.</summary>
    [Fact]
    public void The_trial_email_links_land_where_each_step_is_done()
    {
        var trial = Web("Reminders", "TrialEmailText.cs");
        Assert.Contains("[\"sign\"] = $\"{app}/signatures\"", trial);
        Assert.Contains("[\"adopt\"] = $\"{app}/policies?start=true\"", trial);
        Assert.DoesNotContain("[\"sign\"] = $\"{app}/policies\"", trial);
        Assert.Contains("@page \"/app/signatures\"", Web("Pages", "App", "Signatures.cshtml"));
    }

    /// <summary>Change 3: the checklist's first step (and the welcome email) open the "Start here" policy's form;
    /// once a policy is adopted, the same address is the list.</summary>
    [Fact]
    public void The_checklist_opens_the_first_policy_form()
    {
        Assert.Contains("asp-page=\"/App/Policies\" asp-route-culture=\"@culture\" asp-route-start=\"true\"", Web("Pages", "App", "_Checklist.cshtml"));
        var model = Web("Pages", "App", "Policies.cshtml.cs");
        Assert.Contains("if (Start && StartHere(Policies) is { } code) return RedirectToPage(\"/App/Policy\", new { culture = Culture, code });", model);
        // Quality round 7: the rule moved to Core (PolicyList.StartHere), which also skips templates an own policy covers.
        Assert.Contains("PolicyList.StartHere(policies)", model);
        var core = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Core", "Policies", "PolicyData.cs"));
        Assert.Contains("list.Any(p => p.AdoptedPolicyId is not null) ? null", core);
        Assert.Contains("FirstOrDefault(p => p.CanAdopt && !p.IsCovered)", core);
        // The list's "Start here" badge uses the same rule.
        Assert.Contains("PoliciesModel.StartHere(Model.Policies)", Web("Pages", "App", "Policies.cshtml"));
    }

    /// <summary>Change 4: with no staff yet, the adopted policy adds the first person (name, email, language) and the
    /// staff page is one link away.</summary>
    [Fact]
    public void The_adopted_policy_adds_the_first_person()
    {
        var page = Web("Pages", "App", "PolicyDocument.cshtml");
        var form = page[page.IndexOf("data-quick-add", StringComparison.Ordinal)..page.IndexOf("</form>", page.IndexOf("data-quick-add", StringComparison.Ordinal), StringComparison.Ordinal)];
        Assert.Contains("asp-page=\"/App/Employees\" asp-page-handler=\"Add\"", page[(page.IndexOf("data-quick-add", StringComparison.Ordinal) - 200)..page.IndexOf("data-quick-add", StringComparison.Ordinal)]);
        foreach (var name in new[] { "name=\"FullName\"", "name=\"Email\"", "name=\"Language\"", "data-next-step", "data-add-more", "EmployeeEmailHint" })
            Assert.Contains(name, form);
        Assert.DoesNotContain("name=\"Email\" type=\"email\" class=\"form-control\" maxlength=\"256\" required", form);
        Assert.True(page.IndexOf("data-quick-add", StringComparison.Ordinal) < page.IndexOf("_PolicyDocument", StringComparison.Ordinal));
        Assert.Equal(English.Count, French.Count);
    }

    /// <summary>Change 5: right after adding someone with an email address and something to sign, "Send for signature"
    /// sends to that person at once (the "Signatures by person" send, one box), with the double-click guard.</summary>
    [Fact]
    public void Send_for_signature_after_adding_sends_at_once()
    {
        var page = Web("Pages", "App", "Employees.cshtml");
        var form = page[page.IndexOf("@if (Model.JustAddedCanSend)", StringComparison.Ordinal)..page.IndexOf("</form>", StringComparison.Ordinal)];
        Assert.Contains("asp-page=\"/App/Signatures\" asp-page-handler=\"Send\"", form);
        Assert.Contains("name=\"Send\" value=\"@person.EmployeeId\"", form);   // QT18-01: the person added and everyone still waiting
        Assert.Contains("name=\"ShownTicks\" value=\"@Model.NowTicks\"", form);
        Assert.Contains("data-added-send", form);
        Assert.Contains("@if (Model.JustAdded is not { IsNewHire: true } && !Model.JustAddedCanSend)", page);
        Assert.Contains("people.Any(p => p.EmployeeId == added.Id && p.Email is not null)", Web("Pages", "App", "Employees.cshtml.cs"));
    }

    /// <summary>Québec French: a non-breaking space before ":" in every text changed this round, none before "?".</summary>
    [Fact]
    public void The_changed_French_texts_keep_the_spaces()
    {
        foreach (var key in new[] { "EmployeeEmailHint", "NoEmailAddEmail", "SendAllNoEmail", "OtherWaysToSign", "SignOffSheetAll", "NewHireNoEmailWays", "SignaturesNoEmailHint", "EmployeesIntro", "QuickAddMore" })
        {
            Assert.DoesNotContain(" :", French[key]);
            Assert.DoesNotContain(" ?", French[key]);
            Assert.DoesNotContain(" ?", French[key]);
            Assert.DoesNotContain("·", French[key]);
        }
        var names = Entries("SharedResource.resx").Select(e => e.Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        var frNames = Entries("SharedResource.fr.resx").Select(e => e.Name).ToList();
        Assert.Equal(frNames.Count, frNames.Distinct().Count());
        Assert.Equal(names.Order(), frNames.Order());
    }
}
