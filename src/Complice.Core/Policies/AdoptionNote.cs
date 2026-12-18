namespace Complice.Core.Policies;

/// <summary>
/// The notes the app records with an obligation: "Complice template v2026.3" when a template is adopted
/// (tenant.Policy_Adopt), "Own policy: {title}" when an own policy is saved for it (tenant.OwnPolicy_Save,
/// tenant.OwnPolicyDraft_AdoptAll) and "Own policy removed: {title}" when that policy is removed and the obligation is
/// back to do (tenant.OwnPolicy_Remove, quality round 8). The binder and the obligation history show them in the page's
/// language, and a template's as the version only, so the business's own binder never names the tool it used (owner
/// rule 2026-12-16, quality round 3). Other notes are the owner's own words.
/// </summary>
public static class AdoptionNote
{
    public const string TemplatePrefix = "Complice template v";
    public const string OwnPolicyPrefix = "Own policy: ";
    public const string OwnPolicyRemovedPrefix = "Own policy removed: ";

    /// <summary>The template version of an adoption note ("2026.3"), or null for any other note.</summary>
    public static string? TemplateVersion(string? note) => After(note, TemplatePrefix);

    /// <summary>The own policy's title of an "Own policy: ..." note, or null for any other note.</summary>
    public static string? OwnPolicyTitle(string? note) => After(note, OwnPolicyPrefix);

    /// <summary>The own policy's title of an "Own policy removed: ..." note, or null for any other note.</summary>
    public static string? RemovedOwnPolicyTitle(string? note) => After(note, OwnPolicyRemovedPrefix);

    private static string? After(string? note, string prefix) =>
        note is not null && note.StartsWith(prefix, StringComparison.Ordinal) && note.Length > prefix.Length
            ? note[prefix.Length..]
            : null;
}
