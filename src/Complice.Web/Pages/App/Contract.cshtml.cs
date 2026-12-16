using Complice.Core.Contracts;
using Complice.Core.Email;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>A copy on the contract page, with the drawn signatures to show (data URLs) when there are any.</summary>
public sealed record ContractCopyView(ContractCopyRow Row, string? PersonMark, string? EmployerMark);

/// <summary>
/// One contract (roadmap #102): each person's copy and where it stands ("waiting for Léa", "waiting for your
/// countersignature", "signed by all"), the links to send or show, the countersignature, the files to download, and
/// archiving. Complice never comments on the content.
/// </summary>
public class ContractModel(
    ContractData contracts, ContractFiles contractFiles, BusinessData business, OutboxSignal outbox, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "ContractMessage";

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public int Signer { get; set; }

    public ContractDetail? Contract { get; private set; }
    public IReadOnlyList<ContractCopyView> Copies { get; private set; } = [];
    public ShownSigningLink? ShownLink { get; private set; }
    public string? Message { get; private set; }
    public bool CanManage { get; private set; }
    public string Culture => Cultures.Current(HttpContext);
    /// <summary>People still to sign who have an email address: "Email the links" goes to them.</summary>
    public int ToEmail => Copies.Count(c => c.Row is { EmployeeSignedUtc: null, Email: not null, EmployeeArchived: false });

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    /// <summary>The original PDF, exactly as uploaded.</summary>
    public async Task<IActionResult> OnGetFileAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var bytes = await contractFiles.OriginalAsync(Contract!.FileKey, Contract.FileHash, cancellationToken);
        return bytes is null ? NotFound() : ContractDownloads.Pdf(this, bytes, Contract.FileName);
    }

    /// <summary>One person's copy: the signed copy kept at completion, or the copy as it stands.</summary>
    public async Task<IActionResult> OnGetCopyAsync(int signer, CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (Copies.FirstOrDefault(c => c.Row.ContractSignerId == signer) is not { Row.EmployeeSignedUtc: not null } row) return NotFound();
        var copy = await contracts.GetCopyAsync(UserClaims.TenantId(User)!.Value, signer, cancellationToken);
        if (copy is null) return NotFound();
        var bytes = await contractFiles.CopyAsync(copy, SignatureProof.Words(t), Culture, cancellationToken);
        return bytes is null ? NotFound()
            : ContractDownloads.Pdf(this, bytes, ContractEmails.FileName(copy.Head.Title, copy.Head.FullName, copy.Head.CompletedUtc ?? DateTime.UtcNow));
    }

    /// <summary>Emails a signing link to each person still to sign who has an email address.</summary>
    public async Task<IActionResult> OnPostSendAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!CanManage || Contract!.ArchivedUtc is not null) return Back();
        var tenantId = UserClaims.TenantId(User)!.Value;
        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        var origin = SiteLinks.Origin(HttpContext, profile.JurisdictionCode);
        var requests = Copies.Where(c => c.Row is { EmployeeSignedUtc: null, Email: not null, EmployeeArchived: false }).Select(c =>
        {
            var token = Core.Auth.LoginCodes.GenerateLinkToken();
            var (subject, html, text) = ContractEmails.Request(t, c.Row.PreferredCulture, profile.JurisdictionCode, profile.LegalName, c.Row.FullName,
                Contract.Title, Contract.PageCount, ContractEmails.Link(origin, c.Row.PreferredCulture, token), reminder: false);
            return new ContractLinkRequest(c.Row.ContractSignerId, token, subject, html, text);
        }).ToList();
        if (requests.Count == 0) return Back();
        var (result, queued) = await contracts.SendLinksAsync(tenantId, UserClaims.UserId(User), Id, requests, cancellationToken);
        if (result == ContractResult.PlanRequired)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredContracts"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }
        if (queued > 0) outbox.Notify();
        TempData[MessageKey] = t["ContractLinksSent", queued].Value;
        return Back();
    }

    /// <summary>One person's link, shown with its QR code on this answer only (the token is never stored).</summary>
    public async Task<IActionResult> OnPostLinkAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!CanManage || Contract!.ArchivedUtc is not null
            || Copies.FirstOrDefault(c => c.Row.ContractSignerId == Signer) is not { Row: { EmployeeSignedUtc: null, EmployeeArchived: false } row })
            return Back();
        var tenantId = UserClaims.TenantId(User)!.Value;
        var token = Core.Auth.LoginCodes.GenerateLinkToken();
        var (result, expires) = await contracts.CreateLinkAsync(tenantId, UserClaims.UserId(User), Signer, token, cancellationToken);
        if (result != ContractResult.Ok || expires is null) return Back();
        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        ShownLink = ShownSigningLink.For(row.EmployeeId, row.FullName,
            ContractEmails.Link(SiteLinks.Origin(HttpContext, profile.JurisdictionCode), row.PreferredCulture, token), expires.Value);
        // The page holds a secret: do not keep it in caches or history.
        Response.Headers.CacheControl = "no-store";
        return Page();
    }

    public async Task<IActionResult> OnPostArchiveAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (!CanManage) return Back();
        await contracts.ArchiveAsync(UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Id, cancellationToken);
        TempData[ContractsModel.MessageKey] = t["ContractArchived", Contract!.Title].Value;
        return RedirectToPage("/App/Contracts", new { culture = Culture });
    }

    private IActionResult Back() => RedirectToPage(new { culture = Culture, id = Id });

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Contract = await contracts.GetAsync(tenantId, Id, cancellationToken);
        if (Contract is null) return NotFound();
        CanManage = !UserClaims.IsClient(User);
        var rows = await contracts.CopiesAsync(tenantId, Id, cancellationToken: cancellationToken);
        var views = new List<ContractCopyView>();
        foreach (var row in rows.OrderBy(r => r.FullName))
        {
            string? person = null, employer = null;
            if (row.EmployeeMethod == MarkMethod.Drawn || row.EmployerMethod == MarkMethod.Drawn)
            {
                var copy = await contracts.GetCopyAsync(tenantId, row.ContractSignerId, cancellationToken);
                person = await MarkAsync(copy?.SignatureOf(Party.Employee), cancellationToken);
                employer = await MarkAsync(copy?.SignatureOf(Party.Employer), cancellationToken);
            }
            views.Add(new ContractCopyView(row, person, employer));
        }
        Copies = views;
        return null;
    }

    private async Task<string?> MarkAsync(ContractPartySignature? signature, CancellationToken cancellationToken) =>
        signature?.MarkFileKey is { } key && await contractFiles.ReadAsync(key, cancellationToken) is { } png
            ? "data:image/png;base64," + Convert.ToBase64String(png)
            : null;
}
