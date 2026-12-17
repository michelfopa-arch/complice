using System.Globalization;
using System.Xml.Linq;
using Complice.Core.LawChanges;
using Complice.Core.Policies;
using Complice.Core.Text;

namespace Complice.Tests;

/// <summary>
/// Pre-pilot fixes C: the legal checker's verdicts of 2026-12-17 (docs/legal-review.md, "QA wording items") and two
/// leftovers of fixes B. Template versions 2026.4: no source note inside the policy text (m-03), the provenance on the
/// owner's screen and in the binder; the second person hint of the harassment policies, optional in Québec; the
/// accountant handover and manager invitations (m-10); the Ontario new-hire email (PP-15); page counts in contracts.
/// </summary>
public class PrePilotFixesCTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string LawChanges => Path.Combine(Root(), "src", "Complice.Database", "LawChanges");
    private static LawChange Version(string folder) => LawChange.Load(Path.Combine(LawChanges, folder));
    private static string WebFile(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static string Format(string format, string language, params object[] arguments) =>
        TextFormat.Format(format, arguments, new CultureInfo(language), new CultureInfo(language));

    private static readonly string[] NewVersions =
    [
        "2026-12-17-template-disconnect_policy-2026.4", "2026-12-17-template-harassment_policy-2026.4",
        "2026-12-17-template-monitoring_policy-2026.4", "2026-12-17-template-ohs_policy-2026.4",
        "2026-12-17-template-violence_policy-2026.4", "2026-12-17-template-qc-harassment_policy-2026.4",
        "2026-12-17-template-qc-prevention_action_plan-2026.4", "2026-12-17-template-qc-prevention_program-2026.4",
        "2026-12-17-template-qc-privacy_policy-2026.4",
    ];

    private static readonly Dictionary<string, string?> QuebecValues = new()
    {
        ["business_name"] = "Café Côté", ["report_to_name"] = "Sophie Tremblay", ["report_to_title"] = "Directrice",
        ["signed_by_name"] = "Sophie Tremblay", ["signed_by_title"] = "Directrice", ["adopted_on"] = "17 décembre 2026",
    };

    private static string Rendered(string body, IReadOnlyDictionary<string, string?> values) =>
        TemplateRenderer.ToPlainText(TemplateRenderer.Render(body, values, field => $"[{field}]"));

    /// <summary>m-03: the 2026.4 texts carry no source note; the Québec English keeps only its "unofficial translation"
    /// line; the provenance is on the owner's screen and in the binder.</summary>
    [Fact]
    public void New_versions_have_no_source_note_and_keep_the_unofficial_translation_line()
    {
        foreach (var folder in NewVersions)
        {
            var change = Version(folder);
            Assert.Equal("2026.4", change.VersionLabel);
            Assert.Empty(change.Validate());
            foreach (var body in new[] { change.BodyEn, change.BodyFr })
            {
                var text = Rendered(body, QuebecValues);
                foreach (var note in new[] { "Based on the structure", "Our text, written", "Texte fondé sur la structure", "Notre texte, rédigé", "no government model", "aucun modèle gouvernemental" })
                    Assert.DoesNotContain(note, text);
            }
            var secondLine = change.BodyEn.Split('\n')[1];
            if (change.Jurisdiction == "QC") Assert.Equal(LawChange.UnofficialEnglishLine, secondLine);
            else Assert.DoesNotContain("Unofficial", change.BodyEn);
            Assert.DoesNotContain("Traduction", change.BodyFr);
            Assert.NotNull(TemplateProvenance.For(change.Jurisdiction, change.Template!));
        }
    }

    /// <summary>m-03, optional reference line: only where the template already cites that section in its sources.</summary>
    [Theory]
    [InlineData("2026-12-17-template-disconnect_policy-2026.4", "Reference: Employment Standards Act, 2000, s. 21.1.2.", "Référence\u00A0: Loi de 2000 sur les normes d'emploi, art. 21.1.2.")]
    [InlineData("2026-12-17-template-monitoring_policy-2026.4", "Reference: Employment Standards Act, 2000, s. 41.1.1.", "Référence\u00A0: Loi de 2000 sur les normes d'emploi, art. 41.1.1.")]
    [InlineData("2026-12-17-template-qc-privacy_policy-2026.4", "Reference: Act respecting the protection of personal information in the private sector, ss. 3.1 and 3.2.", "Référence\u00A0: Loi sur la protection des renseignements personnels dans le secteur privé, art. 3.1 et 3.2.")]
    public void A_reference_to_the_section_cited_ends_the_text(string folder, string en, string fr)
    {
        var change = Version(folder);
        Assert.EndsWith(en, change.BodyEn);
        Assert.EndsWith(fr, change.BodyFr);
        var cited = TemplateProvenance.For(change.Jurisdiction, change.Template!)!.Sources[0];
        Assert.Contains(en["Reference: ".Length..^1], cited.TitleEn);
        Assert.Contains(fr["Référence\u00A0: ".Length..^1], cited.TitleFr);
    }

    [Fact]
    public void Templates_citing_no_section_have_no_reference_line()
    {
        foreach (var folder in NewVersions.Where(f => !f.Contains("disconnect") && !f.Contains("monitoring") && !f.Contains("privacy")))
        {
            Assert.DoesNotContain("Reference:", Version(folder).BodyEn);
            Assert.DoesNotContain("Référence", Version(folder).BodyFr);
        }
    }

    /// <summary>The screen line (b or c) and the binder note, in the checker's words, owner only.</summary>
    [Fact]
    public void The_provenance_is_said_on_the_owners_screen_and_in_the_binder()
    {
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");
        Assert.Equal("This template follows the structure of the official model", en["TemplateProvenanceModel"]);
        Assert.Equal("You can also use that model directly.", en["TemplateProvenanceModelUse"]);
        Assert.Equal("Ce modèle suit la structure du modèle officiel", fr["TemplateProvenanceModel"]);
        Assert.Equal("Vous pouvez aussi utiliser ce modèle directement.", fr["TemplateProvenanceModelUse"]);
        Assert.Equal("No government model existed when this template was written (December 17, 2026): it is written from the official sources below.",
            Format(en["TemplateProvenanceNoModel"], "en", "December 17, 2026"));
        Assert.Equal("Aucun modèle gouvernemental n'existait à la rédaction de ce modèle (17 décembre 2026)\u00A0: il est rédigé à partir des sources officielles ci-dessous.",
            Format(fr["TemplateProvenanceNoModel"], "fr", "17 décembre 2026"));

        var notice = WebFile("Pages", "Shared", "_TemplateNotice.cshtml");
        Assert.Contains("TemplateProvenance.For(jurisdiction, Model.TemplateCode)", notice);
        Assert.Contains("T[\"TemplateProvenanceNoModel\", Model.PublishedOn.ToLongText(culture)]", notice);
        Assert.Contains("d-print-none", notice);

        var harassment = TemplateProvenance.For("QC", "harassment_policy")!;
        Assert.Equal("Suit la structure du modèle officiel\u00A0: Modèle de politique de prévention et de prise en charge du harcèlement psychologique (DC1000-304-2), CNESST, https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement.",
            Format(fr["BinderProvenanceModel"], "fr", harassment.Listed("fr")));
        var disconnect = TemplateProvenance.For("ON", "disconnect_policy")!;
        Assert.Equal("Written from the official sources: Employment Standards Act, 2000, s. 21.1.2, https://www.ontario.ca/laws/statute/00e41; Your guide to the Employment Standards Act: Written policy on disconnecting from work, Government of Ontario, https://www.ontario.ca/document/your-guide-employment-standards-act-0/written-policy-disconnecting-from-work.",
            Format(en["BinderProvenanceSources"], "en", disconnect.Listed("en")));
        foreach (var text in new[] { en["BinderProvenanceModel"], en["BinderProvenanceSources"], fr["BinderProvenanceModel"], fr["BinderProvenanceSources"] })
        {
            Assert.DoesNotContain("Complice", text);
            Assert.DoesNotContain(" our ", $" {text} ");
            Assert.DoesNotContain(" notre ", $" {text} ");
        }
        Assert.Contains("SourceNote(t, profile.JurisdictionCode, version, culture)", WebFile("Pages", "App", "Binder.cshtml.cs"));
        Assert.Null(TemplateProvenance.For("ON", "own-12"));
    }

    /// <summary>Item 1: the second person's hint picks no one; Director decision: optional in Québec.</summary>
    [Fact]
    public void The_second_person_hint_picks_no_one_and_is_optional_in_Quebec()
    {
        var qc = Version("2026-12-17-template-qc-harassment_policy-2026.4").Fields.ToDictionary(f => f.Code);
        Assert.Equal("La personne qui reçoit les plaintes et les signalements si la première est visée. La CNESST recommande «\u00A0de désigner des personnes dont la crédibilité et l'indépendance sont établies à l'intérieur de l'entreprise\u00A0». Le choix vous revient.", qc["alternate_name"].HintFr);
        Assert.Equal("The person who receives complaints and reports if the first is involved. The CNESST recommends designating people whose credibility and independence are established within the business (our translation). The choice is yours.", qc["alternate_name"].HintEn);
        Assert.False(qc["alternate_name"].Required);
        Assert.False(qc["alternate_title"].Required);
        Assert.True(qc["report_to_name"].Required);
        Assert.True(qc["report_to_title"].Required);

        var on = Version("2026-12-17-template-harassment_policy-2026.4").Fields.ToDictionary(f => f.Code);
        Assert.Equal("The person to report to if the first is the alleged harasser. The choice is yours.", on["alternate_name"].HintEn);
        Assert.Equal("La personne à qui s'adresser si la première est mise en cause. Le choix vous revient.", on["alternate_name"].HintFr);
        Assert.True(on["alternate_name"].Required);
        foreach (var hint in new[] { qc["alternate_name"].HintEn, qc["alternate_name"].HintFr, on["alternate_name"].HintEn, on["alternate_name"].HintFr })
            Assert.DoesNotContain("compta", hint!.ToLowerInvariant().Replace("accountant", "compta"));
    }

    /// <summary>A one-person business leaves the second person empty: the text names no one and leaves no blank.</summary>
    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void The_Quebec_harassment_policy_reads_well_without_a_second_person(string culture)
    {
        var change = Version("2026-12-17-template-qc-harassment_policy-2026.4");
        var body = culture == "fr" ? change.BodyFr : change.BodyEn;
        var without = Rendered(body, QuebecValues);
        Assert.DoesNotContain("[alternate", without);
        Assert.DoesNotContain("??", without);
        Assert.DoesNotContain(culture == "fr" ? "n'est pas disponible" : "is not available", without);
        var blocks = TemplateRenderer.Render(body, QuebecValues, f => $"[{f}]");
        Assert.Single(blocks, b => SignatureLines.Pair().IsMatch(b.PlainText));
        Assert.Contains(culture == "fr" ? "sont reçus et pris en charge par Sophie Tremblay, Directrice." : "are received and handled by Sophie Tremblay, Directrice.", without);

        var with = new Dictionary<string, string?>(QuebecValues) { ["alternate_name"] = "Madeleine Ducharme", ["alternate_title"] = "Superviseure" };
        var both = Rendered(body, with);
        Assert.Contains(culture == "fr"
            ? "Si cette personne est visée par la situation ou n'est pas disponible, adressez-vous à Madeleine Ducharme, Superviseure."
            : "If that person is involved in the situation or is not available, contact Madeleine Ducharme, Superviseure.", both);
        Assert.Equal(2, TemplateRenderer.Render(body, with, f => $"[{f}]").Count(b => SignatureLines.Pair().IsMatch(b.PlainText)));
        Assert.DoesNotContain("??", both);
    }

    [Fact]
    public void An_optional_line_shows_only_when_one_of_its_blanks_has_an_answer()
    {
        const string body = "## Title\nFirst {{a}}.\n?? Then {{b}}, {{c}}.\n?? A line of a business's own text.";
        Assert.Equal("Title\nFirst 1.\n?? A line of a business's own text.\n",
            Rendered(body, new Dictionary<string, string?> { ["a"] = "1", ["b"] = " " }));
        Assert.Equal("Title\nFirst 1.\nThen 2, [c].\n?? A line of a business's own text.\n",
            Rendered(body, new Dictionary<string, string?> { ["a"] = "1", ["b"] = "2" }));
        // Both languages keep the same shape: the optional line is a paragraph in each.
        Assert.Empty(Version("2026-12-17-template-qc-harassment_policy-2026.4").Validate());
    }

    /// <summary>m-10: the accountant handover and the manager invitation, as worded by the checker.</summary>
    [Fact]
    public void Invitations_say_keep_track_of_HR_obligations_and_name_the_practice()
    {
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");
        foreach (var key in new[] { "InviteEmailIntroOwner", "InviteEmailIntroOwner__QC" })
        {
            Assert.Equal("{0}, your accountant, set up {1} on Complice, to keep track of your HR obligations. It is ready for you to take over.", en[key]);
            Assert.Equal("{0}, votre comptable, a créé {1} sur Complice, pour garder le fil de vos obligations RH. L'entreprise est prête pour vous.", fr[key]);
        }
        foreach (var key in new[] { "InviteEmailIntro", "InviteEmailIntro__QC" })
        {
            Assert.Equal("{0} invites you to keep track of {1}'s HR obligations on Complice.", en[key]);
            Assert.Equal("{0} vous invite à suivre les obligations RH de {1} sur Complice.", fr[key]);
        }
        foreach (var key in new[] { "AccDescription", "AccDescription__QC" })
        {
            Assert.EndsWith(" Help your client businesses keep track of their HR obligations.", en[key]);
            Assert.EndsWith(" Aidez vos entreprises clientes à garder le fil de leurs obligations RH.", fr[key]);
        }
        foreach (var text in en.Where(t => t.Key.StartsWith("InviteEmailIntro") || t.Key.StartsWith("AccDescription")).Select(t => t.Value))
            Assert.DoesNotContain("keep up with", text);
        foreach (var text in fr.Where(t => t.Key.StartsWith("InviteEmailIntro") || t.Key.StartsWith("AccDescription")).Select(t => t.Value))
            Assert.DoesNotContain("respecter les règles", text);

        var team = WebFile("Pages", "App", "Team.cshtml.cs");
        Assert.Contains("if (kind == InvitationKinds.Owner)", team);
        Assert.Contains("InvitationEmail.OwnerInviter((await practices.GetAsync(UserClaims.UserId(User), cancellationToken))?.Name, inviter)", team);
        var email = WebFile("Auth", "InvitationEmail.cs");
        Assert.Contains("string.IsNullOrWhiteSpace(practiceName) ? email : $\"{practiceName.Trim()} ({email})\"", email);
    }

    /// <summary>PP-15: the Ontario new-hire email makes no legal statement, as the Québec one.</summary>
    [Fact]
    public void The_new_hire_email_makes_no_legal_statement()
    {
        Assert.Equal("Welcome to {0}. Here is information for your first days and our policies to read and sign.", Texts("SharedResource.resx")["PackEmailIntro"]);
        Assert.Equal("Bienvenue chez {0}. Voici de l'information pour vos premiers jours et nos politiques à lire et à signer.", Texts("SharedResource.fr.resx")["PackEmailIntro"]);
    }

    /// <summary>Leftover of fixes B: "1 page" in contract emails, pages and certificates.</summary>
    [Fact]
    public void Contract_page_counts_take_the_singular_for_one_page()
    {
        foreach (var (file, language) in new[] { ("SharedResource.resx", "en"), ("SharedResource.fr.resx", "fr") })
        {
            var texts = Texts(file);
            Assert.Contains("(1 page)", Format(texts["ContractEmailIntro"], language, "Café", "Contrat", 1));
            Assert.Contains("(3 pages)", Format(texts["ContractEmailIntro"], language, "Café", "Contrat", 3));
            Assert.Contains("(1 page)", Format(texts["ContractEmailReminderIntro"], language, "Café", "Contrat", 1));
            Assert.StartsWith("1 page ·", Format(texts["ContractListFacts"], language, 1, "x"));
            Assert.StartsWith("1 page ·", Format(texts["ContractFileFacts"], language, 1, "x"));
            Assert.StartsWith("1 page,", Format(texts["ContractCertPagesValue"], language, 1));
            Assert.StartsWith("2 pages,", Format(texts["ContractCertPagesValue"], language, 2));
            Assert.DoesNotContain("1 pages", Format(texts["ContractCertInitialsValue"], language, 1, 1, "x"));
            Assert.DoesNotContain("1 pages", Format(texts["ContractPagesInitialled"], language, 1, 1));
        }
        Assert.Equal("1 page, suivie de ce certificat", Format(Texts("SharedResource.fr.resx")["ContractCertPagesValue"], "fr", 1));
    }
}
