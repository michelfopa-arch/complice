namespace Complice.Core.Guides;

/// <summary>
/// A published marketing video (docs/marketing/videos/README.md, "Published"), one YouTube upload per language.
/// Jurisdiction: the only province's site that shows it (Québec content never on the Ontario site).
/// </summary>
public sealed record GuideVideo(string Key, string Jurisdiction, string YouTubeIdEn, string YouTubeIdFr, string TitleEn, string TitleFr)
{
    /// <summary>The guides (English slugs) this video goes with. Empty: the province's overview video, shown on the
    /// guides list and on every guide that has no video of its own.</summary>
    public IReadOnlyList<string> Guides { get; init; } = [];

    public bool IsOverview => Guides.Count == 0;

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

    /// <summary>Video 01: what a Québec employer must have in place (published 2026-12-14). The Québec overview.</summary>
    public static readonly GuideVideo QuebecEmployerObligations = new(
        "quebec-employer-obligations", "QC", YouTubeIdEn: "pVp08VS7SMw", YouTubeIdFr: "OA6iy1bn8rs",
        TitleEn: "Québec employer? What you must have in place (and when)",
        TitleFr: "Employeur au Québec : ce que vous devez avoir en place");

    /// <summary>Video 02: adopt the Québec harassment policy (published 2026-12-17), on the harassment policy guide.</summary>
    public static readonly GuideVideo QuebecHarassmentPolicy = new(
        "harassment-policy-5-minutes", "QC", YouTubeIdEn: "5vqbOF5VMBU", YouTubeIdFr: "9S_S3SkYZH0",
        TitleEn: "Adopt your Québec harassment policy in 5 minutes",
        TitleFr: "Votre politique contre le harcèlement au Québec, en 5 minutes")
    {
        Guides = [QuebecHarassmentPolicyGuide],
    };

    /// <summary>Video 03: the team's signatures (published 2026-12-17). On the harassment policy guide, below video 02
    /// (the step after adopting), and on the guide about proving staff received the policies (batch 5, 2026-12-18).</summary>
    public static readonly GuideVideo QuebecTeamSignatures = new(
        "team-signatures", "QC", YouTubeIdEn: "mShUhvZQXIU", YouTubeIdFr: "1BpKmQstEPU",
        TitleEn: "Who signed? The proof that keeps up with your team",
        TitleFr: "Qui a signé? La preuve qui avance avec votre équipe")
    {
        Guides = [QuebecHarassmentPolicyGuide, QuebecProofGuide],
    };

    /// <summary>The Québec harassment policy guide (its English slug).</summary>
    public const string QuebecHarassmentPolicyGuide = "quebec-harassment-policy";

    /// <summary>The Québec guide on proving staff received and signed the policies (its English slug).</summary>
    public const string QuebecProofGuide = "quebec-proof-staff-signed-policies";

    /// <summary>Every published video, in the order they show on a page.</summary>
    public static readonly IReadOnlyList<GuideVideo> All = [QuebecEmployerObligations, QuebecHarassmentPolicy, QuebecTeamSignatures];

    /// <summary>The overview video of a province's guides, or null when that province has none yet (Ontario).</summary>
    public static GuideVideo? ForGuides(string jurisdiction) => All.FirstOrDefault(v => v.Jurisdiction == jurisdiction && v.IsOverview);

    /// <summary>
    /// The videos of one guide: its own videos (a video of another province never shows), else the province's overview
    /// video, else none.
    /// </summary>
    public static IReadOnlyList<GuideVideo> ForGuide(string jurisdiction, string slug)
    {
        var own = All.Where(v => v.Jurisdiction == jurisdiction && v.Guides.Contains(slug)).ToList();
        if (own.Count > 0) return own;
        return ForGuides(jurisdiction) is { } overview ? [overview] : [];
    }
}
