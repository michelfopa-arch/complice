using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages;

/// <summary>
/// The page shown for an address that does not exist (404), too many requests (429) or a crash (500), in the
/// visitor's language (roadmap #20). The status code stays as it was; the error itself is logged and emailed
/// (roadmap #19), so the page shows no technical detail.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    /// <summary>The short code of the crash (E-XXXXXX), the same one the error log keeps (roadmap #43).</summary>
    public string? Reference { get; private set; }
    /// <summary>The address that failed, for the "Report this problem" link.</summary>
    public string? FailedPath { get; private set; }
    public int StatusCode { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public string TitleKey => StatusCode switch { 404 => "ErrorNotFoundTitle", 429 => "ErrorTooManyTitle", _ => "ErrorTitle" };
    public string TextKey => StatusCode switch { 404 => "ErrorNotFoundText", 429 => "ErrorTooManyText", _ => "ErrorText" };

    public void OnGet() => Prepare();

    // A failed form post is shown the same page.
    public void OnPost() => Prepare();

    private void Prepare()
    {
        StatusCode = Response.StatusCode is >= 400 and < 600 ? Response.StatusCode : 500;
        // Opened directly (/en/error): nothing went wrong, but say "not found" rather than "error".
        if (HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodeReExecuteFeature>() is null
            && HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>() is null)
        {
            StatusCode = 404;
            Response.StatusCode = 404;
        }
        var crash = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        if (StatusCode >= 500 && crash?.Error is not null) Reference = Complice.Core.Monitoring.ErrorReference.Of(crash.Error);
        FailedPath = crash?.Path
            ?? HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodeReExecuteFeature>()?.OriginalPath;
    }
}
