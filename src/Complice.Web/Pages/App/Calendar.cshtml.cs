using Complice.Core.Billing;
using Complice.Core.Calendar;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Calendar;
using Complice.Web.Localization;
using Complice.Web.Reminders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>
/// The business's dates in one place: reviews past due and coming up, rules that start or change, and what is
/// still to do. Paid plans can add the dates to Outlook, Google Calendar or Apple Calendar.
/// </summary>
public class CalendarModel(BusinessData business, CalendarData calendars, TrainingOverview training, CalendarFile file, BillingData billing,
    Complice.Core.Subcontractors.SubcontractorData subcontractors, Microsoft.Extensions.Localization.IStringLocalizer<SharedResource> t) : PageModel
{
    private const string FeedTokenKey = "CalendarFeedToken";

    public BusinessProfile? Business { get; private set; }
    public ComplianceCalendar? Calendar { get; private set; }
    public PlanInfo? Plan { get; private set; }
    public CalendarFeedInfo? Feed { get; private set; }

    /// <summary>The feed address, only right after it was created: just its hash is kept.</summary>
    public string? NewFeedUrl { get; private set; }

    public string Culture => Cultures.Current(HttpContext);
    public bool CanExport => Plan?.HasPaidFeatures == true;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (TempData[FeedTokenKey] is string token) NewFeedUrl = FeedUrl(token);
        return Page();
    }

    /// <summary>One-time download of the dates as an .ics file.</summary>
    public async Task<IActionResult> OnGetDownloadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Plan = await billing.GetPlanAsync(tenantId, cancellationToken);
        if (!CanExport) return RedirectToPage("/App/Billing", new { culture = Culture });

        var ics = await file.BuildAsync(tenantId, Culture, Origin, cancellationToken);
        if (ics is null) return NotFound();
        return File(System.Text.Encoding.UTF8.GetBytes(ics), CalendarFile.ContentType, $"complice-{OntarioClock.Today:yyyy-MM-dd}.ics");
    }

    /// <summary>Creates the private feed address, or replaces it (the old one stops working).</summary>
    public async Task<IActionResult> OnPostFeedAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Plan = await billing.GetPlanAsync(tenantId, cancellationToken);
        if (!CanExport) return RedirectToPage("/App/Billing", new { culture = Culture });

        TempData[FeedTokenKey] = await calendars.CreateFeedAsync(tenantId, UserClaims.UserId(User), cancellationToken);
        return RedirectToPage(new { culture = Culture });
    }

    private string Origin => $"{Request.Scheme}://{Request.Host}";

    private string FeedUrl(string token) => $"{Origin}/calendar/{token}.ics?lang={Culture}";

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Business = await business.GetAsync(tenantId, cancellationToken);
        if (Business is null) return NotFound();

        Plan = await billing.GetPlanAsync(tenantId, cancellationToken);
        Feed = await calendars.GetFeedAsync(tenantId, cancellationToken);
        if (Business.AllEmployeesInJurisdiction)
            Calendar = (await calendars.BuildAsync(tenantId, Business.JurisdictionCode, OntarioClock.Today, cancellationToken))
                .WithTraining(OntarioClock.Today, (await training.ForTenantAsync(tenantId, Business.JurisdictionCode, OntarioClock.Today, cancellationToken)).Courses)
                .WithSubcontractors(t, await subcontractors.SnapshotAsync(tenantId, Business.JurisdictionCode, OntarioClock.Today, cancellationToken), OntarioClock.Today);
        return null;
    }
}
