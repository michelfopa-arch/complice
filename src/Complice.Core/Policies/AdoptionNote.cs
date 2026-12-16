namespace Complice.Core.Policies;

/// <summary>
/// The note recorded with a done obligation when a template is adopted: "Complice template v2026.3" (tenant.Policy_Adopt).
/// The binder and the obligation history show it as the version only, in the page's language, so the business's own
/// binder never names the tool it used (owner rule 2026-12-16, quality round 3). Other notes are the owner's own words.
/// </summary>
public static class AdoptionNote
{
    public const string TemplatePrefix = "Complice template v";

    /// <summary>The template version of an adoption note ("2026.3"), or null for any other note.</summary>
    public static string? TemplateVersion(string? note) =>
        note is not null && note.StartsWith(TemplatePrefix, StringComparison.Ordinal) && note.Length > TemplatePrefix.Length
            ? note[TemplatePrefix.Length..]
            : null;
}
