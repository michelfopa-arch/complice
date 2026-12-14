using System.Text;
using System.Text.Json;
using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// Adds employees from a spreadsheet (roadmap #42): upload a CSV or Excel file, see who will be added and who is
/// skipped and why, then confirm. Nothing is saved before the confirmation.
/// </summary>
// Twice the file limit: a file a little too big still gets the friendly message; a much bigger request is refused before it is read.
[RequestSizeLimit(2 * EmployeeImport.MaxBytes)]
public class EmployeeImportModel(EmployeeData employees, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "EmployeesMessage";

    [BindProperty] public IFormFile? Upload { get; set; }
    /// <summary>The people to add, as the preview showed them (JSON), sent back by the confirm button.</summary>
    [BindProperty] public string? Rows { get; set; }

    public ImportPreview? Preview { get; private set; }
    public string? FileError { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    private sealed record PendingRow(string FullName, string? Email, string? JobTitle, string Culture, DateOnly? StartedOn);

    public IActionResult OnGet() => UserClaims.TenantId(User) is null ? RedirectToPage("/App/Business", new { culture = Culture }) : Page();

    /// <summary>A file to start from, with the column names in the page's language.</summary>
    public IActionResult OnGetTemplate()
    {
        var csv = Culture == "fr"
            ? "Nom;Courriel;Langue;Poste;Date d'embauche\r\nCamille Roy;camille@exemple.ca;fr;Cuisinier;2025-03-14\r\n"
            : "Name,Email,Language,Job title,Start date\r\nAlex Martin,alex@example.ca,en,Cook,2025-03-14\r\n";
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv",
            Culture == "fr" ? "personnel.csv" : "employees.csv");
    }

    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (Upload is null || Upload.Length == 0) { FileError = t["ImportFileMissing"]; return Page(); }
        if (Upload.Length > EmployeeImport.MaxBytes) { FileError = t["ImportFileTooBig"]; return Page(); }

        using var buffer = new MemoryStream();
        await Upload.CopyToAsync(buffer, cancellationToken);
        var rows = EmployeeImport.ReadRows(buffer.ToArray(), Upload.FileName);
        Preview = await PreviewAsync(tenantId, rows, cancellationToken);
        if (Preview.Problem != ImportFileProblem.None)
        {
            FileError = t[$"ImportFile_{Preview.Problem}", EmployeeImport.MaxRows];
            Preview = null;
            return Page();
        }
        Rows = JsonSerializer.Serialize(Preview.ToAdd.Select(r => new PendingRow(r.FullName, r.Email, r.JobTitle, r.Culture, r.StartedOn)));
        return Page();
    }

    public async Task<IActionResult> OnPostImportAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });

        List<PendingRow>? pending = null;
        try { pending = JsonSerializer.Deserialize<List<PendingRow>>(Rows ?? "[]"); }
        catch (JsonException) { }
        if (pending is null || pending.Count is 0 or > EmployeeImport.MaxRows) return RedirectToPage(new { culture = Culture });

        // Checked again: the list may have changed since the preview.
        var table = pending.Select(p => new[] { p.FullName, p.Email ?? "", p.Culture, p.JobTitle ?? "", p.StartedOn?.ToString("yyyy-MM-dd") ?? "" })
            .Prepend(["name", "email", "language", "job title", "start date"]).ToList();
        var checkedAgain = await PreviewAsync(tenantId, table, cancellationToken);

        var added = 0;
        foreach (var row in checkedAgain.ToAdd)
        {
            var result = await employees.SaveAsync(tenantId, null, row.FullName, row.Email, row.JobTitle, row.Culture, row.StartedOn, cancellationToken);
            if (result.Status == SaveEmployeeStatus.Saved) added++;
        }
        TempData[MessageKey] = t["ImportDone", added].Value;
        return RedirectToPage("/App/Employees", new { culture = Culture });
    }

    private async Task<ImportPreview> PreviewAsync(int tenantId, List<string[]>? rows, CancellationToken cancellationToken)
    {
        var taken = (await employees.ListAsync(tenantId, includeArchived: true, cancellationToken))
            .Select(e => e.Email).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var profile = await business.GetAsync(tenantId, cancellationToken);
        var defaultCulture = profile?.JurisdictionCode == "QC" ? "fr" : Culture;
        return EmployeeImport.Preview(rows, taken, defaultCulture, OntarioClock.Today);
    }
}
