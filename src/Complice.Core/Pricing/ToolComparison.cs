namespace Complice.Core.Pricing;

/// <summary>
/// The comparison on the pricing page (roadmap #71): Complice next to each KIND of tool a small employer uses instead,
/// never a named product. Each cell's text is the resource "Cmp{Row}{Column}" ("__QC" when the Québec wording
/// differs); each row's label is "Cmp{Row}". Facts and price ranges come from docs/research/competitors-2026-12.md
/// (published prices seen in December 2026); what the free government models offer links to the official page.
/// </summary>
public static class ToolComparison
{
    /// <summary>
    /// The kinds of tool, in the order of the table's columns. Complice is first (QA2-008): on a phone the table scrolls
    /// sideways, and the column a visitor came for is in view without swiping.
    /// </summary>
    public static readonly string[] Columns = ["Complice", "Gov", "Templates", "Suites", "Consultant"];

    /// <summary>What is compared, in the order of the table's rows.</summary>
    public static readonly string[] Rows = ["Price", "Contract", "Local", "Updates", "Signatures", "Advice", "Review"];

    public static string CellKey(string row, string column) => $"Cmp{row}{column}";

    /// <summary>
    /// The official pages behind what the table says of the free government models, per province: (label key, url).
    /// Québec content never on the Ontario site, and the reverse.
    /// </summary>
    public static IReadOnlyList<(string LabelKey, string Url)> GovernmentSources(string jurisdiction) => jurisdiction == "QC"
        ?
        [
            ("PrGovSourceQcHarassment", "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement"),
            ("PrGovSourceQcPrevention", "https://www.cnesst.gouv.qc.ca/fr/prevention-securite/organiser-prevention/mesures-specifiques-etablissements/appliquer-mecanismes-prevention-participation/mecanismes-prevention/faire-programme-prevention/programme-prevention-etablissement"),
        ]
        :
        [
            ("PrGovSourceOnHarassment", "https://www.ontario.ca/page/code-practice-address-workplace-harassment"),
            ("PrGovSourceOnTraining", "https://www.ontario.ca/document/guide-occupational-health-and-safety-act-requirements-basic-awareness-training"),
        ];

    /// <summary>
    /// Ontario only (roadmap #91): the free Business Safety Portal of the Canadian Centre for Occupational Health and
    /// Safety, free for WSIB-registered businesses. The pricing page says only what these two official pages say, as
    /// read on <see cref="OntarioPortalCheckedOn"/> (docs/legal-review.md).
    /// </summary>
    public static IReadOnlyList<(string LabelKey, string Url)> OntarioPortalSources { get; } =
    [
        ("PrPortalSourceCcohs", "https://www.ccohs.ca/products/business-portal"),
        ("PrPortalSourceWsib", "https://www.wsib.ca/en/businesses/health-and-safety/sign-business-safety-portal"),
    ];

    /// <summary>The day the portal's official pages were last read; the page shows it.</summary>
    public static readonly DateOnly OntarioPortalCheckedOn = new(2026, 12, 15);
}
