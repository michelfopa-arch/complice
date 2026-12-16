namespace Complice.Core.Seo;

/// <summary>
/// The browser tab icon of each province's site (roadmap #98, docs/design/site-title-icon-2026-12-15.md): the header's
/// check-square mark in the province colour, so the tab matches the page it is on. Drawn by tools/browser/make-icons.mjs
/// into wwwroot/icons/{qc,on}/. The layout links them; /favicon.ico answers with the file of the request's province.
/// </summary>
public sealed record SiteIcons(string Svg, string Ico, string AppleTouch, string ThemeColor)
{
    /// <summary>Québec terracotta (site.css :root[data-province="qc"] --brand).</summary>
    public static readonly SiteIcons Quebec = Folder("qc", "#a4461f");

    /// <summary>Ontario teal (site.css :root --brand), also for any other host.</summary>
    public static readonly SiteIcons Ontario = Folder("on", "#0f6e6a");

    public static SiteIcons For(string jurisdiction) =>
        string.Equals(jurisdiction, "QC", StringComparison.OrdinalIgnoreCase) ? Quebec : Ontario;

    private static SiteIcons Folder(string province, string colour) =>
        new($"/icons/{province}/icon.svg", $"/icons/{province}/favicon.ico", $"/icons/{province}/apple-touch-icon.png", colour);
}
