using Microsoft.Extensions.Localization;

namespace Complice.Web.Localization;

/// <summary>
/// The shared texts, with one text per province where the wording differs (roadmap #28): on a Québec request,
/// "QuizDescription__QC" is used when it exists, else "QuizDescription". Ontario keeps the plain keys. Outside a web
/// request (emails sent in the background) the plain keys are used.
/// </summary>
public sealed class ProvinceLocalizer(IStringLocalizerFactory factory, IHttpContextAccessor accessor) : IStringLocalizer<SharedResource>
{
    private readonly IStringLocalizer _inner = factory.Create(typeof(SharedResource));

    /// <summary>The key a province's own text uses, or null when the province has no texts of its own.</summary>
    public static string? KeyFor(string name, string? jurisdictionCode) =>
        jurisdictionCode is null or "ON" ? null : $"{name}__{jurisdictionCode}";

    private string? Jurisdiction => accessor.HttpContext is { } context ? RequestJurisdiction.Get(context) : null;

    public LocalizedString this[string name] => Find(name) ?? _inner[name];

    public LocalizedString this[string name, params object[] arguments] => Find(name, arguments) ?? _inner[name, arguments];

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => _inner.GetAllStrings(includeParentCultures);

    private LocalizedString? Find(string name, object[]? arguments = null)
    {
        if (KeyFor(name, Jurisdiction) is not { } key) return null;
        var own = arguments is null ? _inner[key] : _inner[key, arguments];
        return own.ResourceNotFound ? null : new LocalizedString(name, own.Value, false, own.SearchedLocation);
    }
}
