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

    /// <summary>True once a lawyer has reviewed the texts: removes the "draft" notice.</summary>
    public bool Reviewed { get; set; }
}

/// <summary>The values the legal pages show. A missing value shows as a highlighted "to be completed" marker.</summary>
public sealed class LegalInfo(LegalOptions legal, NewsletterOptions newsletter)
{
    /// <summary>Date of the current texts. Change it with every change to the terms or the privacy policy.</summary>
    public static readonly DateOnly Updated = new(2026, 12, 11);

    public bool Reviewed => legal.Reviewed;

    public IHtmlContent OperatorName(string culture) => Value(legal.OperatorName, culture, "legal name of the operator", "nom légal de l'exploitant");

    public IHtmlContent PrivacyEmail(string culture) => legal.PrivacyEmail is { Length: > 0 } email
        ? new HtmlString($"<a href=\"mailto:{WebUtility.HtmlEncode(email)}\">{WebUtility.HtmlEncode(email)}</a>")
        : Value(null, culture, "privacy email address", "adresse courriel pour la vie privée");

    public IHtmlContent MailingAddress(string culture) => Value(newsletter.MailingAddress, culture, "mailing address", "adresse postale");

    private static IHtmlContent Value(string? value, string culture, string en, string fr) =>
        string.IsNullOrWhiteSpace(value)
            ? new HtmlString($"<mark>[{(culture == "fr" ? "à compléter : " + WebUtility.HtmlEncode(fr) : "to be completed: " + WebUtility.HtmlEncode(en))}]</mark>")
            : new HtmlString(WebUtility.HtmlEncode(value));
}
