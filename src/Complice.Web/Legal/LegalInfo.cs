using System.Net;
using Complice.Core.Legal;
using Microsoft.AspNetCore.Html;

namespace Complice.Web.Legal;

/// <summary>Who operates Complice, for the terms of use and the privacy policy. Settings section "Legal".</summary>
public sealed class LegalOptions
{
    public const string SectionName = "Legal";

    /// <summary>Optional legal name of the company that operates Complice, for example "9999-9999 Québec inc.". Used only
    /// when <see cref="OperatorNames"/> has nothing for the province. Shown only in the terms' "Who we are" line
    /// ("operated by ..."); never an address (Director decision 2026-12-16). Set in the Azure app settings, never in the repo.</summary>
    public string? OperatorName { get; set; }

    /// <summary>Operator name per province, for example "QC" → "9999-9999 Québec inc." (Legal__OperatorNames__QC). Falls back to <see cref="OperatorName"/>.</summary>
    public Dictionary<string, string> OperatorNames { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Where privacy questions and requests go, for example privacy@compliceontario.ca.</summary>
    public string? PrivacyEmail { get; set; }

    /// <summary>Privacy address per province, for example "QC" → "confidentialite@complicequebec.ca": each province has its own domain (AD-34). Falls back to <see cref="PrivacyEmail"/>.</summary>
    public Dictionary<string, string> PrivacyEmails { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True once a lawyer has reviewed the texts. For the record only: the "information and tools, not legal
    /// advice" notice (LegalDraft) always shows, reviewed or not (roadmap #78).</summary>
    public bool Reviewed { get; set; }
}

/// <summary>The values the legal pages show. A missing privacy address shows as a highlighted "to be completed" marker.</summary>
public sealed class LegalInfo(LegalOptions legal, IHttpContextAccessor accessor)
{
    /// <summary>Date of the current texts. Change it with every change to the terms, the privacy policy, the information
    /// security policy or the data retention and disposal policy.</summary>
    public static readonly DateOnly Updated = new(2026, 12, 16);

    /// <summary>The version of the terms a buyer accepts before paying (billing.PurchaseAcceptance.TermsVersion).</summary>
    public static string TermsVersion => Updated.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public bool Reviewed => legal.Reviewed;

    private string Jurisdiction => accessor.HttpContext is { } context ? RequestJurisdiction.Get(context) : "ON";

    /// <summary>"Complice, a Canadian service based in Québec" (Québec site) or "Complice, a Canadian service" (Ontario site).</summary>
    public string Identity(string culture) => OperatorIdentity.Line(Jurisdiction, culture);

    /// <summary>", operated by &lt;name&gt;" when the province's operator name is set, else nothing. Only the terms use it.</summary>
    public string OperatedBy(string culture) =>
        OperatorIdentity.OperatedBy(OperatorIdentity.OperatorName(legal.OperatorNames, legal.OperatorName, Jurisdiction), culture);

    /// <summary>The province's support address as a mailto link whose subject is <paramref name="subject"/> (for example "Security").</summary>
    public IHtmlContent SupportEmail(string subject)
    {
        var email = OperatorIdentity.SupportAddress(Jurisdiction);
        return new HtmlString($"<a href=\"mailto:{WebUtility.HtmlEncode(email)}?subject={Uri.EscapeDataString(subject)}\">{WebUtility.HtmlEncode(email)}</a>");
    }

    public IHtmlContent PrivacyEmail(string culture) => PrivacyAddress() is { Length: > 0 } email
        ? new HtmlString($"<a href=\"mailto:{WebUtility.HtmlEncode(email)}\">{WebUtility.HtmlEncode(email)}</a>")
        : new HtmlString($"<mark>[{(culture == "fr" ? "à compléter\u00a0: adresse courriel pour la vie privée" : "to be completed: privacy email address")}]</mark>");

    /// <summary>The privacy address of the province of this request (its own domain), or the shared one.</summary>
    private string? PrivacyAddress() =>
        accessor.HttpContext is { } context && legal.PrivacyEmails.TryGetValue(RequestJurisdiction.Get(context), out var own) && !string.IsNullOrWhiteSpace(own)
            ? own
            : legal.PrivacyEmail;
}
