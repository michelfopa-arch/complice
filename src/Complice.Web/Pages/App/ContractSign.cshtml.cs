using Complice.Core.Contracts;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The employer's countersignature on one person's copy (roadmap #102), once the person signed: initial every page and
/// sign, the same way. The last signature completes the copy: the signed copy is kept and emailed to the two parties.
/// </summary>
public class ContractSignModel(ContractData contracts, ContractSigningFlow flow, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }

    public ContractCopy? Copy { get; private set; }
    public ContractSigningView? View { get; private set; }
    public string Culture => Cultures.Current(HttpContext);
    private string PageUrl(string? handler = null) => $"/{Culture}/app/contractsign/{Id}" + (handler is null ? "" : $"?handler={handler}");

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        return Page();
    }

    /// <summary>The original PDF, exactly as uploaded.</summary>
    public async Task<IActionResult> OnGetFileAsync([FromServices] ContractFiles files, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var bytes = await files.OriginalAsync(Copy!.Head.FileKey, Copy.Head.FileHash, cancellationToken);
        return bytes is null ? NotFound() : ContractDownloads.Pdf(this, bytes, Copy.Head.FileName);
    }

    public async Task<IActionResult> OnPostInitialAsync(int page, string? method, string? dataUrl, string? strokes, string? text, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var (error, utc) = await flow.InitialAsync(UserClaims.TenantId(User)!.Value, Copy!, Party.Employer, null, UserClaims.UserId(User), page,
            new MarkInput(method, dataUrl, strokes, text), null, cancellationToken);
        return error is null
            ? new JsonResult(new { ok = true, page, at = OntarioClock.FromUtc(utc!.Value).ToString("HH:mm") })
            : new JsonResult(new { ok = false, error }) { StatusCode = 400 };
    }

    public async Task<IActionResult> OnPostAsync(
        bool confirmed, string? typedName, string? shownHash, string? signatureMethod, string? signatureDataUrl, string? signatureStrokes,
        CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var tenantId = UserClaims.TenantId(User)!.Value;
        var refused = await flow.SignAsync(tenantId, Copy!, Party.Employer, null, UserClaims.UserId(User), typedName, confirmed, shownHash,
            new MarkInput(signatureMethod, signatureDataUrl, signatureStrokes, null), Culture,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), null, true,
            SiteLinks.Origin(HttpContext, Copy!.Head.JurisdictionCode), cancellationToken);
        if (refused is { } r)
        {
            await LoadAsync(cancellationToken);
            View = View! with { Error = r.Message, ErrorOn = r.On, TypedName = typedName, Method = signatureMethod == MarkMethod.Typed ? MarkMethod.Typed : MarkMethod.Drawn };
            return Page();
        }
        TempData[ContractModel.MessageKey] = t["ContractCountersigned", Copy.Head.FullName].Value;
        return RedirectToPage("/App/Contract", new { culture = Culture, id = Copy.Head.ContractId });
    }

    /// <summary>Loads the copy; sends back to the contract page when it is not the employer's turn.</summary>
    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (UserClaims.IsClient(User)) return Forbid();
        Copy = await contracts.GetCopyAsync(tenantId, Id, cancellationToken);
        if (Copy is null) return NotFound();
        if (Copy.Turn != Party.Employer || Copy.Head.ArchivedUtc is not null)
            return RedirectToPage("/App/Contract", new { culture = Culture, id = Copy.Head.ContractId });
        View = new ContractSigningView(Copy, Party.Employer, Culture, PageUrl("File"), PageUrl("Initial"), PageUrl(), null, User.Identity?.Name ?? "");
        return null;
    }
}
