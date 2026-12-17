using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Roadmap #78: the terms and the disclaimer, written without a lawyer (owner decision 2026-12-14). The notice where
/// people pay says "information and tools, not legal advice" and always shows; both languages keep the same sections.
/// </summary>
public class LegalTextsTests
{
    private static string WebFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Complice.Web");
    }

    private static string Value(string file, string key) =>
        (string)XDocument.Load(Path.Combine(WebFolder(), "Resources", file)).Root!.Elements("data")
            .Single(d => (string)d.Attribute("name")! == key).Element("value")!;

    private static string Page(params string[] path) => File.ReadAllText(Path.Combine([WebFolder(), "Pages", .. path]));

    [Fact]
    public void The_notice_no_longer_mentions_a_lawyer_and_always_shows()
    {
        Assert.Equal("Complice gives information and tools, not legal advice. Read our terms before you buy.", Value("SharedResource.resx", "LegalDraft"));
        Assert.Equal("Complice donne de l'information et des outils, et non des conseils juridiques. Lisez nos conditions avant d'acheter.", Value("SharedResource.fr.resx", "LegalDraft"));
        foreach (var page in new[] { Page("Shared", "_LegalPending.cshtml"), Page("Legal", "_LegalHeader.cshtml") })
        {
            Assert.Contains("T[\"LegalDraft\"]", page);
            Assert.DoesNotContain("Reviewed", Regex.Replace(page, @"@\*.*?\*@", "", RegexOptions.Singleline));
        }
    }

    [Fact]
    public void New_acceptances_record_the_new_terms_version()
    {
        // The test project does not reference the web project: read the date from the source.
        Assert.Contains("Updated = new(2026, 12, 16);", File.ReadAllText(Path.Combine(WebFolder(), "Legal", "LegalInfo.cs")));
    }

    [Theory]
    [InlineData("Terms.cshtml", "_TermsFr", "_TermsEn")]
    [InlineData("Disclaimer.cshtml", "_DisclaimerFr", "_DisclaimerEn")]
    public void The_quebec_site_gives_the_terms_in_french_first(string page, string french, string english)
    {
        // Roadmap #94, Charter of the French language s. 55: on the Québec site the English page shows the French text
        // first; the English text stays one click away (a closed <details>), at the visitor's request.
        var text = Page("Legal", page);
        Assert.Contains("RequestJurisdiction.Get(ViewContext.HttpContext) == \"QC\" && culture != \"fr\"", text);
        var frenchAt = text.IndexOf($"<div lang=\"fr\"><partial name=\"{french}\"", StringComparison.Ordinal);
        var detailsAt = text.IndexOf("<details", StringComparison.Ordinal);
        var englishAt = text.IndexOf($"<partial name=\"{english}\"", StringComparison.Ordinal);
        Assert.True(frenchAt > 0 && frenchAt < detailsAt && detailsAt < englishAt, "the French text must come first, the English one inside <details>");
        Assert.DoesNotContain("<details open", text);
        Assert.Contains("T[\"LegalFrenchFirst\"]", text);
        Assert.Contains("prevails", Value("SharedResource.resx", "LegalFrenchFirst"));
        Assert.Contains("prévaut", Value("SharedResource.fr.resx", "LegalFrenchFirst"));
    }

    [Fact]
    public void The_dashboard_and_the_quiz_say_why_each_item_is_listed_with_its_source()
    {
        // Roadmap #94: one line per item, built from the rule's conditions and the matching answers (Reasons).
        Assert.Contains("<partial name=\"_ObligationWhy\" model=\"obligation\" />", Page("App", "Index.cshtml"));
        Assert.Contains("<partial name=\"_ObligationWhy\" model=\"obligation\" />", Page("Tools", "_WhichRulesResult.cshtml"));
        var why = Page("Shared", "_ObligationWhy.cshtml");
        Assert.Contains("Model.Reasons.Select(r => T[\"ObligationWhyAnswer\", r.Option(culture), r.Question(culture)]", why);
        Assert.Contains("T[\"ObligationWhyEveryEmployer\"]", why);
        Assert.Contains("source.Url(culture)", why);
        Assert.Contains("may apply", Value("SharedResource.resx", "ObligationWhyEveryEmployer__QC"));
        Assert.Contains("peut s'appliquer", Value("SharedResource.fr.resx", "ObligationWhyEveryEmployer__QC"));
        Assert.Equal("May apply, based on your answers", Value("SharedResource.resx", "PolicyRequired"));
        Assert.Contains("You decide", Value("SharedResource.resx", "ObligationsIntro"));
    }

    [Fact]
    public void The_quebec_acknowledgement_before_paying_is_in_french_first_and_links_to_the_french_terms()
    {
        var box = Page("Shared", "_PurchaseTerms.cshtml");
        Assert.Contains("RequestJurisdiction.Get(Context) == \"QC\" && culture != \"fr\"", box);
        Assert.Contains("Cultures.ToCultureInfo(\"fr\")", box);
        var french = box.IndexOf("<span lang=\"fr\" data-french-first>@frenchText <a asp-page=\"/Legal/Terms\" asp-route-culture=\"fr\"", StringComparison.Ordinal);
        var english = box.IndexOf("@T[\"PurchaseTermsFrenchFirst\"] @T[\"PurchaseTermsText\"]", StringComparison.Ordinal);
        Assert.True(french > 0 && french < english, "the French acknowledgement must come before the English one");
    }

    [Theory]
    [InlineData("_TermsEn.cshtml", "_TermsFr.cshtml")]
    [InlineData("_DisclaimerEn.cshtml", "_DisclaimerFr.cshtml")]
    public void Both_languages_have_the_same_sections(string en, string fr)
    {
        static string[] Headings(string text) => Regex.Matches(text, @"<h[23][^>]*>(\d+(\.\d)?)\.?").Select(m => m.Groups[1].Value).ToArray();
        static int Items(string text) => Regex.Matches(text, "<li>").Count;
        var english = Page("Legal", en);
        var french = Page("Legal", fr);
        Assert.Equal(Headings(english), Headings(french));
        Assert.Equal(Items(english), Items(french));
    }

    [Fact]
    public void The_terms_keep_the_clauses_that_protect_complice()
    {
        var en = Page("Legal", "_TermsEn.cshtml");
        var fr = Page("Legal", "_TermsFr.cshtml");

        // Other pages and docs link to these section numbers (Terms §4, §9 and the "liability" anchor).
        Assert.Contains("<h2 class=\"h5\">4. Plans, trial and payment</h2>", en);
        Assert.Contains("id=\"@(ViewData[\"SecondCopy\"] is true ? null : \"liability\")\">9. No guarantee, limitation of liability and indemnity", en);   // no second id when it follows the French text (#94)
        Assert.Contains("id=\"liability\">9. Aucune garantie, limitation de responsabilité et indemnisation", fr);

        foreach (var phrase in new[]
        {
            "not legal advice", "lawyer-client relationship", "No one at Complice acts as your lawyer",
            "Your business alone is responsible for its compliance", "“as is”", "make your business compliant",
            "to the extent permitted", "article 1474", "12 months before the claim", "punitive damages", "fines, penalties",
            "agrees to indemnify Complice", "Report a problem", "within a reasonable time", "part of your contract",
            "Severability", "Entire agreement", "Both versions have the same value",
        })
            Assert.Contains(phrase, en);

        foreach (var phrase in new[]
        {
            "non des conseils juridiques", "relation avocat-client", "seule responsable de sa conformité", "«\u00a0tels quels\u00a0»",
            "rendra votre entreprise conforme", "dans la mesure permise", "article 1474", "12 mois précédant la réclamation",
            "punitifs", "s'engage à indemniser Complice", "Signaler un problème", "délai raisonnable",
            "fait partie de votre contrat", "Divisibilité", "Intégralité de l'entente", "Les deux versions ont la même valeur",
        })
            Assert.Contains(phrase, fr, StringComparison.OrdinalIgnoreCase);
    }

    // Owner decision 2026-12-15: no lawyer in either province, ever. "No guarantee of compliance" is said in the terms,
    // before every purchase, on every template shown to the owner and in the footer of every page.

    [Fact]
    public void The_terms_say_complice_does_not_guarantee_compliance_and_the_owner_decides()
    {
        var en = Page("Legal", "_TermsEn.cshtml");
        var fr = Page("Legal", "_TermsFr.cshtml");
        Assert.Contains("<li><strong>No guarantee of compliance.</strong> Complice does not guarantee that your business complies with the law", en);
        Assert.Contains("The owner of your business reviews each document and result, and decides what to adopt and do.", en);
        Assert.Contains("Complice does not guarantee that your business complies with the law, that its content", en);
        Assert.Contains("<li><strong>Aucune garantie de conformité.</strong> Complice ne garantit pas que votre entreprise respecte la loi", fr);
        Assert.Contains("La personne propriétaire de votre entreprise examine chaque document et chaque résultat, et décide", fr);
        Assert.Contains("Complice ne garantit pas que votre entreprise respecte la loi, que son contenu", fr);
        // In section 2 (information and tools, not legal advice), before section 3.
        Assert.True(en.IndexOf("No guarantee of compliance.", StringComparison.Ordinal) < en.IndexOf("<h2 class=\"h5\">3.", StringComparison.Ordinal));
        Assert.True(fr.IndexOf("Aucune garantie de conformité.", StringComparison.Ordinal) < fr.IndexOf("<h2 class=\"h5\">3.", StringComparison.Ordinal));
    }

    [Fact]
    public void The_box_ticked_before_every_purchase_says_there_is_no_guarantee_of_compliance()
    {
        Assert.StartsWith("I understand that Complice gives information and tools, not legal advice, and does not guarantee that my business complies with the law.",
            Value("SharedResource.resx", "PurchaseTermsText"));
        Assert.StartsWith("Je comprends que Complice donne de l'information et des outils, et non des conseils juridiques, et ne garantit pas que mon entreprise respecte la loi.",
            Value("SharedResource.fr.resx", "PurchaseTermsText"));
        // Every purchase form uses the one box: subscriptions and buying once (Billing, Policies) and the accountant plan (Clients).
        foreach (var page in new[] { Page("App", "Billing.cshtml"), Page("App", "Policies.cshtml"), Page("App", "Clients.cshtml") })
            Assert.Contains("<partial name=\"_PurchaseTerms\"", page);
    }

    [Fact]
    public void Every_template_shown_to_the_owner_says_it_is_a_model_with_no_guarantee_next_to_its_sources()
    {
        Assert.Equal("Model to review and adapt to your business. Information, not legal advice; no guarantee of compliance.", Value("SharedResource.resx", "TemplateNotice"));
        Assert.Equal("Modèle à examiner et à adapter à votre entreprise. Information, et non un avis juridique; aucune garantie de conformité.", Value("SharedResource.fr.resx", "TemplateNotice"));
        var notice = Page("Shared", "_TemplateNotice.cshtml");
        Assert.Contains("T[\"TemplateNotice\"]", notice);
        Assert.Contains("T[\"PublicSourcesTitle\"]", notice);
        Assert.Contains(".Sources", notice);
        Assert.Contains("<partial name=\"_TemplateNotice\" model=\"template.ObligationCode\" />", Page("App", "Policy.cshtml"));
        Assert.Contains("<partial name=\"_TemplateNotice\" model=\"to.ObligationCode\" />", Page("App", "PolicyUpdate.cshtml"));
        var document = Page("App", "PolicyDocument.cshtml");
        Assert.Matches(@"@if \(!version\.IsOwn\)\s*\{\s*<partial name=""_TemplateNotice"" model=""version\.ObligationCode"" />", document);
        // Not in the text employees read and sign.
        Assert.DoesNotContain("_TemplateNotice", Page("Sign.cshtml"));
    }

    [Fact]
    public void The_footer_of_every_page_says_no_guarantee_of_compliance()
    {
        Assert.Equal("Information and tools, not legal advice. " + Value("SharedResource.resx", "NotLawFirm"), Value("SharedResource.resx", "Disclaimer"));
        Assert.Equal("Information et outils, et non des conseils juridiques. " + Value("SharedResource.fr.resx", "NotLawFirm"), Value("SharedResource.fr.resx", "Disclaimer"));
        var layout = Page("Shared", "_Layout.cshtml");
        var footer = layout[layout.IndexOf("<footer", StringComparison.Ordinal)..];
        Assert.Contains("@T[\"Disclaimer\"]", footer);
    }

    [Theory]
    [InlineData("SharedResource.resx", "not a law firm", "not reviewed by a lawyer", "No guarantee of compliance", "check with a lawyer")]
    [InlineData("SharedResource.fr.resx", "n'est pas un cabinet d'avocats", "ne sont pas révisés", "Aucune garantie de conformité", "vérifiez auprès d'une avocate ou d'un avocat")]
    public void The_home_and_pricing_pages_say_complice_is_not_a_law_firm(string file, string notFirm, string notReviewed, string noGuarantee, string checkLawyer)
    {
        // 2026-12-16 positioning (docs/marketing/positioning-hr-extension-2026-12-16.md): an extension of the HR of a
        // small business, said plainly next to what we sell: not a law firm, no lawyer review, no guarantee.
        var text = Value(file, "NotLawFirm");
        foreach (var part in new[] { notFirm, notReviewed, noGuarantee, checkLawyer }) Assert.Contains(part, text);
        Assert.Contains("@T[\"HomeNotLawFirm\"]", Page("Index.cshtml"));
        var pricing = Page("Pricing.cshtml");
        Assert.True(pricing.IndexOf("T[\"NotLawFirm\"]", StringComparison.Ordinal) < pricing.IndexOf("T[\"PrStart\"", StringComparison.Ordinal),
            "the notice is not next to the plans, before the trial button");
    }

    [Fact]
    public void No_text_promises_compliance()
    {
        // Information and tools: we may say "no guarantee", never "compliant" or "guaranteed" as a promise.
        var promise = new Regex(@"(?<!not |no |ne |pas |aucune )\b(guarantees?|guaranteed|garanti[et]?s?|100\s?%\s?(compliant|conforme))\b|\b(stay|be|keep you|make you|become) compliant\b|\b(restez|soyez|devenez) conformes?\b", RegexOptions.IgnoreCase);
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var found = XDocument.Load(Path.Combine(WebFolder(), "Resources", file)).Root!.Elements("data")
                .Where(d => promise.IsMatch((string)d.Element("value")!)).Select(d => (string)d.Attribute("name")!).ToList();
            Assert.True(found.Count == 0, $"{file}: {string.Join(", ", found)}");
        }
    }
}
