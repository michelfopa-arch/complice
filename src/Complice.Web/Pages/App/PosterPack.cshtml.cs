using Complice.Core.Posters;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The printable poster pack (roadmap #36): a cover, then one page per poster the business must display, in the page's
/// language. Like the poster list, it is free: it only points to the official downloads and shows what was recorded.
/// </summary>
public class PosterPackModel(
    BusinessData business, ObligationData obligations, PosterData posters, IStringLocalizer<SharedResource> t) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();

        var culture = Culture;
        var today = OntarioClock.Today;
        // The same rules as the Posters page: the posters whose obligations apply, each with its latest record.
        var applicable = await obligations.ForTenantAsync(tenantId, today, cancellationToken);
        var snapshot = PosterData.Snapshot(
            await posters.PostersAsync(profile.JurisdictionCode, cancellationToken),
            applicable.Select(o => o.ObligationCode),
            await posters.RecordsAsync(tenantId, cancellationToken));

        var items = PosterPackDocument.Items(snapshot.Rows, applicable, culture, StatusText);
        var labels = new PosterPackLabels
        {
            Title = t["PosterPackTitle"],
            PreparedOn = t["BinderPreparedOn", today.ToLongText()],
            HowTo = t["PosterPackHowTo"],
            Steps = [t["PosterPackStep1"], t["PosterPackStep2"], t["PosterPackStep3"], t["PosterPackStep4"]],
            NotCopies = t["PosterPackNotCopies"],
            Contents = t["PosterPackContents"],
            None = t["PostersNoneApply"],
            Why = t["PosterPackWhy"],
            Where = t["PosterPackWhere"],
            Get = t["PosterPackGet"],
            OwnDocument = t["PosterPackOwnDocument"],
            OfficialSource = t["PosterPackOfficialSource"],
            Sources = t["PosterPackSources"],
            Status = t["PosterPackStatus"],
            Disclaimer = t["BinderDisclaimer"],
            Page = t["BinderPage"],
            Of = t["BinderOf"],
        };

        var pdf = PosterPackDocument.Generate(new PosterPackContent(profile.LegalName, profile.JurisdictionName(culture), labels, items));

        // Opens in the browser's PDF viewer; saving keeps a dated file name.
        Response.Headers.ContentDisposition = $"inline; filename=\"complice-posters-{today:yyyy-MM-dd}.pdf\"";
        Response.Headers.CacheControl = "no-store";
        return File(pdf, "application/pdf");
    }

    private string StatusText(PosterRow row)
    {
        if (!row.IsPosted) return t[row.Latest is null ? "PosterNotRecorded" : "PosterTakenDown"];
        var posted = t["PosterPostedOn", row.Latest!.PostedOn!.Value.ToLongText()].Value;
        return row.Latest.Location is { } where ? $"{posted} · {t["PosterLocationShown", where]}" : posted;
    }
}
