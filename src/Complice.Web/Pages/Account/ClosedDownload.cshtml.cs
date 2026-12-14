using Complice.Core.Account;
using Complice.Core.Storage;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Complice.Web.Pages.Account;

/// <summary>
/// The link of the closing email (Director decision 2026-12-14): the owner of a closed business downloads the copy of
/// its records saved at closing, until they are deleted (AccountData.ClosedKeepDays). The token in the address is the
/// only key: no account is left to sign in with. Nothing changes on a visit, so a mail scanner opening it does no harm.
/// </summary>
[EnableRateLimiting("signing")]
public class ClosedDownloadModel(AccountData account, IFileStore files) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Token { get; set; }

    public ClosedDownload? Closed { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task OnGetAsync(CancellationToken cancellationToken) => Closed = await FindAsync(cancellationToken);

    public async Task<IActionResult> OnGetFileAsync(CancellationToken cancellationToken)
    {
        if (await FindAsync(cancellationToken) is not { } closed) return NotFound();
        if (await files.OpenReadAsync(closed.FileKey, cancellationToken) is not { } content) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return File(content, "application/zip", $"complice-records-{OntarioClock.FromUtc(closed.ClosedUtc):yyyy-MM-dd}.zip");
    }

    private async Task<ClosedDownload?> FindAsync(CancellationToken cancellationToken) =>
        await account.FindClosedDownloadAsync(Token, cancellationToken) is { } closed && await files.ExistsAsync(closed.FileKey, cancellationToken)
            ? closed
            : null;
}
