namespace Complice.Core.Email;

/// <summary>
/// The brand colour of each province's emails, the same as the site's --brand (site.css): Ontario teal, Québec
/// terracotta. An email sent for a Québec business or from the Québec site never uses the Ontario colour.
/// Both have white text on them and read as text on white at 4.5:1 or more (WCAG AA).
/// </summary>
public static class EmailBrand
{
    public const string Ontario = "#0f6e6a";
    public const string Quebec = "#a4461f";

    /// <summary>The colour for buttons, links and the sign-in code, from the province code ("ON", "QC").</summary>
    public static string Color(string? jurisdictionCode) => jurisdictionCode == "QC" ? Quebec : Ontario;

    /// <summary>A filled button link: white text on the province colour.</summary>
    public static string ButtonStyle(string? jurisdictionCode) =>
        $"display:inline-block;background:{Color(jurisdictionCode)};color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none";
}
