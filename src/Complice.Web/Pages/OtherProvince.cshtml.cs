using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages;

/// <summary>
/// "Your business is registered in Ontario. Continue on compliceontario.ca": shown instead of a business's page, or
/// after sign-in, on the other province's site (ProvinceSite). The link is built from the configured site address and
/// a local path only, so it can never lead anywhere else.
/// </summary>
public class OtherProvinceModel : PageModel
{
    [BindProperty(SupportsGet = true)] public string? To { get; set; }
    [BindProperty(SupportsGet = true)] public string? Path { get; set; }

    public string? Target { get; private set; }
    public string? Host { get; private set; }

    public IActionResult OnGet()
    {
        if (To is not ("ON" or "QC")) return NotFound();
        if (ProvinceSite.BaseUrl(HttpContext, To) is { } baseUrl)
        {
            var local = Path is { Length: > 0 } p && p[0] == '/' && !p.StartsWith("//", StringComparison.Ordinal) && !p.Contains('\\') ? p : "/";
            Target = baseUrl + local;
            Host = new Uri(baseUrl).Host;
        }
        return Page();
    }
}
