using Complice.Core.Contracts;
using Complice.Core.Storage;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// Public page a person opens from their contract link (roadmap #102): reads the PDF, initials every page, then signs
/// (drawn or typed). No account: the link's token is the only key. Under /sign/ like the policy links, so the address
/// is never cached, never indexed and its token is masked in logs. A "copy" link (the email with the signed copy) only
/// downloads the copy.
/// </summary>
[EnableRateLimiting("signing")]
public class SignContractModel(
    ContractData contracts, ContractFiles contractFiles, ContractSigningFlow flow, IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Token { get; set; } = "";
    [BindProperty(SupportsGet = true, Name = "signed")] public bool JustSigned { get; set; }

    public ContractLink? Link { get; private set; }
    public ContractCopy? Copy { get; private set; }
    public ContractSigningView? View { get; private set; }
    public string? LogoDataUrl { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>The link is usable to read and download: not past its date (a used link still downloads until then).</summary>
    public bool IsLive => Link is { } link && link.ExpiresUtc > DateTime.UtcNow;
    /// <summary>The person may sign now: an email or shown link, not used, the contract and the person still active.</summary>
    public bool CanSign => Link is { Status: "ok", Channel: not "copy" } && Copy is { Status: CopyStatus.WaitingForPerson, Head: { ArchivedUtc: null, EmployeeArchived: false } };
    /// <summary>The person signed: their copy as it stands (with their signature page), or the final signed copy.</summary>
    public bool CanDownloadCopy => IsLive && Copy?.SignatureOf(Party.Employee) is not null;
    public bool IsWithdrawn => Copy is { Head.ArchivedUtc: not null } && Copy.SignatureOf(Party.Employee) is null;

    public string PageUrl(string? handler = null) =>
        $"/{Culture}/sign/{Uri.EscapeDataString(Token)}/contract" + (handler is null ? "" : $"?handler={handler}");

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        // A signing link opens only on its business's province site (ProvinceSite): the same address there.
        if (Copy is not null && ProvinceSite.OtherSiteUrl(HttpContext, Copy.Head.JurisdictionCode) is { } site) return Redirect(site);
        return Page();
    }

    /// <summary>The original PDF, exactly as uploaded (its SHA-256 is the fingerprint shown).</summary>
    public async Task<IActionResult> OnGetFileAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (!IsLive || Copy is null) return NotFound();
        var bytes = await contractFiles.OriginalAsync(Copy.Head.FileKey, Copy.Head.FileHash, cancellationToken);
        return bytes is null ? NotFound() : ContractDownloads.Pdf(this, bytes, Copy.Head.FileName);
    }

    /// <summary>The person's copy: the original with the initials and the signature page; final once every party signed.</summary>
    public async Task<IActionResult> OnGetCopyAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (!CanDownloadCopy) return NotFound();
        var bytes = await contractFiles.CopyAsync(Copy!, SignatureProof.Words(t), Culture, cancellationToken);
        return bytes is null ? NotFound() : ContractDownloads.Pdf(this, bytes, ContractEmails.FileName(Copy!.Head.Title, Copy.Head.FullName, Copy.Head.CompletedUtc ?? DateTime.UtcNow));
    }

    /// <summary>"I initial this page" (JSON for the page's script).</summary>
    public async Task<IActionResult> OnPostInitialAsync(int page, string? method, string? dataUrl, string? strokes, string? text, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (!CanSign) return new JsonResult(new { ok = false, error = t["ContractLinkNotUsable"].Value }) { StatusCode = 409 };
        var (error, utc) = await flow.InitialAsync(Link!.TenantId, Copy!, Party.Employee, Link.EmployeeId, null, page,
            new MarkInput(method, dataUrl, strokes, text), Link.ContractTokenId, cancellationToken);
        return error is null
            ? new JsonResult(new { ok = true, page, at = OntarioClock.FromUtc(utc!.Value).ToString("HH:mm") })
            : new JsonResult(new { ok = false, error }) { StatusCode = 400 };
    }

    public async Task<IActionResult> OnPostAsync(
        bool confirmed, string? typedName, string? shownHash, string? signatureMethod, string? signatureDataUrl, string? signatureStrokes,
        CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (!CanSign) return Back();
        var refused = await flow.SignAsync(Link!.TenantId, Copy!, Party.Employee, Link.EmployeeId, null, typedName, confirmed, shownHash,
            new MarkInput(signatureMethod, signatureDataUrl, signatureStrokes, null), Culture,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), Link.ContractTokenId,
            Auth.UserClaims.TenantId(User) == Link.TenantId, SiteLinks.Origin(HttpContext, Copy!.Head.JurisdictionCode), cancellationToken);
        if (refused is { } r)
        {
            await LoadAsync(cancellationToken);
            View = View! with { Error = r.Message, ErrorOn = r.On, TypedName = typedName, Method = signatureMethod == MarkMethod.Typed ? MarkMethod.Typed : MarkMethod.Drawn };
            return Page();
        }
        return LocalRedirect(PageUrl() + "?signed=true");
    }

    // Not RedirectToPage: lowercase URLs would lowercase the token, and tokens are case-sensitive.
    private LocalRedirectResult Back() => LocalRedirect(PageUrl());

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Link = await contracts.FindLinkAsync(Token, cancellationToken);
        if (Link is null) return;
        Copy = await contracts.GetCopyAsync(Link.TenantId, Link.ContractSignerId, cancellationToken);
        if (Copy is null) return;
        LogoDataUrl = await LogoFile.DataUrlAsync(files, Copy.Head.LogoFileKey, Copy.Head.LogoContentType, cancellationToken);
        View = new ContractSigningView(Copy, Party.Employee, Culture, PageUrl("File"), PageUrl("Initial"), PageUrl(), CanDownloadCopy ? PageUrl("Copy") : null, Copy.Head.FullName);
    }
}
