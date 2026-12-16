using Complice.Core.Policies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Net.Http.Headers;

namespace Complice.Web.Signing;

/// <summary>
/// Serves the PDF of an own policy (roadmap item 109) to the PDF.js viewer and the "Open the PDF" link: inline, under its own
/// name, never cached. 404 when the file is missing or no longer has the fingerprint recorded at upload.
/// </summary>
public static class PolicyFiles
{
    public static async Task<IActionResult> InlineAsync(PageModel page, OwnPolicyFiles files, PolicyPdf pdf, CancellationToken cancellationToken)
    {
        if (await files.ReadAsync(pdf, cancellationToken) is not { } bytes) return page.NotFound();
        return Inline(page, bytes, pdf.FileName);
    }

    public static FileContentResult Inline(PageModel page, byte[] bytes, string fileName)
    {
        page.Response.Headers.CacheControl = "no-store";
        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(fileName);
        page.Response.Headers.ContentDisposition = disposition.ToString();
        return new FileContentResult(bytes, "application/pdf");
    }
}
