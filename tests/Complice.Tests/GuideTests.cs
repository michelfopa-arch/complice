using System.Text.RegularExpressions;
using Complice.Core;
using Complice.Core.Data;
using Complice.Core.Guides;
using Complice.Core.Rules;
using Complice.Core.Tenants;

namespace Complice.Tests;

/// <summary>The public answer pages, 39 for Ontario and 39 for Québec: complete in both languages and pointing at things that exist.</summary>
public partial class GuideTests
{
    private static readonly GuideLibrary Library = new();

    public static TheoryData<string> Slugs()
    {
        var data = new TheoryData<string>();
        foreach (var guide in Library.All) data.Add(guide.Slug);
        return data;
    }

    [Fact]
    public void Loads_the_39_Ontario_guides_and_the_39_Quebec_guides()
    {
        Assert.Equal(78, Library.All.Count);
        Assert.Equal(Enumerable.Range(1, 39), Library.For("ON").Select(g => g.Order).Order());
        Assert.Equal(Enumerable.Range(1, 39), Library.For("QC").Select(g => g.Order).Order());
        Assert.All(Library.All, g => Assert.Contains(g.Jurisdiction, new[] { "ON", "QC" }));
        Assert.Equal(156, Library.All.SelectMany(g => new[] { g.Slug, g.SlugFr }).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Each_guide_is_complete_in_both_languages(string slug)
    {
        var guide = Library.Find(slug)!;
        Assert.Matches(SlugPattern(), guide.Slug);
        Assert.Matches(SlugPattern(), guide.SlugFr);
        Assert.Contains(guide.Group, GuideLibrary.Groups);
        Assert.True(guide.Updated <= DateOnly.FromDateTime(DateTime.Today.AddDays(1)));

        foreach (var text in new[] { guide.En, guide.Fr })
        {
            Assert.False(string.IsNullOrWhiteSpace(text.Title));
            Assert.InRange(text.Description.Length, 50, 300);
            Assert.False(string.IsNullOrWhiteSpace(text.Answer));
            Assert.NotEmpty(text.Who);
            Assert.InRange(text.Steps.Count, 3, 5);
            Assert.False(string.IsNullOrWhiteSpace(text.NextText));
            Assert.False(string.IsNullOrWhiteSpace(text.NextButton));
            Assert.All(text.Who.Concat(text.Steps).Concat(text.Notes ?? []), line => Assert.False(string.IsNullOrWhiteSpace(line)));
        }
        Assert.Equal(guide.En.Who.Count, guide.Fr.Who.Count);
        Assert.Equal(guide.En.Steps.Count, guide.Fr.Steps.Count);
        Assert.Equal(guide.En.Notes?.Count ?? 0, guide.Fr.Notes?.Count ?? 0);
    }

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Each_guide_has_official_sources_and_a_known_next_step(string slug)
    {
        var guide = Library.Find(slug)!;
        Assert.NotEmpty(guide.Sources);
        Assert.All(guide.Sources, s =>
        {
            Assert.StartsWith("https://", s.Url);
            Assert.True(s.UrlFr is null || s.UrlFr.StartsWith("https://"));
            Assert.False(string.IsNullOrWhiteSpace(s.En));
            Assert.False(string.IsNullOrWhiteSpace(s.Fr));
        });
        Assert.Contains(guide.Next.Page, GuideLibrary.NextPages);
        Assert.Equal(guide.Next.Page == "/Obligations/Detail", guide.Next.Slug is not null);
    }

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Each_Quebec_guide_is_gender_neutral_in_French(string slug)
    {
        var guide = Library.Find(slug)!;
        if (guide.Jurisdiction != "QC") return; // The Ontario guides still quote the statutes' wording (legal review, roadmap #54).
        var fr = guide.Fr;
        var lines = new[] { fr.Title, fr.Description, fr.Answer, fr.NextText, fr.NextButton }.Concat(fr.Who).Concat(fr.Steps).Concat(fr.Notes ?? []);
        var problems = lines.SelectMany(line => GenderNeutralFrenchTests.Problems(slug, line)).ToList();
        Assert.True(problems.Count == 0, "Gendered French:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Finds_guides_by_slug_and_by_obligation()
    {
        Assert.Equal("vacation-pay", Library.Find("Vacation-Pay")?.Slug);
        Assert.Equal("vacation-pay", Library.Find("paie-de-vacances")?.Slug);
        Assert.Equal("paie-de-vacances", Library.Find("vacation-pay")!.SlugFor("fr"));
        Assert.Null(Library.Find("nothing-here"));
        var harassment = Library.ForObligation("ON", "harassment_policy").Select(g => g.Slug).ToList();
        Assert.Contains("workplace-harassment-policy", harassment);
        Assert.Contains("harassment-complaint-next-steps", harassment);
        Assert.Equal(["quebec-hiring-your-first-employee", "quebec-harassment-policy", "quebec-required-workplace-posters", "quebec-proof-staff-signed-policies", "quebec-sexual-violence-regulation", "quebec-harassment-complaint"], Library.ForObligation("QC", "harassment_policy").Select(g => g.Slug));

        // Each province's site finds only its own guides.
        Assert.NotNull(Library.Find("jours-feries-quebec", "QC"));
        Assert.Null(Library.Find("jours-feries-quebec", "ON"));
        Assert.Null(Library.Find("vacation-pay", "QC"));
    }

    [Fact]
    public void A_yes_to_subcontractors_in_the_quiz_points_to_the_province_guide()
    {
        var yes = new Dictionary<string, string> { ["subcontractors"] = "yes", ["headcount"] = "n6_9" };
        Assert.Equal(["quebec-hiring-subcontractors", "quebec-revenu-quebec-attestation"], Library.ForAnswers("QC", yes).Select(g => g.Slug));
        Assert.Equal(["wsib-clearance-certificate"], Library.ForAnswers("ON", yes).Select(g => g.Slug));
        Assert.Empty(Library.ForAnswers("QC", new Dictionary<string, string> { ["subcontractors"] = "no" }));
        Assert.Empty(Library.ForAnswers("ON", new Dictionary<string, string>()));

        // Québec content stays on the Québec site, Ontario content on the Ontario site.
        Assert.Null(Library.Find("wsib-clearance-certificate", "QC"));
        Assert.Null(Library.Find("sous-traitance-attestation-conformite-cnesst", "ON"));
        Assert.DoesNotContain("WSIB", Library.Find("quebec-hiring-subcontractors")!.Fr.Answer);
        Assert.DoesNotContain("CNESST", Library.Find("wsib-clearance-certificate")!.En.Answer);
    }

    [Fact]
    public void The_sick_day_and_overtime_guides_give_each_province_its_own_numbers_and_sources()
    {
        // Weekly guides 2026-12: Québec (LNT, CNESST) and Ontario (ESA) each on their own site.
        var quebecSick = Library.Find("conges-de-maladie-quebec", "QC")!;
        Assert.Contains("26", quebecSick.Fr.Answer);
        Assert.Contains("2 premières journées", quebecSick.Fr.Answer);
        Assert.Contains(quebecSick.Fr.Steps, s => s.Contains("3 premières absences"));
        var quebecOvertime = Library.Find("heures-supplementaires-quebec", "QC")!;
        Assert.Contains("40 heures", quebecOvertime.Fr.Answer);
        var ontarioSick = Library.Find("ontario-sick-days", "ON")!;
        Assert.Contains("3 days", ontarioSick.En.Answer);
        Assert.Contains("October 28, 2024", ontarioSick.En.Answer);
        var ontarioOvertime = Library.Find("ontario-overtime-pay", "ON")!;
        Assert.Contains("44 hours", ontarioOvertime.En.Answer);

        foreach (var guide in new[] { quebecSick, quebecOvertime })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://www\.quebec\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "ON"));
        }
        foreach (var guide in new[] { ontarioSick, ontarioOvertime })
        {
            Assert.All(guide.Sources, s => Assert.StartsWith("https://www.ontario.ca/", s.Url));
            Assert.Null(Library.Find(guide.SlugFr, "QC"));
        }
    }

    [Fact]
    public void The_minimum_wage_probation_and_break_guides_give_each_province_its_own_numbers_and_sources()
    {
        // Weekly guides batch 2 (2026-12-14): rates state the date they apply from; each province on its own site.
        var quebecWage = Library.Find("salaire-minimum-quebec", "QC")!;
        Assert.Contains("16,60 $", quebecWage.Fr.Answer);
        Assert.Contains("13,30 $", quebecWage.Fr.Answer);
        Assert.Contains("1er mai 2026", quebecWage.Fr.Answer);
        Assert.Contains("$16.60", quebecWage.En.Answer);
        var quebecProbation = Library.Find("periode-de-probation-quebec", "QC")!;
        Assert.Contains("3 mois", quebecProbation.Fr.Answer);
        Assert.Contains(quebecProbation.Fr.Steps, s => s.Contains("45 jours"));
        Assert.Equal(["/Tools/QuebecTerminationNotice"], quebecProbation.RelatedTools.Select(t => t.Page));
        var quebecBreaks = Library.Find("pause-repas-quebec", "QC")!;
        Assert.Contains("30 minutes", quebecBreaks.Fr.Answer);
        Assert.Contains("32 heures", quebecBreaks.Fr.Answer);

        var ontarioWage = Library.Find("ontario-minimum-wage", "ON")!;
        Assert.Contains("$17.95", ontarioWage.En.Answer);
        Assert.Contains("$16.90", ontarioWage.En.Answer);
        Assert.Contains("October 1, 2026", ontarioWage.En.Answer);
        var ontarioProbation = Library.Find("ontario-probation-period", "ON")!;
        Assert.Contains("3 months", ontarioProbation.En.Answer);
        Assert.Equal(["/Tools/TerminationPay"], ontarioProbation.RelatedTools.Select(t => t.Page));
        var ontarioBreaks = Library.Find("ontario-eating-periods-and-rest", "ON")!;
        Assert.Contains("5 hours", ontarioBreaks.En.Answer);
        Assert.Contains("11 consecutive hours", ontarioBreaks.En.Answer);

        foreach (var guide in new[] { quebecWage, quebecProbation, quebecBreaks })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://www\.quebec\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "ON"));
            Assert.Null(Library.Find(guide.SlugFr, "ON"));
            Assert.DoesNotContain("Ontario", guide.Fr.Answer + guide.En.Answer);
        }
        foreach (var guide in new[] { ontarioWage, ontarioProbation, ontarioBreaks })
        {
            Assert.All(guide.Sources, s => Assert.StartsWith("https://www.ontario.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "QC"));
            Assert.Null(Library.Find(guide.SlugFr, "QC"));
            Assert.DoesNotContain("CNESST", guide.Fr.Answer + guide.En.Answer);
        }
        // SEO: descriptions short enough not to be cut in search results.
        foreach (var guide in new[] { quebecWage, quebecProbation, quebecBreaks, ontarioWage, ontarioProbation, ontarioBreaks })
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
    }

    [Fact]
    public void The_food_handler_family_leave_and_tip_guides_give_each_province_its_own_numbers_and_sources()
    {
        // Weekly guides batch 3 (2026-12-14): staff side of food hygiene only; each province on its own site.
        var quebecFood = Library.Find("formation-hygiene-salubrite-alimentaires-quebec", "QC")!;
        Assert.Contains("10 %", quebecFood.Fr.Answer);
        Assert.Contains("Gestionnaire d'établissement alimentaire", quebecFood.Fr.Answer);
        Assert.Contains("MAPAQ", quebecFood.Fr.Answer);
        Assert.Contains("Montréal", quebecFood.En.Answer);
        Assert.Contains(quebecFood.Fr.Steps, s => s.Contains("12 mois"));
        var quebecFamily = Library.Find("obligations-familiales-et-deces-quebec", "QC")!;
        Assert.Contains("10 jours", quebecFamily.Fr.Answer);
        Assert.Contains("5 jours, dont 2 avec salaire", quebecFamily.Fr.Answer);
        Assert.Contains(quebecFamily.Fr.Steps, s => s.Contains("jamais un certificat médical"));
        Assert.Equal(["/Tools/QuebecHolidayPay"], quebecFamily.RelatedTools.Select(t => t.Page));
        var quebecTips = Library.Find("pourboires-et-partage-quebec", "QC")!;
        Assert.Contains("50 % + 1", quebecTips.Fr.Answer);
        Assert.Contains("13,30 $", quebecTips.Fr.Answer);

        var ontarioFood = Library.Find("ontario-food-handler-certification", "ON")!;
        Assert.Contains("every hour", ontarioFood.En.Answer);
        Assert.Contains("493/17", ontarioFood.En.Answer);
        Assert.Contains("public health unit", ontarioFood.En.Answer);
        var ontarioFamily = Library.Find("ontario-family-responsibility-and-bereavement-leave", "ON")!;
        Assert.Contains("3 days", ontarioFamily.En.Answer);
        Assert.Contains("2 days", ontarioFamily.En.Answer);
        Assert.Contains("2 consecutive weeks", ontarioFamily.En.Answer);
        var ontarioTips = Library.Find("ontario-tips-and-tip-pooling", "ON")!;
        Assert.Contains("tip pool", ontarioTips.En.Answer);
        Assert.Contains(ontarioTips.En.Steps, s => s.Contains("1.5%"));

        foreach (var guide in new[] { quebecFood, quebecFamily, quebecTips })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://www\.quebec\.ca/|^https://montreal\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "ON"));
            Assert.Null(Library.Find(guide.SlugFr, "ON"));
            Assert.DoesNotContain("Ontario", guide.Fr.Answer + guide.En.Answer);
        }
        foreach (var guide in new[] { ontarioFood, ontarioFamily, ontarioTips })
        {
            Assert.All(guide.Sources, s => Assert.StartsWith("https://www.ontario.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "QC"));
            Assert.Null(Library.Find(guide.SlugFr, "QC"));
            Assert.DoesNotContain("CNESST", guide.Fr.Answer + guide.En.Answer);
            Assert.DoesNotContain("MAPAQ", guide.Fr.Answer + guide.En.Answer);
        }
        // French typography: a non-breaking space before a colon, never a plain one.
        foreach (var guide in new[] { quebecFood, quebecFamily, quebecTips, ontarioFood, ontarioFamily, ontarioTips })
        {
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_poster_guides_link_each_official_download_on_their_own_province_site()
    {
        // Roadmap #90 (2026-12-15): link straight to each official poster, never a hosted copy; each province on its own site.
        var ontario = Library.Find("required-workplace-posters", "ON")!;
        var quebec = Library.Find("affiches-obligatoires-quebec", "QC")!;
        Assert.Null(Library.Find("quebec-required-workplace-posters", "ON"));
        Assert.Null(Library.Find("required-workplace-posters", "QC"));

        // Ontario: the health and safety poster, Form 82 and the employment standards poster, each in English and French.
        Assert.All(ontario.Sources, s => Assert.Matches(@"^https://(www|files)\.ontario\.ca/|^https://www\.wsib\.ca/", s.Url));
        foreach (var file in new[] { "mltsd-prevention-poster-", "0082", "employment-standards-poster-", "tobacco-and-electronic-cigarette-signs-" })
        {
            var download = Assert.Single(ontario.Sources, s => s.Url.Contains(file) && s.Url.EndsWith(".pdf"));
            Assert.NotNull(download.UrlFr);
            Assert.EndsWith(".pdf", download.UrlFr);
            Assert.NotEqual(download.Url, download.UrlFr);
        }
        Assert.Contains("not posted", ontario.En.Answer);
        Assert.DoesNotContain("CNESST", ontario.En.Answer + ontario.Fr.Answer);

        // Québec: the CNESST first aid poster and the MSSS no smoking poster, plus the CNESST templates the business fills in.
        Assert.All(quebec.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://publications\.msss\.gouv\.qc\.ca/", s.Url));
        Assert.Contains(quebec.Sources, s => s.Url.EndsWith("dc900-801web_1.pdf"));
        Assert.Contains(quebec.Sources, s => s.Url.EndsWith("19-534-03W.pdf"));
        Assert.Contains(quebec.Sources, s => s.Url.EndsWith("modele-politique-harcelement.docx"));
        Assert.Contains("60 jours", quebec.Fr.Answer);
        Assert.DoesNotContain("Ontario", quebec.En.Answer + quebec.Fr.Answer + string.Concat(quebec.Fr.Who) + string.Concat(quebec.En.Who));
        Assert.DoesNotContain("WSIB", quebec.En.Answer + quebec.Fr.Answer);

        foreach (var guide in new[] { ontario, quebec })
        {
            Assert.Equal("/Account/SignIn", guide.Next.Page);
            Assert.Contains("printable pack", guide.En.NextText);
            Assert.Contains("trousse imprimable", guide.Fr.NextText);
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_Revenu_Quebec_attestation_guide_is_on_the_Quebec_site_only_and_linked_with_the_subcontractor_guide()
    {
        // Weekly guide 2026-12-16 (acquisition plan 4.1b): only what Revenu Québec's page and Québec.ca say, quoted.
        var guide = Library.Find("attestation-revenu-quebec", "QC")!;
        Assert.Equal("quebec-revenu-quebec-attestation", guide.Slug);
        Assert.Equal(guide, Library.Find("quebec-revenu-quebec-attestation", "QC"));
        Assert.Null(Library.Find("attestation-revenu-quebec", "ON"));
        Assert.Null(Library.Find("quebec-revenu-quebec-attestation", "ON"));
        Assert.DoesNotContain(guide, Library.For("ON"));

        Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.revenuquebec\.ca/fr/|^https://www\.quebec\.ca/", s.Url));
        Assert.Contains(guide.Sources, s => s.Url == "https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/");
        Assert.Contains("« requise pour certains contrats dans certains secteurs d'activité, comme le secteur de la construction et celui de l'entretien d'édifices publics »", guide.Fr.Answer);
        Assert.Contains("Mon dossier pour les entreprises", string.Concat(guide.Fr.Steps));
        Assert.Contains(guide.Fr.Steps, s => s.Contains("hyperlien"));
        Assert.Contains(guide.Fr.Who, s => s.Contains("Autorité des marchés publics"));
        Assert.Contains(guide.Fr.Who, s => s.Contains("agences de placement de personnel"));
        Assert.DoesNotContain("Ontario", guide.Fr.Answer + guide.En.Answer + string.Concat(guide.Fr.Who) + string.Concat(guide.En.Who));
        Assert.DoesNotContain("WSIB", guide.Fr.Answer + guide.En.Answer);

        // The next step is the quiz (a yes to subcontractors points here), then the subcontractor documents and their expiry reminder.
        Assert.Equal(PublicTools.Quiz, guide.Next.Page);
        Assert.Equal(new GuideQuizAnswer("subcontractors", "yes"), guide.QuizAnswer);
        Assert.Contains("14 jours avant la date d'expiration", guide.Fr.NextText);
        Assert.Contains("14 days before the expiry date", guide.En.NextText);

        // Linked both ways: same group as the subcontractor guide, so each lists the other under "Related".
        var subcontractors = Library.Find("quebec-hiring-subcontractors", "QC")!;
        Assert.Contains(guide, RelatedLinks.ForGuide(Library, "QC", [], subcontractors).Guides);
        Assert.Contains(subcontractors, RelatedLinks.ForGuide(Library, "QC", [], guide).Guides);
        Assert.Contains(subcontractors.Fr.Notes!, n => n.Contains("attestation de Revenu Québec"));

        // French typography and search snippet length.
        var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
        Assert.All(fr, line => Assert.DoesNotContain(" :", line));
        Assert.All(fr, line => Assert.DoesNotContain("« ", line));
        Assert.All(fr, line => Assert.DoesNotContain(" »", line));
        Assert.All(fr, line => Assert.DoesNotContain(" ?", line));
        Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
    }

    [Fact]
    public void The_harassment_and_prevention_guides_answer_example_template_and_mandatory_and_lead_to_the_template()
    {
        // Director decision 2026-12-16 (acquisition plan 4.1b): titles and first lines as people type them.
        var harassment = Library.Find("politique-harcelement-quebec", "QC")!;
        Assert.Contains("harcèlement psychologique", harassment.Fr.Title, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("obligatoire", harassment.Fr.Title);
        Assert.Contains("modèle", harassment.Fr.Title);
        Assert.Contains("exemple", harassment.Fr.Title, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("Oui, elle est obligatoire", harassment.Fr.Answer);
        Assert.Contains("modèle de politique", harassment.Fr.Answer);
        Assert.Contains(harassment.Sources, s => s.Url.Contains("modele-politique-en-matiere-harcelement"));
        Assert.Equal(("/Obligations/Detail", "harassment-policy"), (harassment.Next.Page, harassment.Next.Slug));
        Assert.Equal("Voir le modèle", harassment.Fr.NextButton);

        var prevention = Library.Find("programme-de-prevention-ou-plan-d-action", "QC")!;
        Assert.Contains("plan d'action SST", prevention.Fr.Title);
        Assert.Contains("Exemple et modèle", prevention.Fr.Title);
        Assert.Contains("obligatoire", prevention.Fr.Answer);
        Assert.Equal(("/Obligations/Detail", "prevention-action-plan"), (prevention.Next.Page, prevention.Next.Slug));
        Assert.Contains("modèle de programme de prévention", prevention.Fr.NextText);

        foreach (var guide in new[] { harassment, prevention })
        {
            Assert.Contains("template", guide.En.Title, StringComparison.OrdinalIgnoreCase);
            Assert.All(new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer }, line => Assert.DoesNotContain(" :", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_proof_and_parental_leave_guides_give_each_province_its_own_numbers_and_sources()
    {
        // Weekly guides batch 5 (2026-12-18): proof that staff received the policies (a suggestion, never a legal duty)
        // and the leaves around a birth, from the employer's side; each province on its own site.
        var quebecProof = Library.Find("preuve-personnel-politiques-signees-quebec", "QC")!;
        Assert.Contains("81.19", quebecProof.Fr.Answer);
        Assert.Contains("rendre disponible", quebecProof.Fr.Answer);
        Assert.Contains("n'exigent ni signature ni accusé de réception", quebecProof.Fr.Answer);
        Assert.StartsWith("Suggestion", quebecProof.Fr.Steps[2]);
        var quebecLeave = Library.Find("conges-maternite-paternite-parental-quebec", "QC")!;
        Assert.Contains("18 semaines", quebecLeave.Fr.Answer);
        Assert.Contains("5 semaines", quebecLeave.Fr.Answer);
        Assert.Contains("65 semaines", quebecLeave.Fr.Answer);
        Assert.Contains("RQAP", quebecLeave.Fr.Answer);
        Assert.Contains(quebecLeave.Fr.Steps, s => s.Contains("relevé d'emploi"));
        // Legal check 2026-12-18: LNT s. 81.14 says « présumée avoir démissionné »; the ESA term is "legally qualified
        // medical practitioner" (« médecin dûment qualifié », s. 46.1).
        Assert.Contains(quebecLeave.Fr.Steps, s => s.Contains("présumée avoir démissionné (article 81.14)"));
        Assert.DoesNotContain("démissionnaire", string.Concat(quebecLeave.Fr.Steps));

        var ontarioProof = Library.Find("ontario-proof-staff-received-policies", "ON")!;
        Assert.Contains("32.0.8", ontarioProof.En.Answer);
        Assert.Contains("at least one year", ontarioProof.En.Answer);
        Assert.Contains("do not require a signature", ontarioProof.En.Answer);
        Assert.StartsWith("Suggestion", ontarioProof.En.Steps[2]);
        var ontarioLeave = Library.Find("ontario-pregnancy-and-parental-leave", "ON")!;
        Assert.Contains("17 weeks", ontarioLeave.En.Answer);
        Assert.Contains("61 weeks", ontarioLeave.En.Answer);
        Assert.Contains("63 weeks", ontarioLeave.En.Answer);
        Assert.Contains(ontarioLeave.En.Steps, s => s.Contains("3 years"));
        Assert.Contains(ontarioLeave.En.Steps, s => s.Contains("legally qualified medical practitioner"));
        Assert.Contains(ontarioLeave.Fr.Steps, s => s.Contains("médecin dûment qualifié"));

        foreach (var guide in new[] { quebecProof, quebecLeave })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://www\.quebec\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "ON"));
            Assert.Null(Library.Find(guide.SlugFr, "ON"));
            Assert.DoesNotContain("Ontario", guide.Fr.Answer + guide.En.Answer + string.Concat(guide.Fr.Who) + string.Concat(guide.En.Who));
            Assert.DoesNotContain("WSIB", guide.Fr.Answer + guide.En.Answer);
        }
        foreach (var guide in new[] { ontarioProof, ontarioLeave })
        {
            Assert.All(guide.Sources, s => Assert.StartsWith("https://www.ontario.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "QC"));
            Assert.Null(Library.Find(guide.SlugFr, "QC"));
            Assert.DoesNotContain("CNESST", guide.Fr.Answer + guide.En.Answer);
            Assert.DoesNotContain("RQAP", guide.Fr.Answer + guide.En.Answer);
        }

        // The proof guides lead to an account (signatures and the proof binder), never promise compliance, and sit in
        // the policies group so each is listed under "Related" on the province's policy guides.
        foreach (var guide in new[] { quebecProof, ontarioProof })
        {
            Assert.Equal("/Account/SignIn", guide.Next.Page);
            Assert.Equal("policies", guide.Group);
            Assert.Contains("proof binder", guide.En.NextText);
            Assert.Contains("cahier de preuves", guide.Fr.NextText);
            Assert.DoesNotContain("complian", string.Concat(guide.En.Steps) + guide.En.NextText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("conformité", string.Concat(guide.Fr.Steps) + guide.Fr.NextText, StringComparison.OrdinalIgnoreCase);
        }
        Assert.Contains(quebecProof, RelatedLinks.ForGuide(Library, "QC", [], Library.Find("quebec-harassment-policy")!).Guides);
        Assert.Contains(ontarioProof, RelatedLinks.ForGuide(Library, "ON", [], Library.Find("workplace-harassment-policy")!).Guides);

        // French typography and search snippet length.
        foreach (var guide in new[] { quebecProof, quebecLeave, ontarioProof, ontarioLeave })
        {
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(fr, line => Assert.DoesNotContain(" ?", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_record_of_employment_pay_slip_and_reprisal_guides_cite_their_own_texts()
    {
        // Weekly guides batch 6 (2026-12-18): the federal record of employment on each province's site, the Québec pay
        // slip (LNT s. 46) and the Québec prohibited practices (LNT s. 122 and 123, 45 days).
        var quebecRoe = Library.Find("releve-d-emploi-quebec", "QC")!;
        var ontarioRoe = Library.Find("ontario-record-of-employment", "ON")!;
        foreach (var roe in new[] { quebecRoe, ontarioRoe })
        {
            Assert.Contains("section 19 of the Employment Insurance Regulations", roe.En.Answer);
            Assert.Contains("l'article 19 du Règlement sur l'assurance-emploi", roe.Fr.Answer);
            Assert.Contains("60%", roe.En.Answer);
            Assert.Contains("60\u00a0%", roe.Fr.Answer);
            Assert.Contains(roe.En.Steps, s => s.Contains("13 or fewer pay periods") && s.Contains("whichever is later"));
            Assert.Contains(roe.Sources, s => s.Url.StartsWith("https://www.canada.ca/en/") && s.UrlFr!.StartsWith("https://www.canada.ca/fr/"));
            Assert.Contains(roe.Sources, s => s.Url == "https://laws-lois.justice.gc.ca/eng/regulations/SOR-96-332/");
        }
        Assert.Contains(quebecRoe.En.Steps, s => s.Contains("RQAP"));
        Assert.Contains(quebecRoe.Fr.Steps, s => s.Contains("certificat de travail (article 84"));
        Assert.Contains(ontarioRoe.En.Steps, s => s.Contains("7 days after the employment ends"));
        Assert.Equal("/Tools/QuebecTerminationNotice", quebecRoe.Next.Page);
        Assert.Equal("/Tools/TerminationPay", ontarioRoe.Next.Page);

        var paySlip = Library.Find("bulletin-de-paie-quebec", "QC")!;
        Assert.Equal("pay", paySlip.Group);
        Assert.Contains("L'article 46", paySlip.Fr.Answer);
        Assert.Contains("pas seulement le rendre disponible", paySlip.Fr.Answer);
        Assert.Contains(paySlip.Fr.Steps, s => s.Contains("article 47"));
        Assert.Contains(paySlip.Fr.Steps, s => s.Contains("16 jours"));

        var reprisals = Library.Find("pratiques-interdites-represailles-quebec", "QC")!;
        Assert.Contains("45 jours", reprisals.Fr.Answer);
        Assert.Contains("90 jours", reprisals.Fr.Answer);
        Assert.Contains("(article 123)", reprisals.Fr.Answer);
        Assert.Contains(reprisals.Fr.Steps, s => s.Contains("l'article 17 de ce code"));
        Assert.Contains(reprisals.Fr.Steps, s => s.Contains("20 semaines"));
        Assert.Contains("Nous suggérons", reprisals.Fr.Steps[1]);
        Assert.Contains("We suggest", reprisals.En.Steps[1]);

        foreach (var guide in new[] { quebecRoe, paySlip, reprisals })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://www\.quebec\.ca/|^https://www\.canada\.ca/|^https://laws-lois\.justice\.gc\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "ON"));
            Assert.Null(Library.Find(guide.SlugFr, "ON"));
        }
        Assert.All(ontarioRoe.Sources, s => Assert.Matches(@"^https://www\.ontario\.ca/|^https://www\.canada\.ca/|^https://laws-lois\.justice\.gc\.ca/", s.Url));
        Assert.Null(Library.Find(ontarioRoe.Slug, "QC"));
        Assert.Null(Library.Find(ontarioRoe.SlugFr, "QC"));
        var ontarioText = string.Concat(new[] { ontarioRoe.En, ontarioRoe.Fr }.SelectMany(t => new[] { t.Answer, t.Description }.Concat(t.Who).Concat(t.Steps).Concat(t.Notes ?? [])));
        Assert.DoesNotContain("CNESST", ontarioText);
        Assert.DoesNotContain("RQAP", ontarioText);

        // The record of employment guides link each province's own calculators.
        Assert.Contains(quebecRoe, Library.ForTool("QC", "/Tools/QuebecTerminationNotice"));
        Assert.Contains(ontarioRoe, Library.ForTool("ON", "/Tools/TerminationPay"));
        Assert.Contains(paySlip, Library.ForTool("QC", "/Tools/QuebecVacationPay"));

        // Information, never a promise; French typography and search snippet length.
        foreach (var guide in new[] { quebecRoe, ontarioRoe, paySlip, reprisals })
        {
            Assert.DoesNotContain("complian", string.Concat(guide.En.Steps) + guide.En.Answer + guide.En.NextText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("conformité", string.Concat(guide.Fr.Steps) + guide.Fr.Answer + guide.Fr.NextText, StringComparison.OrdinalIgnoreCase);
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(fr, line => Assert.DoesNotContain(" ?", line));
            Assert.All(fr, line => Assert.DoesNotContain("« ", line));
            Assert.All(fr, line => Assert.DoesNotContain(" »", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_accessibility_and_sexual_violence_guides_give_their_thresholds_and_dates()
    {
        // Weekly guides batch 7 (2026-12-19): Ontario accessibility by size (1, 20, 50) and the Québec regulation on
        // sexual violence (Order in Council 741-2026), not in force before 2027-05-27 (training 2028-05-27).
        var accessibility = Library.Find("ontario-accessibility-policy-training-report", "ON")!;
        Assert.Equal(accessibility, Library.Find("accessibilite-politique-formation-rapport-ontario", "ON"));
        Assert.Contains("With fewer than 20 employees, there is no report to file", accessibility.En.Answer);
        Assert.Contains("every three years: the current deadline is December 31, 2026", accessibility.En.Answer);
        Assert.Contains("With 50 or more, the policies must be in writing", accessibility.En.Answer);
        Assert.Contains("À moins de 20 personnes employées, il n'y a pas de rapport à déposer", accessibility.Fr.Answer);
        Assert.Contains("le 31 décembre 2026", accessibility.Fr.Answer);
        Assert.Contains("À partir de 50, les politiques doivent être écrites", accessibility.Fr.Answer);
        Assert.All(accessibility.Sources, s => Assert.Matches(@"^https://www\.ontario\.ca/|^https://forms\.mgcs\.gov\.on\.ca/", s.Url));
        Assert.Null(Library.Find(accessibility.Slug, "QC"));
        Assert.Null(Library.Find(accessibility.SlugFr, "QC"));
        Assert.Contains(accessibility, Library.ForObligation("ON", "aoda_report"));
        Assert.Contains(accessibility, Library.ForObligation("ON", "aoda_customer_service"));

        // Linked with the 25-employee guide (same group, both ways) and from the news on the report's deadline.
        var reaching25 = Library.Find("reaching-25-employees", "ON")!;
        Assert.Contains(reaching25, RelatedLinks.ForGuide(Library, "ON", [], accessibility).Guides);
        Assert.Contains(accessibility, RelatedLinks.ForGuide(Library, "ON", [], reaching25).Guides);
        Assert.Contains(accessibility.Slug, new Complice.Core.News.NewsLibrary().All.Single(n => n.Slug == "accessibility-report-due-december-31-2026").Guides);

        var violence = Library.Find("reglement-violence-caractere-sexuel-travail-quebec", "QC")!;
        Assert.Equal(violence, Library.Find("quebec-sexual-violence-regulation", "QC"));
        Assert.Contains("décret 741-2026", violence.Fr.Answer);
        Assert.Contains("Il entre en vigueur le 27 mai 2027", violence.Fr.Answer);
        Assert.Contains("27 mai 2028", violence.Fr.Answer);
        Assert.Contains("tous les 3 ans", violence.Fr.Answer);
        Assert.Contains("ne sont pas encore en vigueur", violence.Fr.Answer);
        Assert.Contains("not in force yet", violence.En.Answer);
        Assert.Contains("à titre de suggestion", violence.Fr.Steps[4]);
        Assert.Contains("as a suggestion", violence.En.Steps[4]);
        Assert.Contains(violence.Fr.Notes!, n => n.Contains("CNESST") && n.Contains("19 décembre 2026"));
        Assert.Contains(violence.En.Notes!, n => n.Contains("CNESST") && n.Contains("December 19, 2026"));
        Assert.All(violence.Sources, s => Assert.Matches(@"^https://www\.(cnesst|publicationsduquebec)\.gouv\.qc\.ca/", s.Url));
        Assert.Contains(violence.Sources, s => s.Url.EndsWith("2026A/108144.pdf") && s.UrlFr!.EndsWith("2026F/88106.pdf"));
        Assert.Null(Library.Find(violence.Slug, "ON"));
        Assert.Null(Library.Find(violence.SlugFr, "ON"));
        Assert.Contains(violence, RelatedLinks.ForGuide(Library, "QC", [], Library.Find("quebec-harassment-policy")!).Guides);

        // French typography and search snippet length.
        foreach (var guide in new[] { accessibility, violence })
        {
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(fr, line => Assert.DoesNotContain(" ?", line));
            Assert.All(fr, line => Assert.DoesNotContain("« ", line));
            Assert.All(fr, line => Assert.DoesNotContain(" »", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_pay_deduction_layoff_worker_status_washroom_and_first_aid_guides_state_their_own_province_rules()
    {
        // Weekly guides batch 8 (2026-12-19): the limits people get wrong, each on its own province's site.
        var ontarioPay = Library.Find("uniformes-bris-et-retenues-sur-la-paie-ontario", "ON")!;
        Assert.Contains("specific amount or a formula", ontarioPay.En.Answer);
        Assert.Contains("faulty work", ontarioPay.En.Answer);
        Assert.Contains("anyone else had access", ontarioPay.En.Answer);
        var quebecPay = Library.Find("uniforme-equipement-et-retenues-sur-la-paie-quebec", "QC")!;
        Assert.Contains("consentement écrit", quebecPay.Fr.Answer);
        Assert.Contains("en tout temps", quebecPay.Fr.Answer);
        Assert.Contains(quebecPay.Fr.Steps, s => s.Contains("article 50.1"));

        var ontarioLayoff = Library.Find("ontario-temporary-layoff", "ON")!;
        Assert.Contains("13 weeks in any period of 20", ontarioLayoff.En.Answer);
        Assert.Contains("under 35 weeks in any 52", ontarioLayoff.En.Answer);
        Assert.Contains("constructive dismissal", ontarioLayoff.En.Answer);
        Assert.Equal(["/Tools/TerminationPay"], ontarioLayoff.RelatedTools.Select(t => t.Page));
        var quebecLayoff = Library.Find("mise-a-pied-temporaire-preavis-quebec", "QC")!;
        Assert.Contains("6 mois ou plus", quebecLayoff.Fr.Answer);
        Assert.Contains("est nul", quebecLayoff.Fr.Answer);
        Assert.Equal(["/Tools/QuebecTerminationNotice"], quebecLayoff.RelatedTools.Select(t => t.Page));

        var status = Library.Find("travail-autonome-ou-personnel-cnesst-quebec", "QC")!;
        Assert.Contains("ligne 2", status.Fr.Answer);
        Assert.Contains(status.Fr.Steps, s => s.Contains("420 heures"));
        Assert.Contains(status.Fr.Steps, s => s.Contains("15 mars"));

        var washroom = Library.Find("ontario-washroom-cleaning-records", "ON")!;
        Assert.Contains("two most recent cleanings", washroom.En.Answer);
        Assert.Contains(washroom.En.Notes!, n => n.Contains("July 1, 2025"));
        var firstAid = Library.Find("ontario-first-aid-requirements", "ON")!;
        Assert.Contains("Basic First Aid", firstAid.En.Answer);
        Assert.Contains("Intermediate", firstAid.En.Answer);
        Assert.Equal(("/Obligations/Detail", "first-aid"), (firstAid.Next.Page, firstAid.Next.Slug));

        foreach (var guide in new[] { ontarioPay, ontarioLayoff, washroom, firstAid })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(ontario|wsib|canada)\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "QC"));
            Assert.DoesNotContain("CNESST", guide.En.Answer + guide.Fr.Answer + string.Concat(guide.En.Steps));
        }
        foreach (var guide in new[] { quebecPay, quebecLayoff, status })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.(cnesst|legisquebec)\.gouv\.qc\.ca/|^https://www\.canada\.ca/", s.Url));
            Assert.Null(Library.Find(guide.Slug, "ON"));
            Assert.DoesNotContain("Ontario", guide.En.Answer + guide.Fr.Answer + string.Concat(guide.Fr.Steps));
        }
        foreach (var guide in new[] { ontarioPay, ontarioLayoff, washroom, firstAid, quebecPay, quebecLayoff, status })
        {
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(fr, line => Assert.DoesNotContain(" ?", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_statement_of_wages_guide_gives_the_date_the_lines_and_the_penalty()
    {
        // Batch 9 (2026-12-19), read on cnesst.gouv.qc.ca the same day.
        var wages = Library.Find("declaration-des-salaires-cnesst-quebec", "QC")!;
        Assert.Contains("avant le 15 mars", wages.Fr.Answer);
        Assert.Contains("even if it paid no wages", wages.En.Answer);
        Assert.Contains(wages.En.Who, w => w.Contains("45 days"));
        Assert.Contains(wages.En.Steps, s => s.Contains("$103,000 for 2026"));
        Assert.Contains(wages.En.Notes!, n => n.Contains("lower of $25 a day or 5%"));
        Assert.Null(Library.Find(wages.Slug, "ON"));
        Assert.All(new[] { wages.En.Description, wages.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        Assert.All(wages.Fr.Who.Concat(wages.Fr.Steps).Concat(wages.Fr.Notes!).Append(wages.Fr.Title).Append(wages.Fr.Answer), line => Assert.DoesNotContain(" :", line));
    }

    [Fact]
    public void The_handbook_guide_separates_what_is_mandatory_from_the_handbook_itself()
    {
        var handbook = Library.Find("manuel-du-personnel-quebec", "QC")!;
        Assert.StartsWith("None of the laws and CNESST pages we read require", handbook.En.Answer);
        Assert.Contains("article 81.19", handbook.Fr.Answer);
        Assert.Contains("article 3.2", handbook.Fr.Answer);
        Assert.Contains(handbook.Fr.Steps, s => s.Contains("en français") && s.Contains("article 41"));
        Assert.Contains(handbook.Fr.Steps, s => s.Contains("est nulle"));
        Assert.Null(Library.Find(handbook.Slug, "ON"));
        Assert.All(new[] { handbook.En.Description, handbook.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
    }

    [Fact]
    public void The_payroll_deductions_guide_gives_the_2027_rates_and_the_official_calculators()
    {
        var guide = Library.Find("retenues-a-la-source-paie-quebec", "QC")!;
        Assert.Contains(guide.En.Steps, s => s.Contains("6.30%") && s.Contains("$76,700") && s.Contains("0.430%"));
        Assert.Contains(guide.En.Steps, s => s.Contains("1.29%") && s.Contains("$913.32"));
        Assert.Contains(guide.Fr.Steps, s => s.Contains("WebRAS"));
        Assert.Contains(guide.Fr.Notes!, n => n.Contains("article 49"));
        Assert.Contains(guide.Fr.Notes!, n => n.Contains("pas un conseil fiscal"));
        Assert.Null(Library.Find(guide.Slug, "ON"));
        Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
    }

    [Fact]
    public void The_wage_statement_and_reprisal_guides_cite_the_ESA_and_the_OHSA()
    {
        // Batch 10 (2026-12-20), read on e-Laws (ESA, OHSA) and ontario.ca the same day.
        var wages = Library.Find("releve-de-salaire-ontario", "ON")!;
        Assert.Equal("ontario-wage-statement", wages.Slug);
        Assert.Equal("pay", wages.Group);
        Assert.Contains("amount and purpose of each deduction", wages.En.Answer);
        Assert.Contains("make a paper copy", wages.En.Answer);
        Assert.Contains("section 12.1", wages.En.Answer);
        Assert.Contains(wages.En.Steps, s => s.Contains("subsection 11(5)") && s.Contains("7 days"));
        Assert.Contains(wages.En.Steps, s => s.Contains("5 years") && s.Contains("section 16"));
        Assert.Equal(["/Tools/VacationPay"], wages.RelatedTools.Select(t => t.Page));

        var reprisals = Library.Find("represailles-ontario", "ON")!;
        Assert.Equal("ontario-reprisals", reprisals.Slug);
        Assert.Equal("situations", reprisals.Group);
        Assert.Contains("Section 74", reprisals.En.Answer);
        Assert.Contains("Section 50 of the Occupational Health and Safety Act", reprisals.En.Answer);
        Assert.Contains("up to the employer to prove", reprisals.En.Answer);
        Assert.Contains(reprisals.En.Steps, s => s.Contains("within 2 years") && s.Contains("section 104"));
        Assert.Contains(reprisals.En.Steps, s => s.Contains("Ontario Labour Relations Board"));

        foreach (var guide in new[] { wages, reprisals })
        {
            Assert.All(guide.Sources, s => Assert.Matches(@"^https://www\.ontario\.ca/", s.Url));
            Assert.All(guide.Sources, s => Assert.StartsWith("https://www.ontario.ca/fr/", s.UrlFr));
            Assert.Null(Library.Find(guide.Slug, "QC"));
            Assert.DoesNotContain("CNESST", guide.En.Answer + guide.Fr.Answer + string.Concat(guide.En.Steps));
            var fr = new[] { guide.Fr.Title, guide.Fr.Description, guide.Fr.Answer, guide.Fr.NextText }.Concat(guide.Fr.Who).Concat(guide.Fr.Steps).Concat(guide.Fr.Notes ?? []);
            Assert.All(fr, line => Assert.DoesNotContain(" :", line));
            Assert.All(fr, line => Assert.DoesNotContain(" ;", line));
            Assert.All(new[] { guide.En.Description, guide.Fr.Description }, d => Assert.InRange(d.Length, 120, 155));
        }
    }

    [Fact]
    public void The_app_container_gives_the_full_library()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection()
            .AddCompliceCore(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        using var provider = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);
        Assert.Equal(78, Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<GuideLibrary>(provider).All.Count);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}

/// <summary>Guides against the rules of their province in the database.</summary>
public class GuideRuleTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    [Fact]
    public async Task Every_rule_a_guide_names_exists_in_its_province()
    {
        foreach (var guide in new GuideLibrary().All)
        {
            var rules = (await new ObligationData(Connections).PublicListAsync(guide.Jurisdiction)).ToDictionary(o => o.ObligationCode, o => o.Slug);
            Assert.All(guide.Obligations, code => Assert.True(rules.ContainsKey(code), $"{guide.Slug}: unknown rule {code}"));
            if (guide.Next.Slug is { } slug) Assert.Contains(slug, rules.Values);
        }
    }

    [Fact]
    public async Task Every_quiz_answer_a_guide_names_is_a_question_and_option_of_its_province()
    {
        var guides = new GuideLibrary().All.Where(g => g.QuizAnswer is not null).ToList();
        Assert.NotEmpty(guides);
        foreach (var guide in guides)
        {
            var questions = await new BusinessData(Connections).ListQuestionsAsync(guide.Jurisdiction);
            var answer = guide.QuizAnswer!;
            Assert.True(questions.Any(q => q.QuestionCode == answer.Question && q.Options.Any(o => o.OptionCode == answer.Option)),
                $"{guide.Slug}: unknown quiz answer {answer.Question}={answer.Option}");
        }
    }
}
