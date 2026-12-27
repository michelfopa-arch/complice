using Complice.Core.Privacy;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The confidentiality incident register (roadmap #32). Québec's private-sector privacy law, as amended by Law 25,
/// asks every business to keep one; it is free on every plan. Entries hold a reference, no names, and only the owner
/// sees them. Open to Ontario businesses too, as good practice, with Québec wording only for Québec businesses.
/// </summary>
public class IncidentsModel(IncidentData incidents, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "IncidentsMessage";

    [BindProperty] public int? IncidentId { get; set; }
    [BindProperty] public string? Reference { get; set; }
    [BindProperty] public DateOnly? OccurredOn { get; set; }
    [BindProperty] public DateOnly? DiscoveredOn { get; set; }
    [BindProperty] public string? Circumstances { get; set; }
    [BindProperty] public string? InformationKinds { get; set; }
    [BindProperty] public int? PeopleCount { get; set; }
    [BindProperty] public string? SeriousRisk { get; set; }
    [BindProperty] public DateOnly? CaiNotifiedOn { get; set; }
    [BindProperty] public DateOnly? PeopleNotifiedOn { get; set; }
    [BindProperty] public string? Measures { get; set; }
    [BindProperty] public string? RiskReasons { get; set; }
    [BindProperty] public string? PublicNotice { get; set; }

    public bool IsOwner => UserClaims.IsOwner(User);
    public bool IsQuebec { get; private set; }
    public IReadOnlyList<PrivacyIncident> Incidents { get; private set; } = [];
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        await LoadAsync(tenantId, cancellationToken);
        DiscoveredOn = Today;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    /// <summary>Records an incident, or updates one (<see cref="IncidentId"/> set).</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (DiscoveredOn is not { } discovered)
        {
            Error = t["IncidentDatesInvalid"].Value;
            await LoadAsync(tenantId, cancellationToken);
            return Page();
        }
        var input = new PrivacyIncidentInput(Reference ?? "", OccurredOn, discovered, Circumstances ?? "", InformationKinds ?? "",
            PeopleCount, ParseRisk(SeriousRisk), CaiNotifiedOn, PeopleNotifiedOn, Measures, RiskReasons, PublicNotice);
        var result = await incidents.SaveAsync(tenantId, UserClaims.UserId(User), IncidentId, input, cancellationToken);
        if (result.Status == SaveIncidentStatus.Saved)
        {
            TempData[MessageKey] = t[IncidentId is null ? "IncidentRecorded" : "IncidentSaved", Reference!.Trim()].Value;
            return RedirectToPage(null, null, new { culture = Culture }, $"incident-{result.PrivacyIncidentId}");
        }
        Error = t[result.Status switch
        {
            SaveIncidentStatus.OwnerRequired => "IncidentOwnerOnly",
            SaveIncidentStatus.ReferenceRequired => "CaseReferenceRequired",
            SaveIncidentStatus.DetailsRequired => "IncidentDetailsRequired",
            SaveIncidentStatus.NotFound => "IncidentNotFound",
            _ => "IncidentDatesInvalid",
        }].Value;
        await LoadAsync(tenantId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int incidentId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var deleted = await incidents.DeleteAsync(tenantId, UserClaims.UserId(User), incidentId, cancellationToken);
        TempData[MessageKey] = t[deleted ? "IncidentDeleted" : "IncidentNotFound"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>The entry with what the owner just typed, so that a refused correction loses nothing.</summary>
    public PrivacyIncident Typed(PrivacyIncident saved) => saved with
    {
        Reference = Reference ?? "", OccurredOn = Date(OccurredOn), DiscoveredOn = Date(DiscoveredOn) ?? saved.DiscoveredOn,
        Circumstances = Circumstances ?? "", InformationKinds = InformationKinds ?? "", PeopleCount = PeopleCount,
        SeriousRisk = ParseRisk(SeriousRisk), RiskReasons = RiskReasons, CaiNotifiedOn = Date(CaiNotifiedOn),
        PeopleNotifiedOn = Date(PeopleNotifiedOn), PublicNotice = PublicNotice, Measures = Measures,
    };

    private static DateTime? Date(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);

    /// <summary>"yes", "no", or anything else for not assessed yet.</summary>
    public static bool? ParseRisk(string? value) => value switch { "yes" => true, "no" => false, _ => null };

    private async Task LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        IsQuebec = (await business.GetAsync(tenantId, cancellationToken))?.JurisdictionCode == "QC";
        Incidents = IsOwner ? await incidents.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken) : [];
    }
}
