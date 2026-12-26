using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Binder;
using Complice.Core.Policies;
using UglyToad.PdfPig;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 3, UI review (docs/qa/quality-loop.md): the pilot page names the thank-you certificate as the
/// pilot terms do; nothing the business adopts, prints or gives names Complice (owner rule 2026-12-16); paper and error
/// messages read better; screen readers hear each quiz question and each policy box's hint and error; the subcontractor
/// page is shorter; the operator admin page fits a 360 px phone; and the owner's path to a first signature is 8 screens
/// and 7 clicks instead of 10 and 9. The browser path "Quality loop round 3: set-up opens the first policy, add and send
/// in one step" runs the path for real.
/// </summary>
public class QualityRound3Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));
    private static string Core(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Core", .. parts]));

    private static List<(string Name, string Value)> Entries(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .Select(d => ((string)d.Attribute("name")!, (string?)d.Element("value") ?? "")).ToList();

    private static readonly Dictionary<string, string> English = Entries("SharedResource.resx").ToDictionary(e => e.Name, e => e.Value);
    private static readonly Dictionary<string, string> French = Entries("SharedResource.fr.resx").ToDictionary(e => e.Name, e => e.Value);

    /// <summary>Must-do 1: the certificate as docs/marketing/pilot-terms.md says it, first under "At the end of the 4 weeks".</summary>
    [Fact]
    public void The_pilot_page_names_the_thank_you_certificate_as_the_terms_do()
    {
        var terms = File.ReadAllText(Path.Combine(Root(), "docs", "marketing", "pilot-terms.md"));
        Assert.Contains("**3 more months free**", terms);
        foreach (var words in new[] { "Thank-you certificate", "after our end-of-pilot call", "3 more months free", "every paid feature included",
                     "starting when the 4 weeks end", "No card, no commitment", "cannot be exchanged for money" })
            Assert.Contains(words, English["PilotCertificate"]);
        foreach (var words in new[] { "Certificat de remerciement", "Après notre appel de fin du programme pilote".ToLowerInvariant(), "3 mois de plus gratuits",
                     "toutes les fonctions payantes comprises", "à compter de la fin des 4 semaines", "Aucune carte, aucun engagement",
                     "il ne peut pas être échangé contre de l'argent" })
            Assert.Contains(words, French["PilotCertificate"]);
        Assert.Contains("Certificat de remerciement :", French["PilotCertificate"]);
        var page = Web("Pages", "Pilot.cshtml");
        var end = page[page.IndexOf("id=\"pilot-end\"", StringComparison.Ordinal)..page.IndexOf("</section>", page.IndexOf("id=\"pilot-end\"", StringComparison.Ordinal), StringComparison.Ordinal)];
        Assert.True(end.IndexOf("PilotCertificate", StringComparison.Ordinal) < end.IndexOf("PilotEnd1", StringComparison.Ordinal));
        // One key for both sites: the Québec page has no Ontario words and the reverse (no __QC variant needed).
        Assert.DoesNotContain("Ontario", English["PilotCertificate"]);
        Assert.DoesNotContain("Québec", English["PilotCertificate"]);
    }

    /// <summary>Owner rule 2026-12-16: what the business adopts, prints or gives never names Complice. The texts printed
    /// with a policy, a complaint form, an own policy and the binder; proof and certificate pages may still name it.</summary>
    [Fact]
    public void Printed_business_documents_do_not_name_Complice()
    {
        foreach (var key in new[] { "PolicyDisclaimer", "OwnPolicyDisclaimer", "ComplaintFormFooter", "BinderDisclaimer", "BinderSubIntro", "BinderContractsNote" })
        {
            Assert.DoesNotContain("Complice", English[key]);
            Assert.DoesNotContain("Complice", French[key]);
        }
        // The required notices stay: information, not legal advice; adopting is the business's decision.
        Assert.Contains("not legal advice", English["PolicyDisclaimer"]);
        Assert.Contains("pas un avis juridique", French["BinderDisclaimer"]);
        Assert.Contains("not legal advice", English["ComplaintFormFooter"]);
        Assert.DoesNotContain("complice-binder", Web("Pages", "App", "Binder.cshtml.cs"));
        // The adoption note ("Complice template v2026.3", stored by tenant.Policy_Adopt) prints as the version only.
        Assert.Contains("N'Complice template v' + @VersionLabel", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "Policy_Adopt.sql")));
        Assert.Equal("2026.3", AdoptionNote.TemplateVersion("Complice template v2026.3"));
        Assert.Null(AdoptionNote.TemplateVersion("Done by the owner"));
        Assert.Null(AdoptionNote.TemplateVersion(null));
        Assert.Contains("NoteText(t, latest.Note)", Web("Pages", "App", "Binder.cshtml.cs"));
        Assert.Contains("BinderModel.NoteText(T, entry.Note)", Web("Pages", "App", "Obligation.cshtml"));

        // A binder built with the app's own labels: no "Complice" anywhere on its pages.
        var labels = new BinderLabels
        {
            Title = French["BinderTitle"], PreparedOn = "Préparé le 16 décembre 2026", Intro = French["BinderTitle"], Disclaimer = French["BinderDisclaimer"],
            Obligations = French["BinderObligations"], ColObligation = "Obligation", ColStatus = "Statut", ColCompleted = "Fait le",
            ColNextReview = "Prochaine révision", ColNote = "Note", Policies = French["BinderPolicies"], NoPolicies = "Aucune.",
            Signatures = "Signatures", ColEmployee = "Membre du personnel", ColSigned = "Signature", NoEmployees = "Aucun.", Page = "Page", Of = "de",
            Subcontractors = French["SubTitle"], SubcontractorsIntro = French["BinderSubIntro"], ColDocument = "Document", ColObtained = "Date d'obtention",
            Contracts = French["BinderContracts"], ContractsNote = French["BinderContractsNote"],
        };
        var version = AdoptionNote.TemplateVersion("Complice template v2026.3")!;
        var pdf = BinderDocument.Generate(new BinderContent("Bistro Lumière inc.", "Québec", labels,
            [new("Politique sur le harcèlement", "Politique", "done", "Fait", "1 décembre 2026", "1 décembre 2027", French["TemplateVersionLabel"].Replace("{0}", version))],
            [new BinderPolicy("Politique sur le harcèlement", "Version 2026.3", TemplateRenderer.Render("## Objet\nTexte.", new Dictionary<string, string?>(), f => f), [])],
            Subcontractors: [new BinderSubcontractor("Toitures Gagnon", [new BinderSubcontractorRow("Attestation de la CNESST", true, "Valide", "1 décembre 2026", null)])],
            Contracts: [new BinderContract("Contrat de travail", "SHA-256 : abc", [new BinderContractRow("Jo Roy", "2 décembre 2026", "2 décembre 2026", true)])]));
        using var document = PdfDocument.Open(pdf);
        var text = string.Join(" ", document.GetPages().SelectMany(p => p.GetWords()).Select(w => w.Text));
        Assert.DoesNotContain("Complice", text);
        Assert.Contains("2026.3", text);   // the note column: "Version 2026.3 du modèle"
        Assert.Contains("modèle", text);
    }

    /// <summary>Must-do 2 (paper): nothing under 8 pt on the binder, the certificate or receipt, and the contract's
    /// certificate page (the initials' date in the original's margin stays small, it sits in the margin), in a darker grey.</summary>
    [Fact]
    public void Printed_pdfs_have_nothing_under_8_points()
    {
        foreach (var file in new[] { Core("Binder", "BinderDocument.cs"), Core("Proof", "ProofDocument.cs") })
        {
            Assert.Empty(Regex.Matches(file, @"FontSize\(([0-7](\.\d+)?f?)\)"));
            Assert.Contains("Muted = Colors.Grey.Darken2", file);
        }
        var copy = Core("Contracts", "SignedCopy.cs");
        Assert.Equal(["5.5f"], Regex.Matches(copy, @"FontSize\(([0-7](\.\d+)?f?)\)").Select(m => m.Groups[1].Value));
        Assert.Contains("Muted = Colors.Grey.Darken2", copy);
        // The text an employee signed, printed in the annex of their receipt, at the body size.
        Assert.Contains("lines.Item().PaddingBottom(3).Text(line).FontSize(10)", Core("Proof", "ProofDocument.cs"));
    }

    /// <summary>Must-do 2 (errors): each of these now says what to do next.</summary>
    [Fact]
    public void Error_messages_say_what_to_do_next()
    {
        var next = new Dictionary<string, (string En, string Fr)>
        {
            ["DateInFuture"] = ("Enter today's date", "Entrez la date"),
            ["CertificateTooLarge"] = ("Choose a smaller file", "Choisissez un fichier plus léger"),
            ["CaseNotFound"] = ("Open it again from the list", "Ouvrez-le de nouveau"),
            ["IncidentNotFound"] = ("Choose one from the list", "Choisissez-en un"),
            ["AccountCloseNameMismatch"] = ("exactly as shown, then try again", "exactement comme il est affiché"),
            ["PracticeRemoveNameMismatch"] = ("exactly as shown, then try again", "exactement comme il est affiché"),
            ["LogoTooLarge"] = ("Choose a smaller image", "Choisissez une image plus légère"),
            ["LogoWrongType"] = ("Choose a PNG or JPEG image", "Choisissez une image PNG ou JPEG"),
        };
        foreach (var (key, (en, fr)) in next)
        {
            Assert.Contains(en, English[key]);
            Assert.Contains(fr, French[key]);
        }
    }

    /// <summary>Must-do 2 (screen readers): each quiz question on the signing page is a group named by its prompt, with a
    /// wrong answer's explanation; each policy box reads its hint and error and says when it is wrong.</summary>
    [Fact]
    public void Screen_readers_hear_the_question_and_the_hint()
    {
        var sign = Web("Pages", "Sign.cshtml");
        Assert.Contains("role=\"radiogroup\" aria-labelledby=\"q-@question.QuestionCode-prompt\"", sign);
        Assert.Contains("id=\"q-@question.QuestionCode-prompt\"", sign);
        Assert.Contains("id=\"q-@question.QuestionCode-why\"", sign);
        var field = Web("Pages", "App", "_PolicyField.cshtml");
        Assert.Equal(2, Regex.Matches(field, Regex.Escape("aria-describedby=\"@(describedBy.Length > 0 ? describedBy : null)\" aria-invalid=\"@(errors.Count > 0 ? \"true\" : null)\"")).Count);
        Assert.Contains("id=\"@Id(shownKey)-hint\"", field);
        Assert.Contains("id=\"@Id(shownKey)-error\"", field);
    }

    /// <summary>Must-do 3: one subcontractor, shortly: the document form is open right after adding; the two "add" links
    /// look like buttons; "Add another document" shows only the chosen kind's note, and the name box only for "Other".</summary>
    [Fact]
    public void The_subcontractor_page_is_short_for_one_subcontractor()
    {
        var model = Web("Pages", "App", "Subcontractors.cshtml.cs");
        Assert.Contains("TempData[OpenKey] = FormKey(newId, first.Code);", model);
        Assert.Contains("OpenForm = TempData[OpenKey] as string;", model);
        var page = Web("Pages", "App", "Subcontractors.cshtml");
        Assert.Equal(2, Regex.Matches(page, "<summary class=\"btn btn-sm btn-outline-secondary\">").Count);
        Assert.Contains("data-kind-select aria-describedby=\"about-@addKey\"", page);
        Assert.Contains("<ul class=\"list-unstyled text-muted mt-1 mb-0\" id=\"about-@addKey\">", page);
        Assert.Contains("data-kind-label", page);
        // Every kind's note and official source stays in the page (shown without script).
        Assert.Contains("<li data-kind-about=\"@kind.Code\"", page);
        Assert.Contains("SubDocSource_{kind.Code}", page);
        var script = Web("wwwroot", "js", "page.js");
        Assert.Contains("[data-kind-select]", script);
        Assert.Contains("select.value !== \"other\"", script);
    }

    /// <summary>Must-do 4: a long unbroken value (an exception type, a path, an email) wraps inside its card.</summary>
    [Fact]
    public void The_admin_cards_wrap_long_values()
    {
        var admin = Web("Pages", "Admin", "Index.cshtml");
        Assert.Equal(5, Regex.Matches(admin, "<article class=\"border rounded p-3 mb-2 text-break").Count);
        Assert.DoesNotContain("<article class=\"border rounded p-3 mb-2 @", admin);
    }

    /// <summary>Must-do 5, change 1: a new business with all its staff in the province goes from the set-up questions to
    /// the "Start here" policy's form, which says the business is set up and links to the dashboard.</summary>
    [Fact]
    public void Set_up_opens_the_first_policy_form()
    {
        var business = Web("Pages", "App", "Business.cshtml.cs");
        Assert.Contains("if (!Client && answers.GetValueOrDefault(ProfileQuestionCodes.AllInProvince) == \"yes\")", business);
        Assert.Contains("return RedirectToPage(\"/App/Policies\", new { culture = Culture, start = true });", business);
        Assert.Contains("TempData[JustSetUpKey] = true;", business);
        Assert.Contains("JustSetUp = TempData[BusinessModel.JustSetUpKey] is true;", Web("Pages", "App", "Policy.cshtml.cs"));
        var policy = Web("Pages", "App", "Policy.cshtml");
        Assert.Contains("data-just-set-up>@T[\"PolicyJustSetUp\"] <a asp-page=\"/App/Index\"", policy);
        Assert.Contains("Première étape :", French["PolicyJustSetUp"]);
    }

    /// <summary>Must-do 5, change 2: on the adopted policy, "Add and send to sign" adds the first person and, with an
    /// email address, emails their link at once (the "Signatures by person" send, with its double-click guard).</summary>
    [Fact]
    public void Add_and_send_in_one_step()
    {
        var page = Web("Pages", "App", "PolicyDocument.cshtml");
        var form = page[page.IndexOf("data-quick-add", StringComparison.Ordinal)..page.IndexOf("</form>", page.IndexOf("data-quick-add", StringComparison.Ordinal), StringComparison.Ordinal)];
        Assert.Contains("<input type=\"hidden\" name=\"SendNow\" value=\"true\" />", form);
        Assert.Contains("name=\"ShownTicks\"", form);
        Assert.Contains("data-add-send", form);
        Assert.Contains("@if (Model.HasPaidFeatures)", form);
        var model = Web("Pages", "App", "Employees.cshtml.cs");
        Assert.Contains("if (SendNow && !string.IsNullOrWhiteSpace(Email)", model);
        Assert.Contains("SignaturesModel.EmailPeopleAsync(HttpContext, employees, business, outbox, signingRequests, new HashSet<int> { result.Value }", model);
        Assert.Contains("return RedirectToPage(\"/App/Signatures\", new { culture = Culture });", model);
        var signatures = Web("Pages", "App", "Signatures.cshtml.cs");
        Assert.Contains("EmailPeopleAsync(HttpContext, employees, business, outbox, signingRequests, chosen, kind, ShownTicks, cancellationToken)", signatures);
        Assert.Contains("skipEmailedAfterUtc: shownUtc", signatures);
        Assert.Equal("Add and send to sign", English["AddAndSendButton"]);
        Assert.Equal("Ajouter et envoyer pour signature", French["AddAndSendButton"]);
        Assert.Contains("[data-add-send]", Web("wwwroot", "js", "page.js"));
    }

    /// <summary>Owner report (Director decision, round 3): the business's name in the signed-in header, short and cut with
    /// an ellipsis; "Business profile" first in the Account menu (the phone menu is the same list); the profile page says
    /// so and saving goes back to the page it was opened from. An accountant's client keeps the client bar instead.</summary>
    [Fact]
    public void The_header_names_the_business_and_opens_its_profile()
    {
        var layout = Web("Pages", "Shared", "_Layout.cshtml");
        Assert.Contains("@inject Complice.Core.Tenants.BusinessData Businesses", layout);
        Assert.Contains("!employeeView && Complice.Web.Auth.UserClaims.ClientName(User) is null", layout);
        Assert.Contains("<span class=\"account-menu-business text-truncate\" data-header-business>@businessName</span>", layout);
        Assert.Contains("<span class=\"visually-hidden\">@T[\"NavAccountMenu\"]", layout);
        Assert.Contains("class=\"navbar-business d-xl-none d-print-none text-muted small text-truncate\"", layout);
        // First item of the Account menu, before the account itself.
        var menu = layout[layout.IndexOf("aria-labelledby=\"account-menu\"", StringComparison.Ordinal)..];
        Assert.True(menu.IndexOf("data-nav-business", StringComparison.Ordinal) < menu.IndexOf("NavAccount\"]", StringComparison.Ordinal));
        Assert.Contains("\"?returnUrl=\" + Uri.EscapeDataString(here)", layout);
        Assert.Contains("data-business-saved", layout);
        Assert.Matches(@"\.account-menu-business \{[^}]*max-width: 7rem", Web("wwwroot", "css", "site.css"));

        var model = Web("Pages", "App", "Business.cshtml.cs");
        Assert.Contains("[BindProperty(SupportsGet = true)] public string? ReturnUrl", model);
        Assert.Contains("if (Url.IsLocalUrl(ReturnUrl) && !ReturnUrl.Contains(\"/app/business\", StringComparison.OrdinalIgnoreCase)) return LocalRedirect(ReturnUrl);", model);
        Assert.Contains("<input type=\"hidden\" asp-for=\"ReturnUrl\" />", Web("Pages", "App", "Business.cshtml"));

        Assert.Equal("Business profile", English["NavBusinessProfile"]);
        Assert.Equal("Profil de l'entreprise", French["NavBusinessProfile"]);
        Assert.Equal("Business profile", English["BusinessEditTitle"]);
        Assert.Equal("Profil de l'entreprise", French["BusinessEditTitle"]);
    }

    /// <summary>Québec French in the texts changed this round, and the two files keep the same keys, once each.</summary>
    [Fact]
    public void The_changed_French_texts_keep_the_spaces()
    {
        foreach (var key in new[] { "PilotCertificate", "PolicyDisclaimer", "OwnPolicyDisclaimer", "ComplaintFormFooter", "BinderDisclaimer", "BinderSubIntro",
                     "BinderContractsNote", "DateInFuture", "CertificateTooLarge", "CaseNotFound", "IncidentNotFound", "AccountCloseNameMismatch",
                     "PracticeRemoveNameMismatch", "LogoTooLarge", "LogoWrongType", "AddAndSendButton", "PolicyJustSetUp", "PolicyJustSetUpDashboard" })
        {
            Assert.DoesNotContain(" :", French[key]);
            Assert.DoesNotContain(" ?", French[key]);
            Assert.DoesNotContain("·", French[key].Replace("{0} · ", ""));
        }
        var names = Entries("SharedResource.resx").Select(e => e.Name).ToList();
        var frNames = Entries("SharedResource.fr.resx").Select(e => e.Name).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(frNames.Count, frNames.Distinct().Count());
        Assert.Equal(names.Order(), frNames.Order());
    }
}
