using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Complice.Web.Signing;

/// <summary>Contract PDFs (roadmap #102): opened in the browser, saved under their own name, never kept in a cache.</summary>
public static class ContractDownloads
{
    public static IActionResult Pdf(Microsoft.AspNetCore.Mvc.RazorPages.PageModel page, byte[] bytes, string fileName)
    {
        page.Response.Headers.CacheControl = "no-store";
        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? fileName : fileName + ".pdf");
        page.Response.Headers.ContentDisposition = disposition.ToString();
        return new FileContentResult(bytes, "application/pdf");
    }
}
