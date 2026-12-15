using Complice.Core.Text;

namespace Complice.Core.Proof;

/// <summary>Gets an interface text by its key with its blanks filled, in the reader's language (the web app passes its
/// localizer, the tests the resource files).</summary>
public delegate string ProofWords(string key, params object?[] arguments);

/// <summary>
/// How a signature was made, in words: one implementation for the screens, the binder (through
/// <c>Complice.Web.Signing.SignatureProof</c>) and the signature certificate and receipt. Facts only: what Complice
/// recorded, never what it cannot know (which device was used, who held it).
/// </summary>
public static class ProofWording
{
    /// <summary>How the link behind an electronic signature reached the person (roadmap #87); null before #87.</summary>
    /// <param name="mask">True: "d…@example.com" (the screens, the binder, the certificate); false: the whole address
    /// (the employee's own receipt).</param>
    public static string? LinkText(ProofWords t, string? channel, string? sentTo, DateTime? createdUtc, string? createdBy, bool mask, string culture) => channel switch
    {
        "email" or "reminder" or "renew" when sentTo is { } to && createdUtc is { } sent =>
            t("BinderLinkEmailed", mask ? MaskEmail(to) : to, LongDate.Format(LongDate.EasternTime(sent), culture)),
        "shown" => createdBy is { } by ? t("BinderLinkShown", by) : t("BinderLinkShownNoName"),
        "continue" => t("BinderLinkContinued"),
        _ => null,
    };

    /// <summary>"On paper, December 12, 2026 · recorded by Ana on December 15, 2026" (QA2-003: a name, never the
    /// sign-in email; without a name, who is left out).</summary>
    public static string PaperText(ProofWords t, DateTime signedOn, string? recordedBy, DateTime recordedUtc, string culture)
    {
        var signed = LongDate.Format(signedOn.Date, culture);
        var recorded = LongDate.Format(LongDate.EasternTime(recordedUtc), culture);
        return recordedBy is { } recorder
            ? t("BinderPaperSigned", signed, recorder, recorded)
            : t("BinderPaperSignedNoName", signed, recorded);
    }

    /// <summary>The date and Toronto time of a signature: "December 10, 2026, 14:32"; in French the Québec form
    /// « 10 décembre 2026, 14 h 32 » (OQLF).</summary>
    public static string SignedText(DateTime utc, string culture)
    {
        var local = LongDate.EasternTime(utc);
        var time = culture.StartsWith("fr", StringComparison.OrdinalIgnoreCase)
            ? $"{local.Hour}\u00A0h\u00A0{local:mm}"
            : $"{local:HH:mm}";
        return $"{LongDate.Format(local, culture)}, {time}";
    }

    /// <summary>"d…@example.com": only the first letter of the address is shown; the export has it whole.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? "…" : $"{email[0]}…{email[at..]}";
    }
}
