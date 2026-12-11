using System.Text.Json;
using System.Text.Json.Serialization;
using Complice.Core.Guides;

namespace Complice.Core.News;

/// <summary>One language of a news item. Plain text only: pages and emails escape everything.</summary>
public sealed record NewsText(string Title, string Summary, IReadOnlyList<string> Body, IReadOnlyList<string> Steps);

/// <summary>
/// One entry of "What changed in Ontario law": a rule that took effect, or a deadline coming up.
/// Date is when the rule took effect or the deadline; Published is when the item was written.
/// Send: email it once to confirmed newsletter subscribers (see NewsletterService). Each language has its own slug (AD-15).
/// </summary>
public sealed record NewsItem(
    string Slug, string SlugFr, string Jurisdiction, string Kind, DateOnly Date, DateOnly Published, bool Send,
    IReadOnlyList<string> Obligations, IReadOnlyList<string> Guides, IReadOnlyList<GuideSource> Sources, NewsText En, NewsText Fr)
{
    public NewsText Text(string culture) => culture == "fr" ? Fr : En;

    public string SlugFor(string culture) => culture == "fr" ? SlugFr : Slug;
}

/// <summary>The news items, read once from the JSON files embedded in this assembly (News/Content/*.json). Newest first.</summary>
public sealed class NewsLibrary
{
    /// <summary>"change": a rule that took effect. "deadline": a date to act by.</summary>
    public static readonly string[] Kinds = ["change", "deadline"];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private readonly Dictionary<string, NewsItem> bySlug;

    public NewsLibrary() : this(Load()) { }

    public NewsLibrary(IEnumerable<NewsItem> items)
    {
        All = items.OrderByDescending(i => i.Date).ThenBy(i => i.Slug, StringComparer.Ordinal).ToList();
        bySlug = All.SelectMany(i => new[] { (i.Slug, i), (i.SlugFr, i) })
            .ToDictionary(p => p.Item1, p => p.Item2, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<NewsItem> All { get; }

    public IReadOnlyList<NewsItem> For(string jurisdiction) =>
        All.Where(i => string.Equals(i.Jurisdiction, jurisdiction, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>By its English or French slug, any case.</summary>
    public NewsItem? Find(string slug) => bySlug.GetValueOrDefault(slug);

    public static IReadOnlyList<NewsItem> Load()
    {
        var assembly = typeof(NewsLibrary).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(n => n.Contains(".News.Content.", StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal))
            .Select(n =>
            {
                using var stream = assembly.GetManifestResourceStream(n)!;
                return JsonSerializer.Deserialize<NewsItem>(stream, Json) ?? throw new InvalidDataException($"Empty news item: {n}");
            })
            .ToList();
    }
}
