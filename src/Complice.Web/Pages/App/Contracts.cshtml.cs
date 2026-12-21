using Complice.Core.Billing;
using Complice.Core.Contracts;
using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The business's own contracts (roadmap #102): the list with "X of Y signed", and the upload of a new one (a PDF, a
/// title, the staff who sign it). Complice keeps the file exactly as uploaded and never looks at what it says.
/// </summary>
// Security review L9: a request well above the contract PDF limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(Complice.Core.Contracts.ContractPdf.MaxBytes + 1024 * 1024)]
public class ContractsModel(
    ContractData contracts, ContractFiles contractFiles, EmployeeData employees, BusinessData business, BillingData billing,
    IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "ContractsMessage";

    [BindProperty] public string? Title { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public IFormFile? Pdf { get; set; }
    [BindProperty] public List<int> EmployeeIds { get; set; } = [];
    [BindProperty(SupportsGet = true, Name = "archived")] public bool ShowArchived { get; set; }

    public IReadOnlyList<ContractSummary> Contracts { get; private set; } = [];
    public IReadOnlyList<Employee> Staff { get; private set; } = [];
    public bool HasPaidFeatures { get; private set; }
    public bool CanManage { get; private set; }
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!CanManage) return Forbid();
        if (!HasPaidFeatures)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredContracts"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }

        Title = Title?.Trim();
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        if (string.IsNullOrEmpty(Title)) ModelState.AddModelError(nameof(Title), t["ContractTitleRequired"]);
        else if (Title.Length > 200) ModelState.AddModelError(nameof(Title), t["ContractTitleTooLong", 200]);
        if (Description is { Length: > 1000 }) ModelState.AddModelError(nameof(Description), t["ContractDescriptionTooLong", 1000]);
        var active = Staff.Where(s => !s.IsArchived).Select(s => s.EmployeeId).ToHashSet();
        EmployeeIds = EmployeeIds.Distinct().Where(active.Contains).ToList();
        if (EmployeeIds.Count == 0) ModelState.AddModelError(nameof(EmployeeIds), t["ContractSignersRequired"]);

        byte[]? bytes = null;
        ContractPdfCheck? check = null;
        if (Pdf is not { Length: > 0 })
            ModelState.AddModelError(nameof(Pdf), t[ContractPdf.MessageKey(ContractPdfStatus.Empty)]);
        else if (Pdf.Length > ContractPdf.MaxBytes)
            ModelState.AddModelError(nameof(Pdf), t[ContractPdf.MessageKey(ContractPdfStatus.TooLarge)]);
        else
        {
            using var buffer = new MemoryStream();
            await Pdf.CopyToAsync(buffer, cancellationToken);
            bytes = buffer.ToArray();
            check = ContractPdf.Inspect(bytes, Pdf.FileName);
            if (!check.IsOk) ModelState.AddModelError(nameof(Pdf), t[ContractPdf.MessageKey(check.Status)]);
        }
        if (!ModelState.IsValid || bytes is null || check is null) return Page();

        var tenantId = UserClaims.TenantId(User)!.Value;
        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        var key = await contractFiles.SaveOriginalAsync(profile.PublicId, bytes, cancellationToken);
        var (result, contractId) = await contracts.CreateAsync(tenantId, UserClaims.UserId(User),
            new NewContract(Title!, Description, key, CleanName(Pdf!.FileName), bytes.Length, check.PageCount, check.Sha256!, EmployeeIds),
            cancellationToken);
        if (result != ContractResult.Ok || contractId is null)
        {
            await contractFiles.DeleteAsync(key, cancellationToken);
            if (result == ContractResult.PlanRequired)
            {
                TempData[BillingModel.MessageKey] = t["PlanRequiredContracts"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            }
            ModelState.AddModelError(nameof(EmployeeIds), t["ContractSignersRequired"]);
            return Page();
        }
        TempData[ContractModel.MessageKey] = t["ContractUploaded"].Value;
        return RedirectToPage("/App/Contract", new { culture = Culture, id = contractId });
    }

    /// <summary>The file's own name, without a path, at most 200 characters, ending in .pdf.</summary>
    public static string CleanName(string? name)
    {
        var plain = Path.GetFileName((name ?? "").Replace('\\', '/').Split('/')[^1]).Trim();
        if (plain.Length == 0) plain = "contract.pdf";
        if (!plain.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) plain += ".pdf";
        return plain.Length > 200 ? plain[^200..] : plain;
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        HasPaidFeatures = (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;
        CanManage = !UserClaims.IsClient(User);
        Contracts = await contracts.ListAsync(tenantId, ShowArchived, cancellationToken);
        Staff = (await employees.ListAsync(tenantId, cancellationToken: cancellationToken)).Where(e => !e.IsArchived).OrderBy(e => e.FullName).ToList();
        return null;
    }
}
