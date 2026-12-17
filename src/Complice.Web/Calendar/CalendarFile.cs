using System.Globalization;
using Complice.Core.Billing;
using Complice.Core.Calendar;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Localization;
using Complice.Web.Reminders;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Calendar;

/// <summary>
/// The business's calendar as an .ics file, for a one-time download from the Calendar page or for the private
/// feed address that Outlook, Google Calendar and Apple Calendar read on their own.
/// </summary>
public sealed class CalendarFile(CalendarData calendars, TrainingOverview training, BusinessData business, BillingData billing,
    Complice.Core.Subcontractors.SubcontractorData subcontractors, IStringLocalizer<SharedResource> t)
{
    public const string ContentType = "text/calendar; charset=utf-8";

    /// <summary>
    /// The file in <paramref name="language"/>, with links to <paramref name="origin"/>. Empty (but valid) when the
    /// business no longer has the paid features or has employees outside the province, so subscribed calendars
    /// simply show nothing instead of an error.
    /// </summary>
    public async Task<string?> BuildAsync(int tenantId, string language, string origin, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return null;

        IReadOnlyList<CalendarItem> items = [];
        var plan = await billing.GetPlanAsync(tenantId, cancellationToken);
        if (plan?.HasPaidFeatures == true && profile.AllEmployeesInJurisdiction)
            items = (await calendars.BuildAsync(tenantId, profile.JurisdictionCode, OntarioClock.Today, cancellationToken))
                .WithTraining(OntarioClock.Today, (await training.ForTenantAsync(tenantId, profile.JurisdictionCode, OntarioClock.Today, cancellationToken)).Courses)
                .WithSubcontractors(t, await subcontractors.SnapshotAsync(tenantId, profile.JurisdictionCode, OntarioClock.Today, cancellationToken), OntarioClock.Today).Items;

        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
            var labels = new IcsLabels(
                t["CalFeedName", profile.LegalName],
                item => t["CalEvent_" + item.Kind, item.Title(language)],
                t["CalFeedDescription"]);
            return IcsWriter.Write(items, labels,
                item => $"{origin}/{language}/app/{item.AppPath}", DateTime.UtcNow);
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    /// <summary>The private feed address: calendar apps call it without signing in.</summary>
    public static void Map(WebApplication app) =>
        app.MapGet("/calendar/{token}.ics", async (string token, string? lang, HttpContext context, CalendarData calendars, CalendarFile file) =>
        {
            if (await calendars.FindFeedAsync(token, context.RequestAborted) is not { } tenantId) return Results.NotFound();
            var language = Cultures.IsSupported(lang) ? lang! : "en";
            var ics = await file.BuildAsync(tenantId, language, $"{context.Request.Scheme}://{context.Request.Host}", context.RequestAborted);
            if (ics is null) return Results.NotFound();
            context.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.Text(ics, ContentType);
        }).RequireRateLimiting("tools");
}
