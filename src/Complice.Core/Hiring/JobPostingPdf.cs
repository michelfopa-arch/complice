using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Complice.Core.Hiring;

/// <summary>
/// The job posting as a one-page PDF (roadmap #121): the business's name, then the posting text as the builder wrote
/// it, line by line; the first line (the title) large. The footer is the business's own note ("draft, review before
/// posting"); the document never names Complice, its metadata included.
/// </summary>
public static class JobPostingPdf
{
    private static readonly string Ink = Colors.Grey.Darken4;
    private static readonly string Muted = Colors.Grey.Darken1;

    static JobPostingPdf()
    {
        // Free for businesses under USD 1M in annual revenue: see questpdf.com/license.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Generate(string businessName, string text, string footer)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        return Document.Create(document => document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.Margin(54);
                page.DefaultTextStyle(style => style.FontSize(11).FontColor(Ink).LineHeight(1.3f));
                page.Header().PaddingBottom(12).Text(businessName).FontSize(9).FontColor(Muted);
                page.Footer().PaddingTop(8).Text(footer).FontSize(7).FontColor(Muted);
                page.Content().Column(column =>
                {
                    column.Item().Text(lines[0]).FontSize(20).Bold();
                    foreach (var line in lines.Skip(1))
                        column.Item().PaddingTop(line.Length == 0 ? 6 : 0).Text(line.Length == 0 ? " " : line);
                });
            }))
            .WithMetadata(new DocumentMetadata { Title = lines[0], Author = businessName, Creator = businessName })
            .GeneratePdf();
    }
}
