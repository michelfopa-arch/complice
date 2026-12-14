using Complice.Core.Employees;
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
        TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName, DateTime adoptedOn, string culture,
        Func<string, string>? missing = null) =>
        Render(version, values, legalName, adoptedOn.ToLongText(culture), culture, missing);

    /// <summary>
    /// SHA-256 of the text in each language with the adoption date left out. Adopting again with the same wording
    /// gives the same hashes, so employees who signed that wording in their language need not sign again.
    /// </summary>
    public static ContentHashes ContentHashes(TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName)
    {
        return new(Hash("en"), Hash("fr"));

        // The date blank is left empty, so it renders the same placeholder every time.
        byte[] Hash(string culture) => EmployeeData.HashDocument(
            TemplateRenderer.ToPlainText(Render(version, values, legalName, adoptedOnText: "", culture, missing: null)));
    }

    /// <summary>"Version 2026.1 · adopted on … by …", or for a policy the business wrote itself, "Your own policy · adopted on … by …".</summary>
    /// <remarks>QA-005: "by" names the person typed in the "Adopted by (name)" box, else the account that adopted it.</remarks>
    public static string AdoptedByLine(Microsoft.Extensions.Localization.IStringLocalizer t, TemplateVersion version, AdoptedPolicy adopted)
    {
        var by = PolicyValues.AdoptedByName(adopted, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        return version.IsOwn
            ? t["OwnPolicyAdoptedBy", adopted.AdoptedOn.ToLongText(), by]
            : t["PolicyAdoptedBy", version.VersionLabel, adopted.AdoptedOn.ToLongText(), by];
    }

    private static IReadOnlyList<DocumentBlock> Render(
        TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName, string adoptedOnText, string culture,
        Func<string, string>? missing)
    {
        var all = PolicyValues.ForCulture(values, culture);
        all.TryAdd(TemplateRenderer.BusinessNameField, legalName);
        all[TemplateRenderer.AdoptedOnField] = adoptedOnText;
        if (all.GetValueOrDefault(TemplateRenderer.PreparedOnField) is { } prepared
            && DateOnly.TryParseExact(prepared, "yyyy-MM-dd", out var preparedOn))
            all[TemplateRenderer.PreparedOnField] = preparedOn.ToLongText(culture);
        return TemplateRenderer.Render(version.Body(culture), all, missing ?? (field => $"[{field}]"));
    }
}
