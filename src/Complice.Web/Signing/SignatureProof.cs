using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// The proof of one person's signature of one policy, in words, the same on the screen as in the binder (QT-02, QT-06):
/// "December 15, 2026, 08:44 · quiz answered · through the link emailed to q…@example.com on December 15, 2026", or
/// "On paper, December 12, 2026 · recorded by Ana on December 15, 2026". Null when the person has not signed.
/// </summary>
public static class SignatureProof
{
    public static string? Text(IStringLocalizer t, PolicySignature s)
    {
        if (s.IsOnPaper)
        {
            // QA2-003: the recorder's name when the account has one, never the sign-in email.
            var signedOn = DateOnly.FromDateTime(s.PaperSignedOn!.Value).ToLongText();
            var recordedOn = OntarioClock.FromUtc(s.PaperRecordedUtc!.Value).ToLongText();
            return s.PaperRecordedBy is { } recorder
                ? t["BinderPaperSigned", signedOn, recorder, recordedOn].Value
                : t["BinderPaperSignedNoName", signedOn, recordedOn].Value;
        }
        if (s.SignedUtc is not { } signed) return null;
        return string.Join(" · ", new[] { SignedText(signed), s.QuizAnswered ? t["BinderQuizAnswered"].Value : null, LinkText(t, s) }.OfType<string>());
    }

    /// <summary>How the link behind an electronic signature reached the person (roadmap #87); null before #87.</summary>
    public static string? LinkText(IStringLocalizer t, PolicySignature s) => s.LinkChannel switch
    {
        "email" or "reminder" or "renew" when s.LinkSentTo is { } to && s.LinkCreatedUtc is { } sent =>
            t["BinderLinkEmailed", MaskEmail(to), OntarioClock.FromUtc(sent).ToLongText()].Value,
        "shown" => s.LinkCreatedBy is { } by ? t["BinderLinkShown", by].Value : t["BinderLinkShownNoName"].Value,
        "continue" => t["BinderLinkContinued"].Value,
        _ => null,
    };

    /// <summary>"d…@example.com": only the first letter of the address is shown; the export has it whole.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at <= 0 ? "…" : $"{email[0]}…{email[at..]}";
    }

    /// <summary>The date and Toronto time of a signature: "December 10, 2026, 14:32".</summary>
    public static string SignedText(DateTime utc)
    {
        var local = OntarioClock.FromUtc(utc);
        return $"{local.ToLongText()}, {local:HH:mm}";
    }
}
