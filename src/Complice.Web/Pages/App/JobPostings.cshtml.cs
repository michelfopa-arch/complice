using Complice.Core.Hiring;
using Complice.Core.Tenants;
using Complice.Core.Tools;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The Ontario job posting builder (roadmap #121): the owner fills a short form; the page lists the items Ontario's
/// rules for publicly advertised job postings name (ESA Part III.1, O. Reg. 476/24), says which ones the text
/// includes, warns when the pay range is wider than the limit or an answer is missing, and writes the posting in
/// English and French (copy or PDF). A tool, not a review: it never says a posting complies. Ontario businesses only;
/// free on every plan. Postings are saved per business to reuse.
/// </summary>
public class JobPostingsModel(JobPostingData postings, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "JobPostingsMessage";

    [BindProperty] public int? JobPostingId { get; set; }
    [BindProperty] public string? Title { get; set; }
    [BindProperty] public string? Duties { get; set; }
    [BindProperty] public string? Qualifications { get; set; }
    [BindProperty] public decimal? PayMin { get; set; }
    [BindProperty] public decimal? PayMax { get; set; }
    [BindProperty] public PayPeriod PayPeriod { get; set; } = PayPeriod.Hour;
    [BindProperty] public decimal? HoursPerWeek { get; set; }
    [BindProperty] public string? ExistingVacancy { get; set; }
    [BindProperty] public string? UsesAi { get; set; }
    [BindProperty] public int? EmployeeCount { get; set; }

    public IReadOnlyList<SavedJobPosting> Saved { get; private set; } = [];
    public PostingAssessment? Assessment { get; private set; }
    public string? TextEn { get; private set; }
    public string? TextFr { get; private set; }
    /// <summary>The business profile's headcount band ("n25_49"), shown as a hint and used when no count is typed.</summary>
    public string? HeadcountBand { get; private set; }
    public bool CountFromProfile { get; private set; }
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await LoadAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        Message = TempData[MessageKey] as string;

        if (id is not null)
        {
            if (Saved.FirstOrDefault(p => p.JobPostingId == id) is not { } saved) return NotFound();
            Fill(saved);
            Build();
        }
        else
        {
            // A new posting starts from the business profile's answer on AI in hiring.
            var ai = profile.Answers.GetValueOrDefault("ai_hiring");
            UsesAi = ai is "yes" or "no" ? ai : null;
        }
        return Page();
    }

    /// <summary>Shows the checklist and the text for what is typed, without saving.</summary>
    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await LoadAsync(tenantId, cancellationToken) is null) return NotFound();
        Build();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await LoadAsync(tenantId, cancellationToken) is null) return NotFound();
        Build();
        if (Assessment!.Errors.Count > 0) return Page();

        var result = await postings.SaveAsync(tenantId, UserClaims.UserId(User), JobPostingId, Input(), cancellationToken);
        if (result.Status == SaveJobPostingStatus.Saved)
        {
            TempData[MessageKey] = t["JobPostSaved", Title!.Trim()].Value;
            return RedirectToPage(null, null, new { culture = Culture, id = result.JobPostingId }, "result");
        }
        Error = t[result.Status switch
        {
            SaveJobPostingStatus.TitleRequired => "JobPostErr_title_required",
            SaveJobPostingStatus.PayInvalid => "JobPostErr_pay_invalid",
            SaveJobPostingStatus.NotFound => "JobPostNotFound",
            _ => "JobPostNotAllowed",
        }].Value;
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int jobPostingId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var deleted = await postings.DeleteAsync(tenantId, UserClaims.UserId(User), jobPostingId, cancellationToken);
        TempData[MessageKey] = t[deleted ? "JobPostDeleted" : "JobPostNotFound"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    /// <summary>The posting text as a PDF, in English or French, from what is typed (nothing saved).</summary>
    public async Task<IActionResult> OnPostPdfAsync(string? lang, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await LoadAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        Build();
        if (Assessment!.Errors.Count > 0) return Page();

        var language = lang == "fr" ? "fr" : "en";
        var footer = Localized(language, "JobPostPdfFooter", OntarioClock.Today.ToLongText(language));
        var pdf = JobPostingPdf.Generate(profile.LegalName, language == "fr" ? TextFr! : TextEn!, footer);
        Response.Headers.ContentDisposition = $"inline; filename=\"job-posting-{language}-{OntarioClock.Today:yyyy-MM-dd}.pdf\"";
        Response.Headers.CacheControl = "no-store";
        return File(pdf, "application/pdf");
    }

    public JobPostingInput Input() => new()
    {
        Title = Title?.Trim() ?? "",
        Duties = Duties?.Trim() ?? "",
        Qualifications = string.IsNullOrWhiteSpace(Qualifications) ? null : Qualifications.Trim(),
        PayMin = PayMin,
        PayMax = PayMax,
        PayPeriod = PayPeriod,
        HoursPerWeek = PayPeriod == PayPeriod.Hour ? HoursPerWeek : null,
        ExistingVacancy = YesNo(ExistingVacancy),
        UsesAi = YesNo(UsesAi),
        EmployeeCount = EmployeeCount,
    };

    public static bool? YesNo(string? value) => value switch { "yes" => true, "no" => false, _ => null };

    private static string? YesNo(bool? value) => value switch { true => "yes", false => "no", _ => null };

    private void Fill(SavedJobPosting saved)
    {
        JobPostingId = saved.JobPostingId;
        Title = saved.Title;
        Duties = saved.Duties;
        Qualifications = saved.Qualifications;
        PayMin = saved.PayMin;
        PayMax = saved.PayMax;
        PayPeriod = JobPostingData.ParsePeriod(saved.PayPeriod);
        HoursPerWeek = saved.HoursPerWeek;
        ExistingVacancy = YesNo(saved.ExistingVacancy);
        UsesAi = YesNo(saved.UsesAi);
        EmployeeCount = saved.EmployeeCount;
    }

    private void Build()
    {
        var input = Input();
        // No count typed: the profile's headcount band tells on which side of 25 the business is.
        if (input.EmployeeCount is null && JobPostingBuilder.EmployeesFromBand(HeadcountBand) is { } fromBand)
        {
            input = input with { EmployeeCount = fromBand };
            CountFromProfile = true;
        }
        Assessment = JobPostingBuilder.Assess(input);
        TextEn = JobPostingBuilder.Compose(input, "en");
        TextFr = JobPostingBuilder.Compose(input, "fr");
    }

    private string Localized(string language, string key, params object[] args)
    {
        var before = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
            return t[key, args].Value;
        }
        finally { System.Globalization.CultureInfo.CurrentUICulture = before; }
    }

    /// <summary>The business, when it is an Ontario business; null otherwise (the page answers 404).</summary>
    private async Task<BusinessProfile?> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null || profile.JurisdictionCode != "ON") return null;
        HeadcountBand = profile.Answers.GetValueOrDefault("headcount");
        Saved = await postings.ListAsync(tenantId, UserClaims.UserId(User), cancellationToken);
        return profile;
    }
}
