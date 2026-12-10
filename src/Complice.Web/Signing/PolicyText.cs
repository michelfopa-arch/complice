using Complice.Core.Policies;
using Complice.Web.Localization;

namespace Complice.Web.Signing;

/// <summary>The text of an adopted policy in one language: the same blocks for the page, the signature hash and the binder.</summary>
public static class PolicyText
{
    public static IReadOnlyList<DocumentBlock> Render(
        TemplateVersion version, Dictionary<string, string?> values, string legalName, DateTime adoptedOn, string culture)
    {
        var all = new Dictionary<string, string?>(values);
        all.TryAdd(TemplateRenderer.BusinessNameField, legalName);
        all[TemplateRenderer.AdoptedOnField] = adoptedOn.ToLongText();
        return TemplateRenderer.Render(version.Body(culture), all, field => $"[{field}]");
    }
}
