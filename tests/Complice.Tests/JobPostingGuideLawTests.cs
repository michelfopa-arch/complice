using Complice.Core.Guides;

namespace Complice.Tests;

/// <summary>
/// The four Ontario job posting guides against the ESA and O. Reg. 476/24, read on e-Laws 2026-12-23
/// (docs/legal-review.md, 2026-12-22 #121 and 2026-12-23 entries).
/// </summary>
public class JobPostingGuideLawTests
{
    private static readonly GuideLibrary Library = new();

    private static readonly string[] Slugs =
        ["ontario-job-posting-rules", "pay-ranges-in-job-postings", "ai-in-hiring-disclosure", "canadian-experience-in-job-postings"];

    private static IEnumerable<string> AllText(Guide guide) =>
        new[] { guide.En, guide.Fr }.SelectMany(t =>
            new[] { t.Title, t.Description, t.Answer, t.NextText, t.NextButton }.Concat(t.Who).Concat(t.Steps).Concat(t.Notes ?? []))
        .Concat(guide.Sources.SelectMany(s => new[] { s.En, s.Fr }));

    [Fact]
    public void No_guide_states_a_same_pay_everywhere_rule_that_the_law_does_not_contain()
    {
        foreach (var slug in Slugs)
        {
            var text = string.Join("\n", AllText(Library.Find(slug)!));
            Assert.DoesNotContain("same pay information", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("wherever the same posting", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("même information salariale", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("partout où la même offre", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void No_guide_names_an_amending_act_that_does_not_exist()
    {
        // O. Reg. 476/24 s. 6 names the Working for Workers Four Act, 2024 and the Working for Workers Five Act, 2024.
        foreach (var slug in Slugs)
        {
            var text = string.Join("\n", AllText(Library.Find(slug)!));
            Assert.DoesNotContain("Working for Workers Act, 2024", text);
            Assert.DoesNotMatch(@"Loi de 2024 visant à œuvrer pour les travailleurs(?!, (quatre|cinq))", text);
        }
    }

    [Fact]
    public void The_under_25_exemption_names_Part_III_1_and_retention_points_to_section_15()
    {
        var rules = Library.Find("ontario-job-posting-rules")!;
        Assert.DoesNotContain(rules.En.Who, w => w.Contains("these rules do not apply"));
        Assert.DoesNotContain(rules.Fr.Who, w => w.Contains("ces règles ne s'appliquent pas"));
        Assert.Contains(rules.En.Who, w => w.Contains("Part III.1") && w.Contains("O. Reg. 476/24, s. 1"));
        Assert.Contains(rules.Fr.Who, w => w.Contains("partie III.1") && w.Contains("476/24, art. 1"));

        Assert.Contains(rules.En.Notes!, n => n.Contains("section 15") && n.Contains("15 (7.1)") && n.Contains("15 (7.1.1)"));
        Assert.Contains(rules.Fr.Notes!, n => n.Contains("article 15") && n.Contains("15 (7.1)") && n.Contains("15 (7.1.1)"));
        Assert.Contains(rules.Sources, s => s.Url == "https://www.ontario.ca/laws/statute/00e41");
    }

    [Fact]
    public void Retention_note_quotes_section_15_and_does_not_say_whether_it_binds_employers_under_25()
    {
        // ESA s. 15 (7.1): "publicly advertised job posting within the meaning of Part III.1"; O. Reg. 476/24 s. 1
        // exempts employers under 25 from Part III.1 only. Neither text nor the ontario.ca guide says whether s. 15 (7.1)
        // binds them (legal-review 2026-12-24): the note states both texts and must not answer the question.
        var rules = Library.Find("ontario-job-posting-rules")!;
        var en = rules.En.Notes!.Single(n => n.Contains("15 (7.1)"));
        var fr = rules.Fr.Notes!.Single(n => n.Contains("15 (7.1)"));
        Assert.Contains("within the meaning of Part III.1", en);
        Assert.Contains("section 8.6", en);
        Assert.Contains("O. Reg. 476/24, s. 1", en);
        Assert.Contains("au sens de la partie III.1", fr);
        Assert.Contains("article 8.6", fr);
        Assert.Contains("476/24", fr);
        foreach (var bad in new[] { "also applies to", "does not apply to section 15", "small employers must keep", "small employers do not" })
            Assert.DoesNotContain(bad, en);
        foreach (var bad in new[] { "s'applique aussi", "ne s'applique pas à l'article 15" })
            Assert.DoesNotContain(bad, fr);
        Assert.Contains(rules.Sources, s => s.Url.Contains("your-guide-employment-standards-act-0/requirements-related-publicly-advertised-job"));
    }

    [Fact]
    public void The_pay_range_guide_notes_that_the_repeal_of_section_8_2_is_not_in_force()
    {
        var pay = Library.Find("pay-ranges-in-job-postings")!;
        Assert.Contains(pay.En.Notes!, n => n.Contains("section 8.2") && n.Contains("not in force") && n.Contains("2024, c. 3, Sched. 2, s. 2 (2)"));
        Assert.Contains(pay.Fr.Notes!, n => n.Contains("article 8.2") && n.Contains("pas en vigueur") && n.Contains("2024, chap.\u00a03, annexe 2, par. 2 (2)"));
        Assert.Contains(pay.Sources, s => s.Url == "https://www.ontario.ca/laws/statute/00e41");
    }
}
