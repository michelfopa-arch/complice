using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Web.Localization;

namespace Complice.Web.Signing;

/// <summary>The text of an adopted policy in one language: the same blocks for the page, the signature hash, the binder
/// and the signature certificate (one implementation, <see cref="ProofText"/>).</summary>
public static class PolicyText
{
    /// <param name="values">The saved answers; a field answered per language uses its answer in <paramref name="culture"/>.</param>
    /// <param name="missing">Text for an empty blank, from its field code. Defaults to "[field_code]":
    /// keep the default wherever the text is signed or hashed.</param>
    public static IReadOnlyList<DocumentBlock> Render(
        TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName, DateTime adoptedOn, string culture,
        Func<string, string>? missing = null) =>
        ProofText.Render(version, values, legalName, adoptedOn, culture, missing);

    /// <inheritdoc cref="ProofText.ContentHashes"/>
    public static ContentHashes ContentHashes(TemplateVersion version, IReadOnlyDictionary<string, string?> values, string legalName) =>
        ProofText.ContentHashes(version, values, legalName);

    /// <summary>"Version 2026.1 · adopted on … by …", or for a policy the business wrote itself, "Your own policy · adopted on … by …".</summary>
    /// <remarks>QA-005: "by" names the person typed in the "Adopted by (name)" box, else the account that adopted it.</remarks>
    public static string AdoptedByLine(Microsoft.Extensions.Localization.IStringLocalizer t, TemplateVersion version, AdoptedPolicy adopted)
    {
        var by = PolicyValues.AdoptedByName(adopted, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        return version.IsOwn
            ? t["OwnPolicyAdoptedBy", adopted.AdoptedOn.ToLongText(), by]
            : t["PolicyAdoptedBy", version.VersionLabel, adopted.AdoptedOn.ToLongText(), by];
    }
}
