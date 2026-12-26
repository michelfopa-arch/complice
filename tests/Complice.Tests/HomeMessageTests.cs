using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Billing;
using Complice.Core.Pricing;

namespace Complice.Tests;

/// <summary>
/// Roadmap #91: the home page says what the owner gets, the starting price and the no-card trial; every "Try free"
/// button lands on a sign-in page headed as the start of the trial; the Ontario pricing page names the free CCOHS
/// portal as its official pages describe it. No compliance promise, no setup time, each province its own content.
/// </summary>
public partial class HomeMessageTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string WebFile(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static string Shown(Dictionary<string, string> texts, string key, string jurisdiction) =>
        jurisdiction == "QC" && texts.TryGetValue(key + "__QC", out var quebec) ? quebec : texts[key];

    private static readonly string[] HomeKeys = ["HomeHeadline", "HomeLead", "HomeGetSign", "HomeGetPack", "HomeGetDates", "HomeOffer"];
    private static readonly string[] PortalKeys =
        ["PrPortalTitle", "PrPortalText", "PrPortalSourceCcohs", "PrPortalSourceWsib", "PrPortalAngleQuestion", "PrPortalAngle", "PrPortalOwnPolicyLink"];

    // No compliance promise, no measured-time claim we cannot back, no AI claim (docs/marketing), and since roadmap #94
    // neither the old binder names, the old tagline nor the promise to follow every change of the law.
    [GeneratedRegex(@"\b(compliant|compliance|conforme|conformité|100 ?%|guarantee|garanti|required|obligatoires?|minutes?|AI|IA|intelligence|compliance binder|inspection binder|cahier de conformité|cahier d.inspection|sidekick|complice en conformité|(updated|up to date) when the law changes|(mis )?à jour quand la loi change)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();

    // Roadmap #94 (legal checker 2026-12-15): words retired everywhere a user can read them.
    [GeneratedRegex(@"(compliance binder|inspection binder|cahier de conformité|cahier d.inspection|sidekick|complice en conformité|(updated|up to date) when the law changes|(mis )?à jour quand la loi change)", RegexOptions.IgnoreCase)]
    private static partial Regex Retired();

    [Fact]
    public void The_home_page_shows_the_new_message_with_the_price_and_trial_from_the_code()
    {
        var page = WebFile("Pages", "Index.cshtml");
        foreach (var key in HomeKeys) Assert.Contains($"T[\"{key}\"", page);
        Assert.Contains("T[\"HomeOffer\", T[\"PriceEssentials\"], Complice.Core.Billing.PlanInfo.TrialDays]", page);
        Assert.DoesNotContain("Tagline", page);
        // The quiz stays the main button, the trial link goes to the trial mode of the sign-in page.
        Assert.Contains("asp-page=\"/Tools/WhichRules\"", page);
        Assert.Contains("asp-page=\"/Account/SignIn\" asp-route-culture=\"@culture\" asp-route-trial=\"true\">@T[\"TrialLink\"]", page);
    }

    [Theory]
    [InlineData("SharedResource.resx", "$29/month", "no credit card")]
    [InlineData("SharedResource.fr.resx", "29 $/mois", "sans carte de crédit")]
    public void The_home_texts_say_what_you_get_in_each_province_and_promise_nothing_more(string file, string price, string noCard)
    {
        var texts = Texts(file);
        Assert.Equal(price, texts["PriceEssentials"].Replace(' ', ' '));
        Assert.Contains("{0}", texts["HomeOffer"]);
        Assert.Contains("{1}", texts["HomeOffer"]);
        Assert.Contains(noCard, texts["HomeOffer"]);
        Assert.Equal(14, PlanInfo.TrialDays);
        foreach (var jurisdiction in new[] { "ON", "QC" })
        {
            foreach (var key in HomeKeys)
            {
                var text = Shown(texts, key, jurisdiction);
                Assert.DoesNotMatch(Forbidden(), text);
                if (jurisdiction == "QC") Assert.DoesNotContain("Ontario", text);
                else
                {
                    Assert.DoesNotContain("Québec", text);
                    Assert.DoesNotContain("Loi 25", text);
                    Assert.DoesNotContain("Law 25", text);
                }
            }
        }
        // Roadmap #111: the three benefits are the same in both provinces (legal checks 2026-12-17, benefit 3).
        foreach (var key in new[] { "HomeHeadline", "HomeLead", "HomeGetSign", "HomeGetPack", "HomeGetDates" }) Assert.False(texts.ContainsKey(key + "__QC"), key);
    }

    [Fact]
    public void The_retired_binder_names_tagline_and_law_promise_never_come_back()
    {
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var texts = Texts(file);
            foreach (var (key, text) in texts) Assert.False(Retired().IsMatch(text), $"{file} {key}: {text}");
            Assert.False(texts.ContainsKey("Tagline__QC"));
            Assert.DoesNotMatch(Forbidden(), texts["HomePromise"]);
            Assert.DoesNotMatch(Forbidden(), texts["PlanFeaturePolicies"]);
        }
        Assert.Equal("Cahier de preuves", Texts("SharedResource.fr.resx")["BinderTitle"]);   // the PDF title
        Assert.Equal("Proof binder", Texts("SharedResource.resx")["BinderTitle"]);
        var pages = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories);
        foreach (var page in pages) Assert.False(Retired().IsMatch(File.ReadAllText(page)), $"{Path.GetFileName(page)} uses retired wording");
    }

    [Fact]
    public void Every_try_free_button_opens_the_trial_mode_of_the_sign_in_page()
    {
        var pages = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories);
        var trialButtons = 0;
        foreach (var path in pages)
        {
            foreach (Match link in Regex.Matches(File.ReadAllText(path), "<a [^>]*asp-page=\"/Account/SignIn\"[^>]*>@T\\[\"(TrialLink|PrStart|JobCheckCtaButton)\"", RegexOptions.Singleline))
            {
                trialButtons++;
                Assert.True(link.Value.Contains("asp-route-trial=\"true\""), $"{Path.GetFileName(path)}: a trial button does not open the trial page");
            }
        }
        Assert.True(trialButtons >= 5, $"only {trialButtons} trial buttons found");

        var signIn = WebFile("Pages", "Account", "SignIn.cshtml");
        Assert.Contains("@if (Model.Trial)", signIn);
        Assert.Contains("T[\"SignInTrialTitle\", trialDays]", signIn);
        Assert.Contains("T[\"SignInTrialIntro\"]", signIn);
        Assert.Contains("<input type=\"hidden\" asp-for=\"Trial\" />", signIn);
        Assert.Contains("[BindProperty(SupportsGet = true)] public bool Trial", WebFile("Pages", "Account", "SignIn.cshtml.cs"));
    }

    [Theory]
    [InlineData("SharedResource.resx", "free", "credit card", "6-digit")]
    [InlineData("SharedResource.fr.resx", "gratuit", "carte de crédit", "6 chiffres")]
    public void The_trial_page_says_trial_days_and_no_card(string file, string free, string card, string code)
    {
        var texts = Texts(file);
        Assert.Contains(free, texts["SignInTrialTitle"]);
        Assert.Contains("{0}", texts["SignInTrialTitle"]);
        Assert.Contains(card, texts["SignInTrialLead"]);
        Assert.Contains(code, texts["SignInTrialIntro"]);
        foreach (var key in new[] { "SignInTrialTitle", "SignInTrialLead", "SignInTrialIntro" }) Assert.DoesNotMatch(Forbidden(), texts[key]);
    }

    [Fact]
    public void The_ccohs_portal_shows_on_the_ontario_pricing_page_only_with_its_official_sources()
    {
        var pricing = WebFile("Pages", "Pricing.cshtml");
        Assert.Matches(new Regex("@if \\(jurisdiction == \"ON\"\\)\\s*\\{[^}]*<partial name=\"_PricingPortalOn\" />", RegexOptions.Singleline), pricing);
        var partial = WebFile("Pages", "_PricingPortalOn.cshtml");
        foreach (var key in PortalKeys.Where(k => !k.StartsWith("PrPortalSource"))) Assert.Contains($"T[\"{key}\"", partial);
        Assert.Contains("ToolComparison.OntarioPortalSources", partial);
        Assert.Contains("ToolComparison.OntarioPortalCheckedOn", partial);
        Assert.Contains("UserGuide.PathFor(ownPolicyGuide, culture)", partial);   // the "your own policy" help page

        Assert.Equal(["https://www.ccohs.ca/products/business-portal", "https://www.wsib.ca/en/businesses/health-and-safety/sign-business-safety-portal"],
            ToolComparison.OntarioPortalSources.Select(s => s.Url));
        Assert.Equal(new DateOnly(2026, 12, 15), ToolComparison.OntarioPortalCheckedOn);
    }

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void The_portal_text_is_factual_ontario_only_and_dated(string file)
    {
        var texts = Texts(file);
        foreach (var key in PortalKeys.Concat(["CmpSignaturesGov"]))
        {
            var text = texts[key];
            Assert.DoesNotContain("Québec", text);
            Assert.DoesNotContain("CNESST", text);
            Assert.DoesNotMatch(Forbidden(), text);
        }
        Assert.Contains("{0}", texts["PrPortalText"]);   // the day the official pages were read
        Assert.Contains(file.Contains(".fr.") ? "CSPAAT" : "WSIB", texts["PrPortalText"]);
        Assert.Contains(file.Contains(".fr.") ? "gratuitement" : "for free", texts["PrPortalText"]);
        // The Québec site keeps its own wording of the government column, without the Ontario portal.
        Assert.DoesNotContain("CCOHS", texts["CmpSignaturesGov__QC"]);
        Assert.DoesNotContain("CCHST", texts["CmpSignaturesGov__QC"]);
    }
    // Roadmap #111 (legal checks 2026-12-17, point 6): "proof" is never "proof of compliance", "legal proof" or "valid proof".
    [GeneratedRegex(@"(preuves? de conformité|preuves? (légale|valide)s?|proofs? of compliance|(legal|valid) proofs?|proofs? (is|are) (legal|valid))", RegexOptions.IgnoreCase)]
    private static partial Regex ProofClaim();

    [Fact]
    public void No_text_calls_our_proof_proof_of_compliance_or_legal_proof()
    {
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
            foreach (var (key, text) in Texts(file))
                Assert.False(ProofClaim().IsMatch(text.Replace('\u00a0', ' ')), $"{file} {key}: {text}");
        var pages = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories);
        foreach (var page in pages) Assert.False(ProofClaim().IsMatch(File.ReadAllText(page)), $"{Path.GetFileName(page)} calls the proof legal or of compliance");
    }

    [Theory]
    [InlineData("SharedResource.resx", "The proof that keeps up with your team", "Keep track of your HR obligations", "Keep track of the HR rules that may apply to your business", "then the follow-up, month after month", "subcontractor documents with an expiry date are reminded before they expire")]
    [InlineData("SharedResource.fr.resx", "La preuve qui avance avec votre équipe", "Gardez le fil de vos obligations RH", "Gardez le fil des règles RH qui peuvent s'appliquer à votre entreprise", "puis le suivi, mois après mois", "les documents de vos sous-traitants qui ont une date d'expiration vous sont rappelés avant d'expirer")]
    public void The_home_page_says_the_proof_that_keeps_up_with_the_team(string file, string headline, string keepTrack, string leadKeepTrack, string followUp, string dates)
    {
        var texts = Texts(file);
        Assert.Equal(headline, texts["HomeHeadline"]);
        Assert.Contains(followUp, texts["HomeLead"]);
        // Legal review 2026-12-22 (B): the lead says "rules that may apply", never "your obligations" as a fact.
        Assert.Contains(leadKeepTrack, texts["HomeLead"]);
        Assert.DoesNotContain("filled in from your answers", texts["HomeLead"]);
        Assert.DoesNotContain("remplies à partir de vos réponses", texts["HomeLead"]);
        Assert.Contains(dates, texts["HomeGetDates"]);
        foreach (var jurisdiction in new[] { "ON", "QC" })
        {
            Assert.Contains(keepTrack.Replace("Keep", "keep").Replace("Gardez", "gardez"), Shown(texts, "HomeTitle", jurisdiction).Replace('\u00a0', ' '));
            Assert.StartsWith(keepTrack, Shown(texts, "HomeDescription", jurisdiction));
        }
        // Never "everything that comes after" (a claim of completeness) nor "keep up with" (read as meeting the obligations).
        foreach (var (key, text) in texts.Where(t => t.Key.StartsWith("Home")))
        {
            Assert.DoesNotContain("everything that comes after", text);
            Assert.DoesNotContain("tout ce qui suit", text);
            Assert.DoesNotContain("Keep up with your HR", text);
        }
        // The not-a-law-firm notice stays in the hero, under the call to action.
        var page = WebFile("Pages", "Index.cshtml");
        Assert.True(page.IndexOf("id=\"home-not-law-firm\"") > page.IndexOf("T[\"HomeHeadline\"]"));
        Assert.True(page.IndexOf("id=\"home-not-law-firm\"") < page.IndexOf("</div>"));
    }

    [Theory]
    [InlineData("SharedResource.resx", "The templates are the start. The proof is every month.", "The rest is up to you: making it known to each person and keeping a record", "the free CNESST templates")]
    [InlineData("SharedResource.fr.resx", "Les modèles, c'est le début. La preuve, c'est tous les mois.", "La suite vous revient : le faire connaître à chaque personne et en garder la trace", "les modèles gratuits de la CNESST")]
    public void The_pricing_page_says_why_a_monthly_price_with_each_province_its_own_last_sentence(string file, string slogan, string rest, string cnesst)
    {
        var texts = Texts(file);
        string Plain(string key, string jurisdiction) => Shown(texts, key, jurisdiction).Replace('\u00a0', ' ');
        Assert.Equal(slogan, texts["PrSlogan"]);
        Assert.Contains(rest, Plain("PrWhyOnce", "ON"));
        // The signature is our tool, not a duty the text puts on the employer (legal checks 2026-12-17, point 1).
        Assert.DoesNotMatch(new Regex("getting each person to sign|faire signer chaque personne|refaire signer"), texts["PrWhyOnce"]);
        Assert.Contains("{0}", texts["PrWhyCovers"]);
        Assert.Contains(cnesst, Plain("PrWhyCovers", "QC"));
        Assert.DoesNotContain("CNESST", Plain("PrWhyCovers", "ON"));
        Assert.DoesNotMatch(new Regex("government|gouvernement|template|modèle", RegexOptions.IgnoreCase), Plain("PrWhyCovers", "ON"));
        foreach (var key in new[] { "PrSlogan", "PrWhyTitle", "PrWhyOnceLead", "PrWhyOnce", "PrWhyMonthlyLead", "PrWhyMonthly", "PrWhyCovers" })
            foreach (var jurisdiction in new[] { "ON", "QC" })
            {
                var text = Plain(key, jurisdiction);
                Assert.DoesNotMatch(Forbidden(), text);
                Assert.DoesNotContain(jurisdiction == "QC" ? "Ontario" : "Québec", text);
            }
        // No claim about what others do (point 11): the comparison is with a document bought once.
        foreach (var (key, text) in texts)
            Assert.DoesNotMatch(new Regex("Others give you the templates|d'autres vous les donnent", RegexOptions.IgnoreCase), text);

        var page = WebFile("Pages", "Pricing.cshtml");
        Assert.Contains("T[\"PrWhyCovers\", T[\"PriceOnePolicy\"]]", page);
        Assert.True(page.IndexOf("id=\"why-monthly\"") > page.IndexOf("id=\"not-law-firm\""));   // under the plans and the notice
    }
}
