using System.Net;
using Complice.Core.Auth;
using Complice.Core.Email;
using Complice.Core.Support;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// The pilot programme (roadmap #58): a free 4-week pilot, explained in the site's own province and language, with a
/// short application form. Pilots apply themselves (owner decision 2026-12-13). An application is stored for the
/// operator (admin page) and the support address gets a notice; nothing is emailed to the address typed in the form.
/// The consent box is explicit and only for replying about the pilot (CASL); the words agreed to are stored with it.
/// Uses the contact form's limits: the "contact" rate limit per IP address, caps per address and per site in the database.
/// </summary>
[EnableRateLimiting("contact")]
public class PilotModel(PilotData pilot, PilotOptions options, SupportOptions support, OutboxSignal outbox, IStringLocalizer<SharedResource> t, ILogger<PilotModel> logger) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public bool Open => options.Open;
    public bool Sent { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public string? BusinessName { get; set; }
    [BindProperty] public string? ContactName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? EmployeeBand { get; set; }
    [BindProperty] public string? Sector { get; set; }
    [BindProperty] public string? Hope { get; set; }
    [BindProperty] public bool Consent { get; set; }

    /// <summary>
    /// The source label of the link that brought the visitor (/fr/pilot?src=gads-jan), carried in a hidden field so
    /// the application records which channel brought it. No cookie; a label that is not clean is dropped.
    /// </summary>
    [BindProperty(SupportsGet = true, Name = "src")] public string? Source { get; set; }

    /// <summary>The source label as the form carries it, or null.</summary>
    public string? CleanSource => PilotData.CleanSource(Source);

    /// <summary>Hidden from people; a value means a bot filled in the form.</summary>
    [BindProperty] public string? Website { get; set; }

    public void OnGet(bool sent = false) => Sent = sent;

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(Website)) return Done();
        if (!Open) return Page();

        var businessName = PilotData.CleanLine(BusinessName, PilotData.MaxBusinessNameLength);
        var contactName = PilotData.CleanLine(ContactName, PilotData.MaxContactNameLength);
        if (businessName is null || contactName is null) return Fail("PilotMissing");
        if (!LoginCodes.TryNormalizeEmail(Email, out var email)) return Fail("InvalidEmail");
        if (EmployeeBand is null || !PilotData.EmployeeBands.Contains(EmployeeBand)) return Fail("PilotMissing");
        if (Sector is null || !PilotData.Sectors.Contains(Sector)) return Fail("PilotMissing");
        if (!PilotData.TryCleanHope(Hope, out var hope)) return Fail("PilotHopeTooShort");
        if (!Consent) return Fail("PilotConsentMissing");

        var application = new PilotApplication(
            RequestJurisdiction.Get(HttpContext), Culture, businessName, contactName, email, EmployeeBand, Sector, hope,
            t["PilotConsent"].Value, CleanSource);
        var notice = string.IsNullOrWhiteSpace(support.Email) ? null : Notice(support.Email, application);

        switch (await pilot.CreateAsync(application, notice, cancellationToken))
        {
            case PilotOutcome.Saved:
                if (notice is not null) outbox.Notify();
                return Done();
            case PilotOutcome.Limited:
                return Fail("PilotLimited");
            default:
                logger.LogWarning("Pilot application refused: the hourly cap is reached.");
                return Fail("ContactBusy");
        }
    }

    private IActionResult Done() => RedirectToPage(null, null, new { culture = Culture, sent = true }, "apply");

    private IActionResult Fail(string key)
    {
        Error = t[key];
        return Page();
    }

    /// <summary>The notice to the support address, in English: it is for the operator, whatever the applicant's language.</summary>
    internal static EmailMessage Notice(string to, PilotApplication a)
    {
        var subject = $"[Complice {a.JurisdictionCode}] Pilot application: {a.BusinessName}";
        var text = $"Business: {a.BusinessName}\nContact: {a.ContactName} <{a.Email}>\nProvince: {a.JurisdictionCode}\nLanguage: {a.Culture}\n" +
                   $"Employees: {a.EmployeeBand}\nSector: {a.Sector}\nSource: {a.Source ?? "none"}\n\nWhat they hope to fix:\n{a.Hope}\n\nConsent: {a.ConsentText}\n\n" +
                   $"Reply to {a.Email}, about the pilot only.\n";
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:620px">
              <p><b>Business:</b> {WebUtility.HtmlEncode(a.BusinessName)}<br><b>Contact:</b> {WebUtility.HtmlEncode($"{a.ContactName} <{a.Email}>")}<br>
              <b>Province:</b> {a.JurisdictionCode}<br><b>Language:</b> {a.Culture}<br><b>Employees:</b> {a.EmployeeBand}<br><b>Sector:</b> {a.Sector}<br><b>Source:</b> {WebUtility.HtmlEncode(a.Source ?? "none")}</p>
              <p><b>What they hope to fix:</b></p>
              <p style="white-space:pre-wrap;border-left:3px solid {Complice.Core.Email.EmailBrand.Color(a.JurisdictionCode)};padding-left:12px">{WebUtility.HtmlEncode(a.Hope)}</p>
              <p><b>Consent:</b> {WebUtility.HtmlEncode(a.ConsentText)}</p>
              <p>Reply to <a href="mailto:{WebUtility.HtmlEncode(a.Email)}">{WebUtility.HtmlEncode(a.Email)}</a>, about the pilot only.</p>
            </div>
            """;
        return new EmailMessage(to, subject, html, text);
    }
}
