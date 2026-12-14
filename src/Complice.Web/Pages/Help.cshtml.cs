using System.Net;
using System.Security.Claims;
using Complice.Core.Auth;
using Complice.Core.Email;
using Complice.Core.Support;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// Help (roadmap #15): answers to the common questions, then a contact form. A message is stored, and the support
/// address gets a notice; nothing is emailed to the address typed in the form, so the form cannot send mail to others.
/// </summary>
[EnableRateLimiting("contact")]
public class HelpModel(ContactData contact, SupportOptions support, OutboxSignal outbox, IStringLocalizer<SharedResource> t, ILogger<HelpModel> logger) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public bool Sent { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string Topic { get; set; } = "other";
    [BindProperty] public string? Message { get; set; }
    [BindProperty] public string? PagePath { get; set; }
    /// <summary>The error page's reference code, when the person came from it (roadmap #43).</summary>
    [BindProperty] public string? Reference { get; set; }

    /// <summary>Hidden from people; a value means a bot filled in the form.</summary>
    [BindProperty] public string? Website { get; set; }

    /// <param name="from">The page the "Report a problem" link was on (roadmap #43).</param>
    /// <param name="reference">The error page's reference code.</param>
    public void OnGet(bool sent = false, string? topic = null, string? from = null, string? reference = null)
    {
        Sent = sent;
        if (topic is not null && ContactData.Topics.Contains(topic)) Topic = topic;
        PagePath = Complice.Core.Suggestions.SuggestionData.CleanPath(from);
        Reference = Complice.Core.Monitoring.ErrorReference.Normalize(reference);
        Email = User.FindFirstValue(ClaimTypes.Email);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(Website)) return Done();

        if (!ContactData.Topics.Contains(Topic)) Topic = "other";
        if (!LoginCodes.TryNormalizeEmail(Email, out var email)) return Fail("InvalidEmail");
        if (!ContactData.TryCleanMessage(Message, out var message)) return Fail("ContactTooShort");

        var signedIn = User.Identity?.IsAuthenticated == true;
        var entry = new ContactMessage(
            RequestJurisdiction.Get(HttpContext), Culture, Topic, email, ContactData.CleanName(Name), message, PagePath,
            signedIn ? UserClaims.UserId(User) : null, signedIn ? UserClaims.TenantId(User) : null,
            Complice.Core.Monitoring.ErrorReference.Normalize(Reference));
        var notice = string.IsNullOrWhiteSpace(support.Email) ? null : Notice(support.Email, entry);

        var outcome = await contact.CreateAsync(entry, notice, cancellationToken);
        switch (outcome)
        {
            case ContactOutcome.Saved:
                if (notice is not null) outbox.Notify();
                return Done();
            case ContactOutcome.Limited:
                return Fail("ContactLimited");
            default:
                logger.LogWarning("Contact message refused: the hourly cap is reached.");
                return Fail("ContactBusy");
        }
    }

    private IActionResult Done() => RedirectToPage(null, null, new { culture = Culture, sent = true }, "contact");

    private IActionResult Fail(string key)
    {
        Error = t[key];
        return Page();
    }

    /// <summary>The notice to the support address, in English: it is for the operator, whatever the sender's language.</summary>
    internal static EmailMessage Notice(string to, ContactMessage m)
    {
        var who = m.Name is null ? m.Email : $"{m.Name} <{m.Email}>";
        var account = m.UserId is null ? "not signed in" : $"user {m.UserId}, business {m.TenantId?.ToString() ?? "none"}";
        var subject = $"[Complice {m.JurisdictionCode}] {m.Topic}: message from {m.Email}";
        var text = $"From: {who}\nTopic: {m.Topic}\nLanguage: {m.Culture}\nAccount: {account}\nPage: {m.PagePath ?? "-"}\nReference: {m.Reference ?? "-"}\n\n{m.Message}\n\nReply to {m.Email}.\n";
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:620px">
              <p><b>From:</b> {WebUtility.HtmlEncode(who)}<br><b>Topic:</b> {WebUtility.HtmlEncode(m.Topic)}<br><b>Language:</b> {m.Culture}<br>
              <b>Account:</b> {WebUtility.HtmlEncode(account)}<br><b>Page:</b> {WebUtility.HtmlEncode(m.PagePath ?? "-")}<br><b>Reference:</b> {WebUtility.HtmlEncode(m.Reference ?? "-")}</p>
              <p style="white-space:pre-wrap;border-left:3px solid {Complice.Core.Email.EmailBrand.Color(m.JurisdictionCode)};padding-left:12px">{WebUtility.HtmlEncode(m.Message)}</p>
              <p>Reply to <a href="mailto:{WebUtility.HtmlEncode(m.Email)}">{WebUtility.HtmlEncode(m.Email)}</a>.</p>
            </div>
            """;
        return new EmailMessage(to, subject, html, text);
    }
}
