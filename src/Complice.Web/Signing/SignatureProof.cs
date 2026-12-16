using System.Globalization;
using Complice.Core.Employees;
using Complice.Core.Proof;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// The proof of one person's signature of one policy, in words, the same on the screen as in the binder (QT-02, QT-06)
/// and on the signature certificate (roadmap #93, one wording: <see cref="ProofWording"/>):
/// "December 15, 2026, 08:44 · quiz answered · through the link emailed to q…@example.com on December 15, 2026", or
/// "On paper, December 12, 2026 · recorded by Ana on December 15, 2026". Null when the person has not signed.
/// </summary>
public static class SignatureProof
{
    public static string? Text(IStringLocalizer t, PolicySignature s)
    {
        if (s.IsOnPaper)
            return ProofWording.PaperText(Words(t), s.PaperSignedOn!.Value, s.PaperRecordedBy, s.PaperRecordedUtc!.Value, Language);
        if (s.SignedUtc is not { } signed) return null;
        return string.Join(" · ", new[] { SignedText(signed), s.QuizAnswered ? t["BinderQuizAnswered"].Value : null, LinkText(t, s) }.OfType<string>());
    }

    /// <summary>How the link behind an electronic signature reached the person (roadmap #87); null before #87.</summary>
    public static string? LinkText(IStringLocalizer t, PolicySignature s) =>
        ProofWording.LinkText(Words(t), s.LinkChannel, s.LinkSentTo, s.LinkCreatedUtc, s.LinkCreatedBy, mask: true, Language);

    /// <summary>"d…@example.com": only the first letter of the address is shown; the export has it whole.</summary>
    public static string MaskEmail(string email) => ProofWording.MaskEmail(email);

    /// <summary>The date and Toronto time of a signature: "December 10, 2026, 14:32".</summary>
    public static string SignedText(DateTime utc) => ProofWording.SignedText(utc, Language);

    /// <summary>The page's localizer as the wording's text source.</summary>
    public static ProofWords Words(IStringLocalizer t) => (key, arguments) => t[key, arguments!].Value;

    /// <summary>LR2-04: who signed the adopted policy, for drawing its "Signature : ____ Date : ____" lines (SignatureLines).</summary>
    public static IReadOnlyList<Complice.Core.Policies.SignatureLineSigner> Signers(IEnumerable<PolicySignature> signatures) =>
        signatures.Where(s => s.SignedUtc is not null)
            .Select(s => s.IsOnPaper && s.PaperSignedOn is { } paper
                ? new Complice.Core.Policies.SignatureLineSigner(s.FullName, DateOnly.FromDateTime(paper), true)
                : new Complice.Core.Policies.SignatureLineSigner(s.FullName, DateOnly.FromDateTime(Localization.OntarioClock.FromUtc(s.SignedUtc!.Value)), false))
            .ToList();

    /// <summary>LR2-04: in the document's language, "Signature: signed electronically on December 16, 2026"
    /// (or on paper), or for nobody "Signature: to come (electronic signature or printed copy)". Never names Complice: the text is the business's policy.</summary>
    public static string LineText(IStringLocalizer t, Complice.Core.Policies.SignatureLineSigner? signer, string culture)
    {
        var (current, currentUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Localization.Cultures.ToCultureInfo(culture);
        try
        {
            return signer is null
                ? t["SignatureLineToCome"].Value
                : t[signer.OnPaper ? "SignatureLineSignedPaper" : "SignatureLineSigned",
                    Complice.Core.Text.LongDate.Format(signer.SignedOn.ToDateTime(TimeOnly.MinValue), culture)].Value;
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (current, currentUi);
        }
    }

    private static string Language => CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
}
