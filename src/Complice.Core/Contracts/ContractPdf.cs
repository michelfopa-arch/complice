using System.Security.Cryptography;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Exceptions;

namespace Complice.Core.Contracts;

/// <summary>Why an uploaded contract was refused, or <see cref="Ok"/>.</summary>
public enum ContractPdfStatus { Ok, Empty, WordFile, NotPdf, TooLarge, Encrypted, TooManyPages, Unreadable }

/// <summary>One page as a reader sees it: its size in points (rotation applied) and its rotation.</summary>
public sealed record ContractPage(int Number, double Width, double Height, int Rotation);

/// <summary>What the upload check found. <see cref="Sha256"/>: the fingerprint of the file exactly as uploaded.</summary>
public sealed record ContractPdfCheck(ContractPdfStatus Status, int PageCount = 0, byte[]? Sha256 = null, IReadOnlyList<ContractPage>? Pages = null)
{
    public bool IsOk => Status == ContractPdfStatus.Ok;
}

/// <summary>
/// The rules for a contract a business uploads to have it signed (roadmap #102): a PDF only (the type read from the
/// file's first bytes, never its name), at most 10 MB and 50 pages, not protected by a password or encrypted, and
/// readable by both PDF libraries Complice uses (PdfPig, Apache-2.0, to read it; qpdf through QuestPDF to build the
/// signed copy). A Word file is named as such so the page can say how to save it as PDF. The file is never changed.
/// </summary>
public static class ContractPdf
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const int MaxPages = 50;
    public const string Accept = ".pdf,application/pdf";

    /// <summary>Checks an uploaded file. <paramref name="fileName"/> only helps recognise a Word file.</summary>
    public static ContractPdfCheck Inspect(byte[] content, string? fileName = null)
    {
        if (content.Length == 0) return new(ContractPdfStatus.Empty);
        var extension = Path.GetExtension(fileName ?? "").ToLowerInvariant();
        if (!HasPdfHeader(content))
        {
            // .doc (OLE compound file) or .docx (a ZIP), or a name that says Word.
            var ole = content.AsSpan().StartsWith(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 });
            var zip = content.AsSpan().StartsWith("PK\u0003\u0004"u8);
            return new(ole || zip || extension is ".doc" or ".docx" or ".odt" or ".rtf" ? ContractPdfStatus.WordFile : ContractPdfStatus.NotPdf);
        }
        if (content.Length > MaxBytes) return new(ContractPdfStatus.TooLarge);

        List<ContractPage> pages;
        try
        {
            using var document = PdfDocument.Open(content);
            if (document.IsEncrypted) return new(ContractPdfStatus.Encrypted);
            if (document.NumberOfPages > MaxPages) return new(ContractPdfStatus.TooManyPages, document.NumberOfPages);
            if (document.NumberOfPages < 1) return new(ContractPdfStatus.Unreadable);
            pages = [];
            for (var i = 1; i <= document.NumberOfPages; i++)
            {
                var page = document.GetPage(i);
                pages.Add(new ContractPage(i, page.Width, page.Height, page.Rotation.Value));
            }
        }
        catch (PdfDocumentEncryptedException)
        {
            return new(ContractPdfStatus.Encrypted);
        }
        catch (Exception)
        {
            return new(ContractPdfStatus.Unreadable);
        }

        // The signed copy is built with qpdf: a file it cannot read would fail only after everyone signed.
        if (!SignedCopy.CanProcess(content)) return new(ContractPdfStatus.Unreadable);
        return new(ContractPdfStatus.Ok, pages.Count, SHA256.HashData(content), pages);
    }

    /// <summary>The pages of a PDF already checked (sizes for the initials stamped on the signed copy).</summary>
    public static IReadOnlyList<ContractPage> Pages(byte[] content)
    {
        using var document = PdfDocument.Open(content);
        return Enumerable.Range(1, document.NumberOfPages)
            .Select(i => document.GetPage(i))
            .Select(p => new ContractPage(p.Number, p.Width, p.Height, p.Rotation.Value))
            .ToList();
    }

    /// <summary>The text of each page, for tests and checks (never shown or judged).</summary>
    public static IReadOnlyList<string> PageTexts(byte[] content)
    {
        using var document = PdfDocument.Open(content);
        return document.GetPages().Select(p => p.Text).ToList();
    }

    /// <summary>"%PDF-" within the first 1,024 bytes, as PDF readers accept it.</summary>
    public static bool HasPdfHeader(ReadOnlySpan<byte> content) =>
        content[..Math.Min(content.Length, 1024)].IndexOf("%PDF-"u8) >= 0;

    /// <summary>The text key of the message for a refusal.</summary>
    public static string MessageKey(ContractPdfStatus status) => "ContractUpload_" + status;
}
