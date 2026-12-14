using System.Globalization;
using Complice.Core.Text;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Localization;

/// <summary>
/// The shared texts, with one text per province where the wording differs (roadmap #28): on a Québec request,
/// "QuizDescription__QC" is used when it exists, else "QuizDescription". Ontario keeps the plain keys. Outside a web
/// request (emails sent in the background) the plain keys are used. TextFormat fills the blanks: real plurals
/// ("{0} {0:plural:day|days}") and no double period after a name that ends with one (QA-011, QA-014).
/// </summary>
public sealed class ProvinceLocalizer(IStringLocalizerFactory factory, IHttpContextAccessor accessor) : IStringLocalizer<SharedResource>
{
    private readonly IStringLocalizer _inner = factory.Create(typeof(SharedResource));

    /// <summary>The key a province's own text uses, or null when the province has no texts of its own.</summary>
    public static string? KeyFor(string name, string? jurisdictionCode) =>
        jurisdictionCode is null or "ON" ? null : $"{name}__{jurisdictionCode}";

    private string? Jurisdiction => accessor.HttpContext is { } context ? RequestJurisdiction.Get(context) : null;

    public LocalizedString this[string name] => Find(name) ?? _inner[name];

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var text = this[name];
            return text.ResourceNotFound
                ? _inner[name, arguments]
                : new LocalizedString(name, TextFormat.Format(text.Value, arguments, CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture), false, text.SearchedLocation);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => _inner.GetAllStrings(includeParentCultures);

    private LocalizedString? Find(string name)
    {
        if (KeyFor(name, Jurisdiction) is not { } key) return null;
        var own = _inner[key];
        return own.ResourceNotFound ? null : new LocalizedString(name, own.Value, false, own.SearchedLocation);
    }
}
