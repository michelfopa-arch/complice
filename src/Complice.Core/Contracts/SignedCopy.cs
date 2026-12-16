using System.Globalization;
using Complice.Core.Proof;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Complice.Core.Contracts;

/// <summary>One page initialled by one party: when, and the mark (a PNG drawn, or the initials typed).</summary>
public sealed record PageInitial(int Page, DateTime Utc, string Method, byte[]? Png, string? Text);

/// <summary>
/// One party to a copy of a contract as the signed copy shows it: the person (employee) or the employer. Not signed
/// yet when <see cref="SignedUtc"/> is null (a copy downloaded while waiting for the countersignature).
/// </summary>
public sealed record CopyParty(
    string Party, string TypedName, DateTime? SignedUtc, string? Method, byte[]? SignaturePng,
    IReadOnlyList<PageInitial> Initials, string? How, string? Journal);

/// <summary>Everything the signed copy prints, already in the reader's language.</summary>
public sealed record CopyContent(
    string BusinessName, string ContractTitle, string FileName, int PageCount, byte[] OriginalSha256,
    IReadOnlyList<CopyParty> Parties, string Culture, DateTime GeneratedUtc);

/// <summary>
/// The signed copy of a contract (roadmap #102, "level 1" plus the owner's paper habits): a copy of the original PDF
/// with each party's initials and date stamped small in the bottom-right margin of every page, and a signature page
/// appended with each party's signature, typed name, date and time, the original's fingerprint and the journal entries.
/// <para>
/// The original file is never changed: the stamps are drawn on a copy as an overlay and the page is appended, both with
/// qpdf (Apache-2.0) through QuestPDF's DocumentOperation, the PDF library Complice already uses; the signature page is
/// drawn with QuestPDF like the policy certificates. No AGPL library (no iText, Ghostscript, or PDFsharp from 6.5,
/// whose licence became AGPL). Complice never reads or comments on the contract's content.
/// </para>
/// </summary>
public static class SignedCopy
{
    private static readonly string Ink = Colors.Grey.Darken4;
    // Quality round 3 (paper): a darker grey, and the certificate page has nothing under 8 pt.
    private static readonly string Muted = Colors.Grey.Darken2;
    private static readonly string Rule = Colors.Grey.Lighten2;

    /// <summary>The stamp's distance from the page's right and bottom edges, in points (a quarter inch and a little less).</summary>
    public const float MarginRight = 14;
    public const float MarginBottom = 10;

