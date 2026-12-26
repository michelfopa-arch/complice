namespace Complice.Core.Guides;

/// <summary>
/// One page of the user guide: one task in the app, in the order a new business meets it. Its texts are in the shared
/// resources under "Ug{Key}…" (Title, Description, Purpose, Step1…, Note1…, Next, Shot1…), with "__QC" texts where
/// the Québec site's wording differs. <paramref name="AppPages"/>: the signed-in pages (Razor page names) whose "?"
/// link opens this page. <paramref name="Screenshots"/>: image names under wwwroot/img/guide/{province}/{language}/.
/// </summary>
public sealed record UserGuidePage(
    string Key, string SlugEn, string SlugFr, IReadOnlyList<string> AppPages, IReadOnlyList<string> Screenshots)
{
    public string SlugFor(string language) => language == "fr" ? SlugFr : SlugEn;
}

/// <summary>
/// The user guide (customer education): how to use Complice, one task a page, at /en/user-guide and
/// /fr/guide-utilisation on both province sites. Public, so people find it from search too, and every signed-in page
/// has a "?" link to the page about it (or to the contents when no page covers it).
/// </summary>
public static class UserGuide
{
    public const string SegmentEn = "user-guide";
    public const string SegmentFr = "guide-utilisation";

    /// <summary>The image format of the screenshots.</summary>
    public const string ImageExtension = ".webp";

    public static readonly IReadOnlyList<UserGuidePage> Pages =
    [
        new("Start", "start-and-sign-in", "commencer-et-se-connecter", [], ["signin", "verify"]),
        new("Setup", "set-up-your-business", "configurer-votre-entreprise", ["/App/Business"], ["business"]),
        new("Dashboard", "dashboard-and-checklist", "tableau-de-bord-et-liste", ["/App/Index", "/App/Obligation"], ["checklist", "obligations"]),
        new("Staff", "add-your-staff", "ajouter-votre-personnel", ["/App/Employees", "/App/Employee", "/App/EmployeeImport"], ["add-employee", "import"]),
        new("KeyPeople", "name-your-key-people", "nommer-vos-personnes-cles", ["/App/KeyPeople"], ["key-people"]),
        new("Policy", "adopt-a-policy", "adopter-une-politique", ["/App/Policies", "/App/Policy", "/App/OwnPolicy", "/App/OwnPolicyPdfs", "/App/PolicyUpdate", "/App/PolicyPass"], ["policies", "policy-form"]),
        new("Signatures", "signatures-by-email", "signatures-par-courriel", ["/App/PolicyDocument", "/App/Signatures", "/App/Unsigned"], ["adopted", "signatures"]),
        new("NoEmail", "staff-without-email", "personnel-sans-courriel", ["/App/SignOffSheet", "/App/SignOffSheetPerson"], ["other-ways", "sign-off-sheet"]),
        new("Contracts", "have-contracts-signed", "faire-signer-des-contrats", ["/App/Contracts", "/App/Contract", "/App/ContractSign"], ["contracts"]),
        new("Reminders", "reminders-and-weekly-email", "rappels-et-courriel-hebdomadaire", ["/App/Calendar"], ["reminders", "emails"]),
        new("Training", "training-records", "registre-des-formations", ["/App/Training", "/App/OwnTraining"], ["training"]),
        new("Posters", "record-your-posters", "noter-vos-affiches", ["/App/Posters", "/App/PosterPack"], ["posters"]),
        new("Binder", "binder-and-export", "cahier-et-exportation", ["/App/Binder"], ["binder", "export"]),
        new("Subcontractors", "subcontractor-documents", "documents-de-sous-traitance", ["/App/Subcontractors"], ["subcontractors"]),
        new("Billing", "plans-and-billing", "abonnement-et-facturation", ["/App/Billing"], ["billing"]),
        new("Close", "close-your-account", "fermer-votre-compte", ["/App/Account"], ["close"]),
        new("Help", "get-help", "obtenir-de-l-aide", [], ["help-link", "help"]),
    ];

    /// <summary>"/user-guide" or "/guide-utilisation": the contents, after the language prefix.</summary>
    public static string ContentsPath(string language) => "/" + (language == "fr" ? SegmentFr : SegmentEn);

    /// <summary>"/user-guide/add-your-staff" or "/guide-utilisation/ajouter-votre-personnel", after the language prefix.</summary>
    public static string PathFor(UserGuidePage page, string language) => ContentsPath(language) + "/" + page.SlugFor(language);

    /// <summary>By its English or French slug, any case.</summary>
    public static UserGuidePage? Find(string? slug) => slug is null ? null : Pages.FirstOrDefault(p =>
        string.Equals(p.SlugEn, slug, StringComparison.OrdinalIgnoreCase) || string.Equals(p.SlugFr, slug, StringComparison.OrdinalIgnoreCase));

    /// <summary>The guide page about a signed-in page ("/App/Employees"), or null when none covers it.</summary>
    public static UserGuidePage? ForAppPage(string? razorPage) => razorPage is null ? null
        : Pages.FirstOrDefault(p => p.AppPages.Contains(razorPage, StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Where the "?" link of a signed-in page goes, with the language prefix: the guide page about it, else the contents.
    /// </summary>
    public static string HelpPath(string? razorPage, string language)
    {
        language = language == "fr" ? "fr" : "en";
        return "/" + language + (ForAppPage(razorPage) is { } page ? PathFor(page, language) : ContentsPath(language));
    }

    /// <summary>The page after this one, in the order a new business meets the tasks; null after the last.</summary>
    public static UserGuidePage? Next(UserGuidePage page)
    {
        var index = Pages.ToList().IndexOf(page);
        return index >= 0 && index + 1 < Pages.Count ? Pages[index + 1] : null;
    }

    /// <summary>"/img/guide/qc/fr/signin.webp": a screenshot taken on that province's site in that language.</summary>
    public static string ImagePath(string jurisdiction, string language, string name) =>
        $"/img/guide/{(jurisdiction == "QC" ? "qc" : "on")}/{(language == "fr" ? "fr" : "en")}/{name}{ImageExtension}";
}
