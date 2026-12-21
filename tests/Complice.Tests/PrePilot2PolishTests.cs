using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Second pre-pilot QA pass (docs/qa/qa-report-prepilot2-2026-12-20.md), what was left after M-01, M-02 and m-02:
/// m-03 training not yet recorded is a to-do, not a red alarm; m-04 a phone that blocks the new tab can still open the
/// rights document; p-01 Canadian "program"; p-02 sentence case for the footer titles. m-01 (the regulation among the
/// harassment policy sources) is held by QuebecRulesTests and the seed.
/// </summary>
public class PrePilot2PolishTests
{
    private static string Root()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "Complice.slnx")) && !Directory.Exists(Path.Combine(dir, "src", "Complice.Web")))
            dir = Path.GetDirectoryName(dir)!;
        return dir;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Parse(Web("Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

    [Fact]
    public void Training_not_yet_recorded_is_a_yellow_to_do()
    {
        var page = Web("Pages", "App", "Index.cshtml");
        Assert.Contains("training.Expired > 0 ? \"alert-danger\" : \"alert-warning\"", page);
        Assert.DoesNotContain("training.Expired + training.Missing > 0 ? \"alert-danger\"", page);
        Assert.Equal("Training to record", Texts("SharedResource.resx")["DashTrainingToDoTitle"]);
        Assert.Equal("Formations à inscrire", Texts("SharedResource.fr.resx")["DashTrainingToDoTitle"]);
    }

    [Fact]
    public void The_rights_step_offers_the_document_in_the_same_tab_when_nothing_opened()
    {
        var view = Web("Pages", "_SignPackRights.cshtml");
        var line = view.Split('\n').Single(l => l.Contains("data-rights-same-tab"));
        Assert.Contains("href=\"@documents[0].Url\"", line);
        Assert.DoesNotContain("target=", line);
        Assert.True(view.IndexOf("Model.RightsNotOpened", StringComparison.Ordinal) < view.IndexOf("data-rights-same-tab", StringComparison.Ordinal));
        Assert.Contains("Back button", Texts("SharedResource.resx")["PackRightsOpenHere"]);
        Assert.Contains("bouton Retour", Texts("SharedResource.fr.resx")["PackRightsOpenHere"]);
    }

    [Fact]
    public void English_says_program_and_footer_titles_use_sentence_case()
    {
        var english = Texts("SharedResource.resx");
        Assert.DoesNotContain(english, kv => kv.Value.Contains("programme", StringComparison.OrdinalIgnoreCase));
        foreach (var file in new[] { "_PrivacyEn.cshtml", "_RetentionEn.cshtml" })
            Assert.DoesNotContain("programme", Web("Pages", "Legal", file), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Information security policy", english["LegalSecurityTitle"]);
        Assert.Equal("Data retention and disposal policy", english["LegalRetentionTitle"]);
    }
}
