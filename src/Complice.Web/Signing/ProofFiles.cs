using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Complice.Core.Proof;
using Complice.Core.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Net.Http.Headers;

namespace Complice.Web.Signing;

/// <summary>
/// The signature certificate, the employee's receipt and the exact text signed as files (roadmap #93), for the
/// person's page, the policy page and the signing page. The PDF opens in the browser (to print, or to show on screen
/// for a photo) and saves under its own name.
/// </summary>
public static class ProofFiles
{
    /// <summary>
    /// One signature of this business (<paramref name="acknowledgmentId"/> or <paramref name="paperSignatureId"/>) as a
    /// certificate or a receipt PDF, or (<paramref name="asText"/>) its exact text. 404 for another business's
    /// signature, another person's when <paramref name="employeeId"/> is given, and for a text that no longer hashes
    /// to the fingerprint recorded (a wrong text is never offered as the text signed).
    /// </summary>
    public static async Task<IActionResult> DownloadAsync(
        PageModel page, SignatureProofData proof, IFileStore files, IStringLocalizer t, int tenantId, int? acknowledgmentId, int? paperSignatureId,
        ProofMode mode, bool asText, int? employeeId, CancellationToken cancellationToken)
    {
        if (await proof.GetAsync(tenantId, acknowledgmentId, paperSignatureId, cancellationToken) is not { } signature
            || (employeeId is { } id && signature.Record.EmployeeId != id))
            return page.NotFound();
        if (asText) return Text(page, signature);
        if (signature.Record is { PaperFileKey: { } key, PaperFileHash: null })   // no hash kept at upload: the file as stored today
            signature = signature with { ScanSha256Today = await ScanHashAsync(files, key, cancellationToken) };
        return Pdf(page, t, [signature], mode);
    }

    /// <summary>The PDF of one or more signatures, shown in the browser and saved as "signature-{person}-{policy}-{date}.pdf".</summary>
    public static IActionResult Pdf(PageModel page, IStringLocalizer t, IReadOnlyList<ProofSignature> signatures, ProofMode mode)
    {
        var content = ProofDocument.Build(signatures, mode, SignatureProof.Words(t), CultureInfo.CurrentCulture.TwoLetterISOLanguageName, DateTime.UtcNow);
        var first = signatures[0].Record;
        var name = $"{(mode == ProofMode.Receipt ? "receipt" : "signature")}-{Slug(first.EmployeeName)}-"
            + (signatures.Count == 1 ? $"{Slug(first.TemplateCode)}-" : "")
            + $"{signatures[^1].Record.SignedUtc:yyyyMMdd}.pdf";
        return Inline(page, ProofDocument.Generate(content), "application/pdf", name);
    }

    /// <summary>The exact text as UTF-8 without a byte order mark: its SHA-256 is the fingerprint. 404 when it does not match.</summary>
    public static IActionResult Text(PageModel page, ProofSignature signature) =>
        signature.TextMatches && signature.Text.Length > 0
            ? Inline(page, ProofText.FileBytes(signature.Text), "text/plain; charset=utf-8", ProofText.FileName(signature.Fingerprint))
            : page.NotFound();

    private static FileContentResult Inline(PageModel page, byte[] bytes, string contentType, string fileName)
    {
        // Personal data: kept out of shared caches and the browser's history cache.
        page.Response.Headers.CacheControl = "no-store";
        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(fileName);
        page.Response.Headers.ContentDisposition = disposition.ToString();
        return new FileContentResult(bytes, contentType);
    }

    /// <summary>SHA-256 (hex) of the scanned sheet as stored today; null when the file is missing.</summary>
    private static async Task<string?> ScanHashAsync(IFileStore files, string key, CancellationToken cancellationToken)
    {
        await using var stream = await files.OpenReadAsync(key, cancellationToken);
        return stream is null ? null : ProofText.Hex(await SHA256.HashDataAsync(stream, cancellationToken));
    }

    /// <summary>"Marc-André Gagné" → "marc-andre-gagne", for file names.</summary>
    private static string Slug(string value)
    {
        var plain = new StringBuilder();
        foreach (var c in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            plain.Append(char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
        }
        var slug = string.Join('-', plain.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length == 0 ? "x" : slug[..Math.Min(slug.Length, 40)];
    }
}
