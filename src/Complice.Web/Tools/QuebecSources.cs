namespace Complice.Web.Tools;

/// <summary>The CNESST pages the Québec calculators and guides follow (roadmap #31), in each language.</summary>
public static class QuebecSources
{
    public static readonly (string En, string Fr) Vacation =
        ("https://www.cnesst.gouv.qc.ca/en/working-conditions/leave/annual-vacation",
         "https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/vacances-annuelles");

    public static readonly (string En, string Fr) Holidays =
        ("https://www.cnesst.gouv.qc.ca/en/working-conditions/leave/statutory-holidays",
         "https://www.cnesst.gouv.qc.ca/fr/conditions-travail/conges/jours-feries");

    public static readonly (string En, string Fr) Notice =
        ("https://www.cnesst.gouv.qc.ca/en/working-conditions/termination-employment/notice-termination-employment-and-indemnity",
         "https://www.cnesst.gouv.qc.ca/fr/conditions-travail/fin-demploi/avis-cessation-demploi-indemnite");

    public static string Link((string En, string Fr) source, string culture) => culture == "fr" ? source.Fr : source.En;
}