    static SignedCopy()
    {
        // Free for businesses under USD 1M in annual revenue: see questpdf.com/license (as in ProofDocument).
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>True when qpdf reads and writes the file (checked at upload, so building the copy cannot fail later).</summary>
    public static bool CanProcess(byte[] pdf)
    {
        var folder = TempFolder();
        try
        {
            var input = Path.Combine(folder, "in.pdf");
            File.WriteAllBytes(input, pdf);
            DocumentOperation.LoadFile(input).Save(Path.Combine(folder, "out.pdf"));
            return true;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            Delete(folder);
        }
    }

    /// <summary>Builds the signed copy from the original's bytes. The original array is not changed.</summary>
    public static byte[] Build(byte[] original, CopyContent content, ProofWords t)
    {
        var pages = ContractPdf.Pages(original);
        var folder = TempFolder();
        try
        {
            var input = Path.Combine(folder, "original.pdf");
            var overlay = Path.Combine(folder, "initials.pdf");
            var certificate = Path.Combine(folder, "signatures.pdf");
            var output = Path.Combine(folder, "signed.pdf");
            File.WriteAllBytes(input, original);
            File.WriteAllBytes(overlay, Stamps(pages, content));
            File.WriteAllBytes(certificate, Certificate(content, t));

            DocumentOperation.LoadFile(input)
                .OverlayFile(new DocumentOperation.LayerConfiguration { FilePath = overlay })
                .MergeFile(certificate)
                .Save(output);
            return File.ReadAllBytes(output);
        }
        finally
        {
            Delete(folder);
        }
    }

    /// <summary>
    /// One transparent page per page of the original, of the same size, with each party's initials and the date in the
    /// bottom-right corner. Small (16 points high) and inside the margin; when the margin is narrow the stamp stays small
    /// and may touch the content rather than move it.
    /// </summary>
    public static byte[] Stamps(IReadOnlyList<ContractPage> pages, CopyContent content) =>
        Document.Create(document =>
        {
            foreach (var page in pages)
            {
                document.Page(p =>
                {
                    p.Size(new PageSize((float)page.Width, (float)page.Height));
                    p.Margin(0);
                    p.PageColor(Colors.Transparent);
                    p.Content().AlignBottom().AlignRight().PaddingRight(MarginRight).PaddingBottom(MarginBottom).Row(row =>
                    {
                        row.AutoItem();
                        foreach (var party in content.Parties)
                        {
                            if (party.Initials.FirstOrDefault(i => i.Page == page.Number) is not { } mark) continue;
                            row.AutoItem().PaddingLeft(6).Column(column =>
                            {
                                if (mark.Png is { } png) column.Item().Height(14).AlignRight().Image(png).FitHeight();
                                else column.Item().Height(14).AlignRight().AlignBottom().Text(mark.Text ?? "").FontSize(10).Italic().FontColor(Ink);
                                column.Item().AlignRight().Text(LocalDay(mark.Utc)).FontSize(5.5f).FontColor(Muted);
                            });
                        }
                    });
                });
            }
        }).GeneratePdf();

    /// <summary>The signature page appended to the copy (Letter, one page; a second only if the content needs it).</summary>
    public static byte[] Certificate(CopyContent content, ProofWords t) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.Letter);
            page.Margin(48);
            page.DefaultTextStyle(style => style.FontSize(9).FontColor(Ink).LineHeight(1.25f));
            page.Header().PaddingBottom(8).Row(row =>
            {
                row.RelativeItem().Text(content.BusinessName).FontSize(8).FontColor(Muted);
                row.RelativeItem().AlignRight().Text(t("ContractCertTitle")).FontSize(8).FontColor(Muted);
            });
            page.Footer().PaddingTop(6).Text(t("ContractCertFooter", ProofWording.SignedText(content.GeneratedUtc, content.Culture)))
                .FontSize(8).FontColor(Muted);
            page.Content().Column(column =>
            {
                column.Item().Text(t("ContractCertTitle")).FontSize(18).Bold();
                column.Item().PaddingTop(2).Text(content.ContractTitle).FontSize(12);
                column.Item().PaddingTop(4).PaddingBottom(8).Text(t("ContractCertIntro")).FontSize(8.5f).FontColor(Muted);

                Facts(column,
                [
                    (t("ContractCertBusiness"), content.BusinessName),
                    (t("ContractCertFile"), content.FileName),
                    (t("ContractCertPages"), t("ContractCertPagesValue", content.PageCount)),
                    (t("ContractCertOriginal"), ProofText.Hex(content.OriginalSha256)),
                ]);

                foreach (var party in content.Parties)
                {
                    column.Item().PaddingTop(12).BorderTop(0.5f).BorderColor(Rule).PaddingTop(8)
                        .Text(t("ContractCertParty_" + party.Party)).FontSize(11).Bold();
                    if (party.SignedUtc is not { } signed)
                    {
                        column.Item().PaddingTop(4).Text(t("ContractCertWaiting_" + party.Party)).Italic().FontColor(Muted);
                        continue;
                    }
                    column.Item().PaddingTop(4).Height(46).AlignLeft().AlignBottom().Element(box =>
                    {
                        if (party.SignaturePng is { } png) box.Image(png).FitHeight();
                        else box.Text(party.TypedName).FontSize(20).Italic();
                    });
                    column.Item().Width(220).BorderTop(0.5f).BorderColor(Muted);
                    var initials = party.Initials.OrderBy(i => i.Page).ToList();
                    var facts = new List<(string, string)>
                    {
                        (t("ContractCertName"), party.TypedName),
                        (t("ContractCertSignedAt"), t("ProofSignedAtValue", ProofWording.SignedText(signed, content.Culture), $"{signed:yyyy-MM-dd HH:mm:ss}")),
                        (t("ContractCertMethod"), t("ContractCertMethod_" + (party.Method ?? MarkMethod.Typed))),
                        (t("ContractCertInitials"), t("ContractCertInitialsValue", initials.Count, content.PageCount,
                            initials.FirstOrDefault()?.Method is { } m ? t("ContractCertMethod_" + m) : "—")),
                        (t("ContractCertInitialTimes"), string.Join(" · ", initials.Select(i =>
                            $"{t("ContractCertPageShort", i.Page)} {LongDateTime(i.Utc)}"))),
                    };
                    if (party.How is { } how) facts.Add((t("ProofHow"), how));
                    if (party.Journal is { } journal) facts.Add((t("ProofJournal"), journal));
                    Facts(column, facts);
                }

                column.Item().PaddingTop(12).Text(t("ContractCertCheck")).FontSize(8).FontColor(Muted);
            });
        })).WithMetadata(new DocumentMetadata { Title = content.ContractTitle, Author = content.BusinessName, Creator = "Complice" })
        .GeneratePdf();

    private static void Facts(ColumnDescriptor column, IEnumerable<(string Label, string Value)> facts) =>
        column.Item().PaddingTop(4).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2.2f);
                columns.RelativeColumn(5);
            });
            foreach (var (label, value) in facts)
            {
                table.Cell().BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(3).PaddingRight(6).Text(label).FontSize(8.5f).SemiBold().FontColor(Muted);
                table.Cell().BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(3).Text(value).FontSize(8.5f);
            }
        });

    /// <summary>The Toronto date of a mark, as printed under the initials: 2026-12-16.</summary>
    public static string LocalDay(DateTime utc) => Text.LongDate.EasternTime(utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string LongDateTime(DateTime utc) => Text.LongDate.EasternTime(utc).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string TempFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "complice-contract-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void Delete(string folder)
    {
        try { Directory.Delete(folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
