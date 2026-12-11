using Complice.Core.Policies;
using Complice.Web.Localization;

namespace Complice.Web.Signing;

/// <summary>The text of an adopted policy in one language: the same blocks for the page, the signature hash and the binder.</summary>
public static class PolicyText
{
    /// <param name="values">The saved answers; a field answered per language uses its answer in <paramref name="culture"/>.</param>
    /// <param name="missing">Text for an empty blank, from its field code. Defaults to "[field_code]":
    /// keep the default wherever the text is signed or hashed.</param>
    public static IReadOnlyList<DocumentBlock> Render(
        TemplateVersion version, Dictionary<string, string?> values, string legalName, DateTime adoptedOn, string culture,
        Func<string, string>? missing = null)
    {
        var all = PolicyValues.ForCulture(values, culture);
        all.TryAdd(TemplateRenderer.BusinessNameField, legalName);
        all[TemplateRenderer.AdoptedOnField] = adoptedOn.ToLongText(culture);
        if (all.GetValueOrDefault(TemplateRenderer.PreparedOnField) is { } prepared
            && DateOnly.TryParseExact(prepared, "yyyy-MM-dd", out var preparedOn))
            all[TemplateRenderer.PreparedOnField] = preparedOn.ToLongText(culture);
        return TemplateRenderer.Render(version.Body(culture), all, missing ?? (field => $"[{field}]"));
    }
}
