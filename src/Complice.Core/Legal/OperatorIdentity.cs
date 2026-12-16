namespace Complice.Core.Legal;

/// <summary>
/// How Complice names itself on the legal pages (Director decisions 2026-12-16): the brand and where it is based, never
/// a street address or a phone number; contact is by email only. One Québec company operates Complice in both provinces,
/// so the Ontario site says "a Canadian service" with no province. The company's legal name is optional (Legal:OperatorNames
/// per province, else Legal:OperatorName, set only in the Azure app settings) and shows in one place: the terms' "Who we
/// are" line ("operated by ...").
/// </summary>
public static class OperatorIdentity
{
    /// <summary>"Complice, a Canadian service based in Québec" on the Québec site; "Complice, a Canadian service" on the Ontario site.</summary>
    public static string Line(string jurisdiction, string culture)
    {
        var qc = string.Equals(jurisdiction, "QC", StringComparison.OrdinalIgnoreCase);
        return culture == "fr"
            ? qc ? "Complice, un service canadien établi au Québec" : "Complice, un service canadien"
            : qc ? "Complice, a Canadian service based in Québec" : "Complice, a Canadian service";
    }

    /// <summary>The legal name of the company that operates the province's site, or null when none is set.</summary>
    public static string? OperatorName(IReadOnlyDictionary<string, string>? perProvince, string? fallback, string jurisdiction)
    {
        if (perProvince is not null)
            foreach (var (code, name) in perProvince)
                if (string.Equals(code, jurisdiction, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(name))
                    return name.Trim();
        return string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim();
    }

    /// <summary>The support address of the province's own domain (the Microsoft 365 support mailbox and its alias,
    /// scripts/azure-support-mailbox.ps1). Security reports go there with "Security" in the subject: no security@ exists.</summary>
    public static string SupportAddress(string jurisdiction) =>
        string.Equals(jurisdiction, "QC", StringComparison.OrdinalIgnoreCase) ? "support@complicequebec.ca" : "support@compliceontario.ca";

    /// <summary>", operated by 9999-9999 Québec inc." (plain text, not encoded), or "" when no name is set.</summary>
    public static string OperatedBy(string? operatorName, string culture) =>
        string.IsNullOrWhiteSpace(operatorName) ? "" : (culture == "fr" ? ", exploité par " : ", operated by ") + operatorName.Trim();
}
