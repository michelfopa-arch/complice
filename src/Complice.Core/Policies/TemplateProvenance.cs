namespace Complice.Core.Policies;

/// <summary>An official text a template follows or is written from: its title and link in each language.</summary>
public sealed record ProvenanceLink(string TitleEn, string TitleFr, string UrlEn, string UrlFr)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Url(string culture) => culture == "fr" ? UrlFr : UrlEn;
}

/// <summary>
/// Where a template's text comes from (roadmap #99, docs/legal/government-models-2026-12-16.md): the official model
/// whose structure it follows (option b), or, when no government model exists, the official sources it is written from
/// (option c). Legal review 2026-12-17 (m-03): shown to the owner on screen and in the binder notes, never inside the
/// policy text that staff sign or that is posted. Versions up to 2026.3 still carry it in their text (published, unchanged).
/// </summary>
public sealed record TemplateProvenance(ProvenanceLink? Model, IReadOnlyList<ProvenanceLink> Sources)
{
    public bool HasModel => Model is not null;

    /// <summary>For the binder's note: "title, address" of the model, or of each source separated by "; ".</summary>
    public string Listed(string culture) => Model is { } model
        ? $"{model.Title(culture)}, {model.Url(culture)}"
        : string.Join("; ", Sources.Select(s => $"{s.Title(culture)}, {s.Url(culture)}"));

    private const string Ministry = "Ministry of Labour, Immigration, Training and Skills Development, Government of Ontario";
    private const string Ministere = "ministère du Travail, de l'Immigration, de la Formation et du Développement des compétences, gouvernement de l'Ontario";
    private const string Esa = "https://www.ontario.ca/laws/statute/00e41";
    private const string EsaFr = "https://www.ontario.ca/fr/lois/loi/00e41";
    private static readonly ProvenanceLink Ohsa = new("Act respecting occupational health and safety", "Loi sur la santé et la sécurité du travail",
        "https://www.legisquebec.gouv.qc.ca/en/document/cs/S-2.1", "https://www.legisquebec.gouv.qc.ca/fr/document/lc/S-2.1");

    private static readonly Dictionary<string, TemplateProvenance> All = new()
    {
        ["QC/harassment_policy"] = new(new(
            "Modèle de politique de prévention et de prise en charge du harcèlement psychologique (DC1000-304-2, in French only), CNESST",
            "Modèle de politique de prévention et de prise en charge du harcèlement psychologique (DC1000-304-2), CNESST",
            "https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement",
            "https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement"), []),
        ["ON/harassment_policy"] = new(new(
            $"Code of practice to address workplace harassment, Schedule C (sample workplace harassment policy), {Ministry}",
            $"Code de pratique sur le harcèlement au travail, annexe C (exemple de politique concernant le harcèlement au travail), {Ministere}",
            "https://www.ontario.ca/page/code-practice-address-workplace-harassment",
            "https://www.ontario.ca/fr/page/code-de-pratique-sur-le-harcelement-au-travail"), []),
        ["ON/violence_policy"] = new(new(
            $"Understand the law on workplace violence and harassment, section 5 (sample workplace violence policy), {Ministry}",
            $"Comprendre la loi traitant de violence et de harcèlement au travail, section 5 (exemple de politique concernant la violence au travail), {Ministere}",
            "https://www.ontario.ca/page/understand-law-workplace-violence-and-harassment",
            "https://www.ontario.ca/fr/page/comprendre-la-loi-traitant-de-violence-et-de-harcelement-au-travail"), []),
        ["ON/ohs_policy"] = new(new(
            $"A Guide to the Occupational Health and Safety Act, Appendix A (sample health and safety policy), {Ministry}",
            $"Guide de la Loi sur la santé et la sécurité au travail, annexe A (exemple de politique en matière de santé et de sécurité), {Ministere}",
            "https://www.ontario.ca/document/guide-occupational-health-and-safety-act/appendices",
            "https://www.ontario.ca/fr/document/guide-de-la-loi-sur-la-sante-et-la-securite-au-travail/annexes"), []),
        ["ON/disconnect_policy"] = new(null, [
            new("Employment Standards Act, 2000, s. 21.1.2", "Loi de 2000 sur les normes d'emploi, art. 21.1.2", Esa, EsaFr),
            new("Your guide to the Employment Standards Act: Written policy on disconnecting from work, Government of Ontario",
                "Votre guide de la Loi sur les normes d'emploi\u00A0: politique écrite sur la déconnexion du travail, gouvernement de l'Ontario",
                "https://www.ontario.ca/document/your-guide-employment-standards-act-0/written-policy-disconnecting-from-work",
                "https://www.ontario.ca/fr/document/votre-guide-de-la-loi-sur-les-normes-demploi-0/politique-ecrite-deconnexion-travail"),
        ]),
        ["ON/monitoring_policy"] = new(null, [
            new("Employment Standards Act, 2000, s. 41.1.1", "Loi de 2000 sur les normes d'emploi, art. 41.1.1", Esa, EsaFr),
            new("Your guide to the Employment Standards Act: Written policy on electronic monitoring, Government of Ontario",
                "Votre guide de la Loi sur les normes d'emploi\u00A0: politique écrite sur la surveillance électronique, gouvernement de l'Ontario",
                "https://www.ontario.ca/document/your-guide-employment-standards-act-0/written-policy-electronic-monitoring-employees",
                "https://www.ontario.ca/fr/document/votre-guide-de-la-loi-sur-les-normes-demploi-0/politique-ecrite-sur-la-surveillance"),
        ]),
        ["QC/prevention_action_plan"] = new(null, [
            Ohsa,
            new("Contenu du plan d'action (in French only), CNESST", "Contenu du plan d'action, CNESST",
                "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-plan-action/contenu-plan-daction",
                "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-plan-action/contenu-plan-daction"),
        ]),
        ["QC/prevention_program"] = new(null, [
            Ohsa,
            new("Programme de prévention pour un établissement (in French only), CNESST", "Programme de prévention pour un établissement, CNESST",
                "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-programme-prevention/programme-prevention-etablissement",
                "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-programme-prevention/programme-prevention-etablissement"),
        ]),
        ["QC/privacy_policy"] = new(null, [
            new("Act respecting the protection of personal information in the private sector, ss. 3.1 and 3.2",
                "Loi sur la protection des renseignements personnels dans le secteur privé, art. 3.1 et 3.2",
                "https://www.legisquebec.gouv.qc.ca/en/document/cs/P-39.1", "https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1"),
            new("Commission d'accès à l'information", "Commission d'accès à l'information", "https://www.cai.gouv.qc.ca/", "https://www.cai.gouv.qc.ca/"),
        ]),
    };

    /// <summary>Every template with its provenance, keyed "QC/harassment_policy".</summary>
    public static IReadOnlyDictionary<string, TemplateProvenance> Templates => All;

    /// <summary>The provenance of a template, or null for one not listed (a business's own policy).</summary>
    public static TemplateProvenance? For(string jurisdiction, string templateCode) =>
        All.GetValueOrDefault($"{jurisdiction}/{templateCode}");
}
