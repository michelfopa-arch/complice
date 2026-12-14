using System.Net;
using Complice.Core.News;
using Microsoft.AspNetCore.Html;

namespace Complice.Web.Legal;

/// <summary>Who operates Complice, for the terms of use and the privacy policy. Settings section "Legal".</summary>
public sealed class LegalOptions
{
    public const string SectionName = "Legal";

    /// <summary>The legal name of the person or company that operates Complice, for example "9999-9999 Ontario Inc.".</summary>
    public string? OperatorName { get; set; }

    /// <summary>Where privacy questions and requests go, for example privacy@compliceontario.ca.</summary>
    public string? PrivacyEmail { get; set; }

    /// <summary>Privacy address per province, for example "QC" → "confidentialite@complicequebec.ca": each province has its own domain (AD-34). Falls back to <see cref="PrivacyEmail"/>.</summary>
    public Dictionary<string, string> PrivacyEmails { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True once a lawyer has reviewed the texts. For the record only: the "information and tools, not legal
    /// advice" notice (LegalDraft) always shows, reviewed or not (roadmap #78).</summary>
    public bool Reviewed { get; set; }
}

/// <summary>The values the legal pages show. A missing value shows as a highlighted "to be completed" marker.</summary>
public sealed class LegalInfo(LegalOptions legal, NewsletterOptions newsletter, IHttpContextAccessor accessor)
{
    /// <summary>Date of the current texts. Change it with every change to the terms or the privacy policy.</summary>
    public static readonly DateOnly Updated = new(2026, 12, 14);

    /// <summary>The version of the terms a buyer accepts before paying (billing.PurchaseAcceptance.TermsVersion).</summary>
    public static string TermsVersion => Updated.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public bool Reviewed => legal.Reviewed;

    public IHtmlContent OperatorName(string culture) => Value(legal.OperatorName, culture, "legal name of the operator", "nom légal de l'exploitant");

    public IHtmlContent PrivacyEmail(string culture) => PrivacyAddress() is { Length: > 0 } email
        ? new HtmlString($"<a href=\"mailto:{WebUtility.HtmlEncode(email)}\">{WebUtility.HtmlEncode(email)}</a>")
        : Value(null, culture, "privacy email address", "adresse courriel pour la vie privée");

    /// <summary>The privacy address of the province of this request (its own domain), or the shared one.</summary>
    private string? PrivacyAddress() =>
        accessor.HttpContext is { } context && legal.PrivacyEmails.TryGetValue(RequestJurisdiction.Get(context), out var own) && !string.IsNullOrWhiteSpace(own)
            ? own
            : legal.PrivacyEmail;

    public IHtmlContent MailingAddress(string culture) => Value(newsletter.MailingAddress, culture, "mailing address", "adresse postale");

    private static IHtmlContent Value(string? value, string culture, string en, string fr) =>
        string.IsNullOrWhiteSpace(value)
            ? new HtmlString($"<mark>[{(culture == "fr" ? "à compléter : " + WebUtility.HtmlEncode(fr) : "to be completed: " + WebUtility.HtmlEncode(en))}]</mark>")
            : new HtmlString(WebUtility.HtmlEncode(value));
}
