namespace Complice.Core.Guides;

/// <summary>
/// A published marketing video (docs/marketing/videos/README.md, "Published"), one YouTube upload per language.
/// Jurisdiction: the only province's site that shows it (Québec content never on the Ontario site).
/// </summary>
public sealed record GuideVideo(string Key, string Jurisdiction, string YouTubeIdEn, string YouTubeIdFr, string TitleEn, string TitleFr)
{
    public string YouTubeId(string culture) => culture == "fr" ? YouTubeIdFr : YouTubeIdEn;

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    /// <summary>The player, requested only after the visitor clicks (roadmap #64): the privacy-enhanced YouTube host.</summary>
    public string EmbedUrl(string culture) => $"{Videos.EmbedOrigin}/embed/{YouTubeId(culture)}?autoplay=1&rel=0";

    /// <summary>The video on YouTube itself: the link works without script, and nothing is loaded until it is followed.</summary>
    public string WatchUrl(string culture) => $"https://www.youtube.com/watch?v={YouTubeId(culture)}";
}

/// <summary>
/// The videos shown on the guide pages (roadmap #64). A video never loads with the page: the page shows a link, and
/// wwwroot/js/page.js puts the youtube-nocookie.com player in its place only after a click.
/// </summary>
public static class Videos
{
    public const string EmbedOrigin = "https://www.youtube-nocookie.com";

    /// <summary>Video 01: what a Québec employer must have in place (published 2026-12-14).</summary>
    public static readonly GuideVideo QuebecEmployerObligations = new(
        "quebec-employer-obligations", "QC", YouTubeIdEn: "pVp08VS7SMw", YouTubeIdFr: "OA6iy1bn8rs",
        TitleEn: "Québec employer? What you must have in place (and when)",
        TitleFr: "Employeur au Québec : ce que vous devez avoir en place");

    public static readonly IReadOnlyList<GuideVideo> All = [QuebecEmployerObligations];

    /// <summary>The overview video of a province's guides, or null when that province has none yet (Ontario).</summary>
    public static GuideVideo? ForGuides(string jurisdiction) => All.FirstOrDefault(v => v.Jurisdiction == jurisdiction);
}
