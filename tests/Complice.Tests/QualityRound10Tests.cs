using System.Xml.Linq;
using Complice.Core.Policies;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>
/// Quality round 10, from the timed test of 2026-12-18 (QT18-03 to QT18-07): the dashboard opens the plain "Who has not
/// signed" list, "Same person as above" on the policy forms, one short line per person already emailed, no main button
/// when nothing is ticked, and an Ontario sample policy. The browser path "Quality round 10: ..." plays them for real.
/// </summary>
public class QualityRound10Tests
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

    private static TemplateField Field(string code, int order, string? role, string? part, bool translatable = false) =>
        new(code, order, code, code, null, null, true, 100, null, translatable, role, part);

    // The harassment policy's blanks (both provinces): complaints person, second person, then who adopts.
    private static readonly TemplateField[] Harassment =
    [
        Field("report_to_name", 10, KeyPersonRoles.Complaints, KeyPersonParts.Name),
        Field("report_to_title", 20, KeyPersonRoles.Complaints, KeyPersonParts.Position, translatable: true),
        Field("alternate_name", 30, KeyPersonRoles.Alternate, KeyPersonParts.Name),
        Field("alternate_title", 40, KeyPersonRoles.Alternate, KeyPersonParts.Position, translatable: true),
        Field("signed_by_name", 50, KeyPersonRoles.Signer, KeyPersonParts.Name),
        Field("signed_by_title", 60, KeyPersonRoles.Signer, KeyPersonParts.Position, translatable: true),
    ];

    /// <summary>QT18-03: "See who has not signed" opens the plain list, not the sending form.</summary>
    [Fact]
    public void The_dashboard_opens_the_plain_unsigned_list()
    {
        var dashboard = Web("Pages", "App", "Index.cshtml");
        Assert.Contains("Model.PeopleToSign > 0 ? \"/App/Unsigned\"", dashboard);
        Assert.Contains("data-send-link", Web("Pages", "App", "Unsigned.cshtml"));   // the plain list still leads to sending
        Assert.Contains("[[DashSeeUnsigned]] opens [[UnsignedTitle]]", English["UgDashboardStep3"]);   // the user guide says so
        Assert.Contains("[[DashSeeUnsigned]] ouvre [[UnsignedTitle]]\u00a0:", French["UgDashboardStep3"]);
    }

    /// <summary>QT18-04: the name and job title typed for the complaints person go to "Adopted by", both languages.</summary>
    [Fact]
    public void Same_person_as_above_copies_the_complaints_person_into_adopted_by()
    {
        Assert.Equal("signed_by_name", SamePersonAsAbove.ButtonField(Harassment));
        Assert.Equal(
            [("report_to_name", "signed_by_name"), ("report_to_title:en", "signed_by_title:en"), ("report_to_title:fr", "signed_by_title:fr")],
            SamePersonAsAbove.KeyPairs(Harassment));

        var values = new Dictionary<string, string?>
        {
            ["report_to_name"] = "Camille Fictif", ["report_to_title:fr"] = "Gestionnaire", ["report_to_title:en"] = "Manager",
            ["alternate_name"] = "Sacha Modèle", ["signed_by_name"] = "", ["signed_by_title:fr"] = "Autre",
        };
        SamePersonAsAbove.Copy(Harassment, values);
        Assert.Equal("Camille Fictif", values["signed_by_name"]);
        Assert.Equal("Gestionnaire", values["signed_by_title:fr"]);
        Assert.Equal("Manager", values["signed_by_title:en"]);
        Assert.Equal("Sacha Modèle", values["alternate_name"]);
    }

    /// <summary>QT18-04: only where the complaints person comes first (Ontario's disconnecting policy has a contact person
    /// too); a form with the signer only, or the signer first, shows no button.</summary>
    [Fact]
    public void Same_person_as_above_only_where_the_complaints_person_is_above()
    {
        TemplateField[] disconnect =
        [
            Field("contact_name", 10, KeyPersonRoles.Complaints, KeyPersonParts.Name),
            Field("contact_title", 20, KeyPersonRoles.Complaints, KeyPersonParts.Position, translatable: true),
            Field("signed_by_name", 30, KeyPersonRoles.Signer, KeyPersonParts.Name),
            Field("signed_by_title", 40, KeyPersonRoles.Signer, KeyPersonParts.Position, translatable: true),
        ];
        Assert.Equal("signed_by_name", SamePersonAsAbove.ButtonField(disconnect));
        Assert.Null(SamePersonAsAbove.ButtonField([Harassment[4], Harassment[5]]));
        Assert.Null(SamePersonAsAbove.ButtonField([Harassment[4], Harassment[5], Harassment[0], Harassment[1]]));
        Assert.Empty(SamePersonAsAbove.KeyPairs([Harassment[4], Harassment[0]]));
    }

    /// <summary>QT18-04: the button works with JavaScript (page.js copies) and without (a preview that copies on the server).</summary>
    [Fact]
    public void Same_person_as_above_works_with_and_without_javascript()
    {
        var field = Web("Pages", "App", "_PolicyField.cshtml");
        Assert.Contains("asp-page-handler=\"SamePerson\" asp-fragment=\"@Id(shownKey)\" formnovalidate", field);
        Assert.DoesNotContain("asp-page-handler=\"Preview\"", field);   // the preview buttons stay the only ones posting to Preview
        Assert.Contains("data-same-as-above=", field);
        Assert.Contains("SamePersonAsAbove.Copy(Template!.Fields, Values)", Web("Pages", "App", "Policy.cshtml.cs"));
        Assert.Contains("OnPostSamePersonAsync", Web("Pages", "App", "Policy.cshtml.cs"));
        Assert.Contains("[data-same-as-above]", Web("wwwroot", "js", "page.js"));
        // Enter presses the form's first button: the preview, never the copy (it would overwrite the signer).
        var form = Web("Pages", "App", "Policy.cshtml");
        Assert.True(form.IndexOf("data-enter-previews", StringComparison.Ordinal) is > 0 and var enter
            && enter < form.IndexOf("_PolicyField", StringComparison.Ordinal));
        Assert.Equal("Same person as above", English["SamePersonAsAbove"]);
        Assert.Equal("Même personne que ci-dessus", French["SamePersonAsAbove"]);
    }

    /// <summary>QT18-05: one short line per person already emailed; the 24-hour rule once, above the list, not under the button.</summary>
    [Fact]
    public void People_already_emailed_get_one_short_line_and_the_rule_is_said_once()
    {
        Assert.Equal("lien envoyé par courriel le {0}", French["PersonEmailedRecently"]);
        Assert.Equal("link emailed on {0}", English["PersonEmailedRecently"]);
        Assert.DoesNotContain("24", English["SendAllConfirmHint"]);
        Assert.DoesNotContain("24", French["SendAllConfirmHint"]);
        Assert.Contains("24 hours", English["SignaturesRecentUnchecked"]);
        Assert.Contains("24\u00a0heures\u00a0:", French["SignaturesRecentUnchecked"]);
        var page = Web("Pages", "App", "Signatures.cshtml");
        Assert.Contains("@if (Model.WithEmail.Any(Model.IsRecent))", page);
        Assert.True(page.IndexOf("data-recent-unchecked", StringComparison.Ordinal) < page.IndexOf("id=\"send-form\"", StringComparison.Ordinal));
    }

    /// <summary>QT18-06: with no box ticked, "Send to the people ticked" is a secondary button; page.js follows the boxes.</summary>
    [Fact]
    public void Send_to_the_people_ticked_is_not_the_main_button_when_nothing_is_ticked()
    {
        var page = Web("Pages", "App", "Signatures.cshtml");
        Assert.Contains("var anyTicked = Model.WithEmail.Any(p => !Model.IsRecent(p));", page);
        Assert.Contains("class=\"btn @(anyTicked ? \"text-white bg-brand\" : \"btn-outline-secondary\")\" data-send-ticked=", page);
        var script = Web("wwwroot", "js", "page.js");
        Assert.Contains("[data-send-ticked]", script);
        Assert.Contains("button.classList.toggle(\"btn-outline-secondary\", !any)", script);
    }

    /// <summary>QT18-07: the Ontario home shows a sample policy too, an English PDF of the fictional business with no
    /// "Complice" inside (the file check is in SampleDocumentTests).</summary>
    [Fact]
    public void Ontario_offers_a_sample_policy_without_the_product_name()
    {
        var policy = Assert.Single(SampleDocuments.Ontario, d => d.Kind == "policy");
        Assert.Equal("en", policy.Language);
        Assert.StartsWith("/samples/on/", policy.Path);
        var bytes = File.ReadAllBytes(Path.Combine(Root(), "src", "Complice.Web", "wwwroot", "samples", "on", Path.GetFileName(policy.Path)));
        using var document = UglyToad.PdfPig.PdfDocument.Open(bytes);
        var text = string.Join("\n", document.GetPages().Select(p => p.Text)) + document.Information.Title + document.Information.Creator;
        Assert.Contains("Sample Hardware Ltd.", text);
        Assert.DoesNotContain("Complice", text, StringComparison.OrdinalIgnoreCase);
    }
}
