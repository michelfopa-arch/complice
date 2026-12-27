using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Complice.Core.Guides;

/// <summary>One language of a guide. Plain text only: the page escapes everything.</summary>
public sealed record GuideText(
    string Title, string Description, string Answer, IReadOnlyList<string> Who, IReadOnlyList<string> Steps,
    IReadOnlyList<string>? Notes, string NextText, string NextButton);

public sealed record GuideSource(string En, string Fr, string Url, string? UrlFr)
{
    public string Title(string culture) => culture == "fr" ? Fr : En;
    public string Link(string culture) => culture == "fr" && UrlFr is not null ? UrlFr : Url;
    /// <summary>True when a French reader only gets an English page: no French address, and the one address is not a French page.</summary>
    public bool EnglishOnly(string culture) => culture == "fr" && UrlFr is null
        && !Url.Contains("/fr/", StringComparison.OrdinalIgnoreCase) && !Url.Contains("/fr-", StringComparison.OrdinalIgnoreCase)
        && !IsQuebecGovernmentFrench;

    /// <summary>Québec government sites are in French unless the address says /en/ (cai.gouv.qc.ca and quebec.ca have no /fr/).</summary>
    private bool IsQuebecGovernmentFrench => Uri.TryCreate(Url, UriKind.Absolute, out var uri)
        && (uri.Host.EndsWith(".gouv.qc.ca", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith("quebec.ca", StringComparison.OrdinalIgnoreCase))
        && !uri.AbsolutePath.StartsWith("/en/", StringComparison.OrdinalIgnoreCase);
}

/// <summary>An answer to a setup question (rules.ProfileOption) that points to the guide in the public quiz's result.</summary>
public sealed record GuideQuizAnswer(string Question, string Option);

/// <summary>Where the guide's "next step" button goes: a Razor page, with a rule slug for /Obligations/Detail.</summary>
public sealed record GuideNext(string Page, string? Slug);

/// <summary>
/// A public answer page (content plan): a direct answer, who it applies to, what to do, the official sources and the
/// next step in Complice. Each language has its own slug (AD-15): /en/guides/vacation-pay, /fr/guides/paie-de-vacances.
/// Jurisdiction: the province's site that shows it ("ON" when the file does not say; roadmap #31). Slugs are unique
/// across provinces. QuizAnswer: the quiz answer whose result points to the guide (roadmap #77), if any.
/// Tools: the free tools (PublicTools pages) the guide relates to, on its own province's site (roadmap #62): the guide's
/// "Related" block links to them and each tool's page links back.
/// </summary>
public sealed record Guide(
    string Slug, string SlugFr, string Group, int Order, DateOnly Updated, GuideNext Next, IReadOnlyList<string> Obligations,
    IReadOnlyList<GuideSource> Sources, GuideText En, GuideText Fr, string Jurisdiction = "ON",
    GuideQuizAnswer? QuizAnswer = null, IReadOnlyList<string>? Tools = null)
{
    public GuideText Text(string culture) => culture == "fr" ? Fr : En;

    /// <summary>The related tools that exist on the guide's own province's site, in the order the guide gives.</summary>
    public IReadOnlyList<PublicTool> RelatedTools =>
        (Tools ?? []).Select(PublicTools.Find).OfType<PublicTool>().Where(t => t.IsOn(Jurisdiction)).ToList();

    public string SlugFor(string culture) => culture == "fr" ? SlugFr : Slug;
}

/// <summary>The guides, read once from the JSON files embedded in this assembly (Guides/Content/*.json).</summary>
public sealed class GuideLibrary
{
    public static readonly string[] Groups = ["hiring", "policies", "pay", "situations"];

    /// <summary>The pages a guide may lead to.</summary>
    public static readonly string[] NextPages =
    [
        "/Tools/JobPostingChecker", "/Tools/TerminationPay", "/Tools/VacationPay", "/Tools/HolidayPay", "/Tools/WhichRules",
        "/Tools/QuebecTerminationNotice", "/Tools/QuebecVacationPay", "/Tools/QuebecHolidayPay",
        "/Obligations/Detail", "/Account/SignIn",
    ];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private readonly Dictionary<string, Guide> bySlug;

    public GuideLibrary() : this(Load()) { }

    public GuideLibrary(IEnumerable<Guide> guides)
    {
        All = guides.OrderBy(g => Array.IndexOf(Groups, g.Group)).ThenBy(g => g.Order).ToList();
        bySlug = All.SelectMany(g => new[] { (g.Slug, g), (g.SlugFr, g) })
            .ToDictionary(p => p.Item1, p => p.Item2, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Guide> All { get; }

    /// <summary>By its English or French slug, any case.</summary>
    public Guide? Find(string slug) => bySlug.GetValueOrDefault(slug);

    /// <summary>By its slug, only when it belongs to that province's site.</summary>
    public Guide? Find(string slug, string jurisdiction) => Find(slug) is { } guide && guide.Jurisdiction == jurisdiction ? guide : null;

    /// <summary>The guides of a province's site.</summary>
    public IReadOnlyList<Guide> For(string jurisdiction) => All.Where(g => g.Jurisdiction == jurisdiction).ToList();

    /// <summary>Guides that explain an obligation, for links from its public rule page.</summary>
    public IReadOnlyList<Guide> ForObligation(string jurisdiction, string obligationCode) =>
        All.Where(g => g.Jurisdiction == jurisdiction && g.Obligations.Contains(obligationCode)).ToList();

    /// <summary>Guides that relate to a free tool, for links back from the tool's page.</summary>
    public IReadOnlyList<Guide> ForTool(string jurisdiction, string toolPage) =>
        All.Where(g => g.Jurisdiction == jurisdiction && (g.Tools ?? []).Contains(toolPage)).ToList();

    /// <summary>The guides of a province's site that these quiz answers (question code to option code) point to.</summary>
    public IReadOnlyList<Guide> ForAnswers(string jurisdiction, IReadOnlyDictionary<string, string> answers) =>
        All.Where(g => g.Jurisdiction == jurisdiction && g.QuizAnswer is { } a && answers.GetValueOrDefault(a.Question) == a.Option).ToList();

    public static IReadOnlyList<Guide> Load()
    {
        var assembly = typeof(GuideLibrary).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(n => n.Contains(".Guides.Content.", StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal))
            .Select(n =>
            {
                using var stream = assembly.GetManifestResourceStream(n)!;
                return JsonSerializer.Deserialize<Guide>(stream, Json) ?? throw new InvalidDataException($"Empty guide: {n}");
            })
            .ToList();
    }
}
