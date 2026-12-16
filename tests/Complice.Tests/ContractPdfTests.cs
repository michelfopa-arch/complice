using System.Security.Cryptography;
using System.Text;
using Complice.Core.Contracts;
using Complice.Core.Proof;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Complice.Tests;

/// <summary>
/// Contracts signed like policies (roadmap #102): the upload rules, drawn and typed marks, and the signed copy (the
/// original's pages kept, initials stamped, a signature page appended). The test PDFs are made here with QuestPDF.
/// </summary>
public class ContractPdfTests
{
    static ContractPdfTests() => QuestPDF.Settings.License = LicenseType.Community;

    /// <summary>A small contract of <paramref name="pages"/> pages, each with its own words.</summary>
    public static byte[] SamplePdf(int pages = 3, PageSize? size = null) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(size ?? PageSizes.Letter);
            page.Margin(50);
            page.Content().Column(column =>
            {
                for (var i = 1; i <= pages; i++)
                {
                    if (i > 1) column.Item().PageBreak();
                    column.Item().Text($"Sample agreement page {i}").FontSize(14);
                    column.Item().Text("The parties agree to the terms written here.");
                }
            });
        })).GeneratePdf();

    /// <summary>A small PNG drawn by QuestPDF, standing for a drawn signature.</summary>
    public static byte[] SamplePng() =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(new PageSize(120, 40));
            page.Content().Text("Sig").FontSize(20);
        })).GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 72 }).First();

    public static string Strokes(int points, double span) =>
        "[{\"points\":[" + string.Join(",", Enumerable.Range(0, points).Select(i =>
            $"{{\"x\":{(points == 1 ? 0 : span * i / (points - 1)).ToString(System.Globalization.CultureInfo.InvariantCulture)},\"y\":5,\"time\":{i}}}")) + "]}]";

    private static readonly ProofWords Words = (key, arguments) =>
        arguments.Length == 0 ? key : key + "(" + string.Join(",", arguments) + ")";

    [Fact]
    public void A_good_PDF_passes_with_its_pages_and_fingerprint()
    {
        var pdf = SamplePdf(3);
        var check = ContractPdf.Inspect(pdf, "contract.pdf");
        Assert.Equal(ContractPdfStatus.Ok, check.Status);
        Assert.Equal(3, check.PageCount);
        Assert.Equal(SHA256.HashData(pdf), check.Sha256);
        Assert.All(check.Pages!, p => Assert.Equal(612, p.Width, 1));
    }

    [Fact]
    public void An_empty_file_is_refused() =>
        Assert.Equal(ContractPdfStatus.Empty, ContractPdf.Inspect([], "x.pdf").Status);

    [Theory]
    [InlineData("contract.docx")]
    [InlineData("contract.doc")]
    public void A_Word_file_is_named_as_such_even_with_a_pdf_name(string name)
    {
        var zip = "PK\u0003\u0004 not really a docx"u8.ToArray();
        var ole = new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0, 0 };
        Assert.Equal(ContractPdfStatus.WordFile, ContractPdf.Inspect(zip, "renamed.pdf").Status);
        Assert.Equal(ContractPdfStatus.WordFile, ContractPdf.Inspect(ole, "renamed.pdf").Status);
        Assert.Equal(ContractPdfStatus.WordFile, ContractPdf.Inspect("plain text"u8.ToArray(), name).Status);
    }

    [Fact]
    public void A_file_named_pdf_that_is_not_one_is_refused_by_its_bytes() =>
        Assert.Equal(ContractPdfStatus.NotPdf, ContractPdf.Inspect(Encoding.UTF8.GetBytes("<html>not a pdf</html>"), "contract.pdf").Status);

    [Fact]
    public void A_file_over_10_MB_is_refused()
    {
        var big = new byte[ContractPdf.MaxBytes + 1];
        "%PDF-1.7\n"u8.CopyTo(big);
        Assert.Equal(ContractPdfStatus.TooLarge, ContractPdf.Inspect(big, "big.pdf").Status);
    }

    [Fact]
    public void A_file_over_50_pages_is_refused()
    {
        var check = ContractPdf.Inspect(SamplePdf(51), "long.pdf");
        Assert.Equal(ContractPdfStatus.TooManyPages, check.Status);
        Assert.Equal(51, check.PageCount);
    }

    [Fact]
    public void A_damaged_PDF_is_refused_as_unreadable()
    {
        var pdf = SamplePdf(2);
        var damaged = pdf.Take(pdf.Length / 3).Concat(Encoding.ASCII.GetBytes(new string('x', 500))).ToArray();
        Assert.Equal(ContractPdfStatus.Unreadable, ContractPdf.Inspect(damaged, "damaged.pdf").Status);
    }

    [Fact]
    public void A_password_protected_PDF_is_refused()
    {
        var folder = Path.Combine(Path.GetTempPath(), "complice-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var plain = Path.Combine(folder, "plain.pdf");
            var locked = Path.Combine(folder, "locked.pdf");
            File.WriteAllBytes(plain, SamplePdf(1));
            DocumentOperation.LoadFile(plain)
                .Encrypt(new DocumentOperation.Encryption256Bit { UserPassword = "secret", OwnerPassword = "owner" })
                .Save(locked);
            Assert.Equal(ContractPdfStatus.Encrypted, ContractPdf.Inspect(File.ReadAllBytes(locked), "locked.pdf").Status);

            // Restrictions only (opens without a password) is encrypted too: refused the same way.
            var restricted = Path.Combine(folder, "restricted.pdf");
            DocumentOperation.LoadFile(plain)
                .Encrypt(new DocumentOperation.Encryption256Bit { UserPassword = "", OwnerPassword = "owner", AllowModification = false })
                .Save(restricted);
            Assert.Equal(ContractPdfStatus.Encrypted, ContractPdf.Inspect(File.ReadAllBytes(restricted), "restricted.pdf").Status);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Each_refusal_has_its_message_key() =>
        Assert.Equal("ContractUpload_Encrypted", ContractPdf.MessageKey(ContractPdfStatus.Encrypted));

    [Fact]
    public void A_drawing_needs_enough_strokes()
    {
        var url = "data:image/png;base64," + Convert.ToBase64String(SamplePng());
        Assert.Equal(MarkStatus.Empty, SignatureMark.CheckDrawn(url, "[]", initials: false).Status);
        Assert.Equal(MarkStatus.Empty, SignatureMark.CheckDrawn("", Strokes(30, 100), initials: false).Status);
        Assert.Equal(MarkStatus.TooSmall, SignatureMark.CheckDrawn(url, Strokes(3, 100), initials: false).Status);   // a dot or two
        Assert.Equal(MarkStatus.TooSmall, SignatureMark.CheckDrawn(url, Strokes(40, 5), initials: false).Status);    // a scratch
        Assert.Equal(MarkStatus.Invalid, SignatureMark.CheckDrawn(url, "{\"not\":\"strokes\"}", initials: false).Status);
        Assert.Equal(MarkStatus.Invalid, SignatureMark.CheckDrawn("data:image/png;base64,AAAA", Strokes(30, 100), initials: false).Status);

        var (status, mark) = SignatureMark.CheckDrawn(url, Strokes(30, 100), initials: false);
        Assert.Equal(MarkStatus.Ok, status);
        Assert.Equal(MarkMethod.Drawn, mark!.Method);
        Assert.Equal(SHA256.HashData(mark.Png!), mark.Hash);
        // Initials may be smaller.
        Assert.Equal(MarkStatus.Ok, SignatureMark.CheckDrawn(url, Strokes(8, 15), initials: true).Status);
    }

    [Theory]
    [InlineData("M.F.", MarkStatus.Ok)]
    [InlineData("  J. -T.  ", MarkStatus.Ok)]
    [InlineData("", MarkStatus.Empty)]
    [InlineData("<script>", MarkStatus.Invalid)]
    [InlineData("ABCDEFGHIJKLM", MarkStatus.Invalid)]
    public void Typed_initials_are_short_letters(string text, MarkStatus expected) =>
        Assert.Equal(expected, SignatureMark.CheckTypedInitials(text).Status);

    [Theory]
    [InlineData("Marie-Ève Tremblay", "M.-È.T.")]
    [InlineData("Jean Côté", "J.C.")]
    [InlineData("", "")]
    public void Initials_are_suggested_from_the_name(string name, string initials) =>
        Assert.Equal(initials, SignatureMark.InitialsOf(name));

    private static CopyContent Content(byte[] original, bool countersigned, string? method = MarkMethod.Drawn)
    {
        var png = SamplePng();
        var signed = new DateTime(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc);
        var pages = ContractPdf.Pages(original).Count;
        IReadOnlyList<PageInitial> Marks(string how, string text) => Enumerable.Range(1, pages)
            .Select(p => new PageInitial(p, signed.AddMinutes(-pages + p), how, how == MarkMethod.Drawn ? png : null, how == MarkMethod.Typed ? text : null)).ToList();
        return new CopyContent("Café Test inc.", "Employment contract", "contract.pdf", pages, SHA256.HashData(original),
        [
            new CopyParty("employee", "Léa Martin", signed, method, method == MarkMethod.Drawn ? png : null, Marks(method!, "L.M."), "by email", "#12"),
            countersigned
                ? new CopyParty("employer", "Jean Tremblay", signed.AddHours(1), MarkMethod.Typed, null, Marks(MarkMethod.Typed, "J.T."), null, "#20")
                : new CopyParty("employer", "", null, null, null, [], null, null),
        ], "fr", signed);
    }

    [Fact]
    public void The_signed_copy_keeps_the_original_pages_and_adds_one_signature_page()
    {
        var original = SamplePdf(3);
        var before = SHA256.HashData(original);
        var copy = SignedCopy.Build(original, Content(original, countersigned: true), Words);

        Assert.Equal(before, SHA256.HashData(original));   // the original bytes are untouched
        Assert.Equal(ContractPdfStatus.Ok, ContractPdf.Inspect(copy, "copy.pdf").Status);
        var originalTexts = ContractPdf.PageTexts(original);
        var copyTexts = ContractPdf.PageTexts(copy);
        Assert.Equal(originalTexts.Count + 1, copyTexts.Count);
        for (var i = 0; i < originalTexts.Count; i++)
        {
            // Every original word is still there, followed by the stamp (the typed initials and the date).
            Assert.StartsWith(originalTexts[i], copyTexts[i]);
            Assert.Contains("J.T.", copyTexts[i]);
            Assert.Contains("2026-12-16", copyTexts[i]);
        }
        var last = copyTexts[^1];
        Assert.Contains("ContractCertTitle", last);
        Assert.Contains(ProofText.Hex(before), last);
        Assert.Contains("Léa Martin", last);
        Assert.Contains("Jean Tremblay", last);
        Assert.Contains("ContractCertMethod_drawn", last);
        Assert.Contains("ContractCertInitialsValue(3,3", last);
    }

    [Fact]
    public void The_signature_page_holds_the_drawn_signature_as_an_image()
    {
        var original = SamplePdf(1);
        var drawn = SignedCopy.Certificate(Content(original, countersigned: true), Words);
        var typed = SignedCopy.Certificate(Content(original, countersigned: true, MarkMethod.Typed), Words);
        using var withImage = UglyToad.PdfPig.PdfDocument.Open(drawn);
        using var withoutImage = UglyToad.PdfPig.PdfDocument.Open(typed);
        Assert.NotEmpty(withImage.GetPage(1).GetImages());
        Assert.Empty(withoutImage.GetPage(1).GetImages());
    }

    [Fact]
    public void A_copy_waiting_for_the_countersignature_says_so()
    {
        var original = SamplePdf(2);
        var copy = SignedCopy.Build(original, Content(original, countersigned: false), Words);
        var texts = ContractPdf.PageTexts(copy);
        Assert.Equal(3, texts.Count);
        Assert.Contains("ContractCertWaiting_employer", texts[^1]);
        Assert.DoesNotContain("J.T.", texts[0]);
    }

    [Fact]
    public void Stamps_match_each_page_size_even_when_sizes_differ()
    {
        var pages = new[] { new ContractPage(1, 612, 792, 0), new ContractPage(2, 842, 595, 0) };
        var stamps = SignedCopy.Stamps(pages, Content(SamplePdf(2), countersigned: true));
        var read = ContractPdf.Pages(stamps);
        Assert.Equal((612d, 792d), (read[0].Width, read[0].Height));
        Assert.Equal((842d, 595d), (read[1].Width, read[1].Height));
    }

    [Fact]
    public void A_landscape_original_gets_its_stamp_on_the_page()
    {
        var original = SamplePdf(1, PageSizes.Letter.Landscape());
        var copy = SignedCopy.Build(original, Content(original, countersigned: true), Words);
        using var document = UglyToad.PdfPig.PdfDocument.Open(copy);
        var page = document.GetPage(1);
        var stamp = page.GetWords().First(w => w.Text.Contains("2026-12-16"));
        Assert.InRange(stamp.BoundingBox.Right, page.Width - 60, page.Width);
        Assert.InRange(stamp.BoundingBox.Bottom, 0, 40);
    }
}
