using Complice.Core.Rules;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Complice.Core.Posters;

/// <summary>Every word the poster pack prints around the business's own data, already in the reader's language.</summary>
public sealed record PosterPackLabels
{
    public string Title { get; init; } = "";
    public string PreparedOn { get; init; } = "";
    public string HowTo { get; init; } = "";
    public IReadOnlyList<string> Steps { get; init; } = [];
    public string NotCopies { get; init; } = "";
    public string Contents { get; init; } = "";
    public string None { get; init; } = "";
    public string Why { get; init; } = "";
    public string Where { get; init; } = "";
    public string Get { get; init; } = "";
    public string OwnDocument { get; init; } = "";
    public string OfficialSource { get; init; } = "";
    public string Sources { get; init; } = "";
    public string Status { get; init; } = "";
    public string Disclaimer { get; init; } = "";
    public string Page { get; init; } = "";
    public string Of { get; init; } = "";
}

public sealed record PosterPackSource(string Title, string Url);

/// <summary>One poster's page.</summary>
/// <param name="DownloadUrl">The official poster to download; null when the business prepares the document itself.</param>
/// <param name="QrUrl">What the QR code opens: the download, else the first official source; null prints no code.</param>
/// <param name="StatusText">Where the business stands, already written out ("Posted since …", "Not recorded").</param>
public sealed record PosterPackItem(
    string Title,
    string Why,
    IReadOnlyList<PosterPackSource> Sources,
    string Where,
    string? DownloadUrl,
    string? QrUrl,
    bool IsPosted,
    string StatusText);

public sealed record PosterPackContent(
    string BusinessName, string Jurisdiction, PosterPackLabels Labels, IReadOnlyList<PosterPackItem> Items);

/// <summary>
/// The printable poster pack (roadmap #36): a cover, then one page per poster the business must display, with why,
/// where, a link and a QR code to the official download, and the business's own status. It never contains the
/// government posters themselves: their redistribution rights are unverified (roadmap #37).
/// </summary>
public static class PosterPackDocument
{
    private static readonly string Ink = Colors.Grey.Darken4;
    private static readonly string Muted = Colors.Grey.Darken1;
    private static readonly string Brand = "#1F5C99";

    static PosterPackDocument()
    {
        // Free for businesses under USD 1M in annual revenue: see questpdf.com/license.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>
    /// The pages, from the same rules as the Posters page: each poster that applies, with the obligation behind it
    /// (its summary and official sources). <paramref name="status"/> writes out where the business stands.
    /// </summary>
    public static IReadOnlyList<PosterPackItem> Items(
        IEnumerable<PosterRow> rows, IEnumerable<Obligation> obligations, string culture, Func<PosterRow, string> status)
    {
        var byCode = obligations.GroupBy(o => o.ObligationCode).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        return rows.Select(row =>
        {
            var obligation = byCode.GetValueOrDefault(row.Poster.ObligationCode);
            var sources = (obligation?.Sources ?? [])
                .OrderBy(s => s.SortOrder)
                .Select(s => new PosterPackSource(s.Title(culture), s.Url(culture)))
                .ToList();
            var download = row.Poster.SourceUrl(culture);
            var why = obligation is null ? "" : $"{obligation.Title(culture)}. {obligation.Summary(culture)}".Trim();
            return new PosterPackItem(
                row.Poster.Title(culture), why, sources, row.Poster.Hint(culture),
                download, download ?? sources.FirstOrDefault()?.Url, row.IsPosted, status(row));
        }).ToList();
    }

    public static byte[] Generate(PosterPackContent content) =>
        Document.Create(document => document.Page(page => Page(page, content)))
            .WithMetadata(new DocumentMetadata
            {
                Title = $"{content.Labels.Title} · {content.BusinessName}",
                Author = content.BusinessName,
                Creator = content.BusinessName,   // quality round 5: a business document never names Complice, its metadata included
            })
            .GeneratePdf();

    /// <summary>A QR code as a PNG, black on white, with the standard quiet zone.</summary>
    public static byte[] QrPng(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(data).GetGraphic(10);
    }

    private static void Page(PageDescriptor page, PosterPackContent content)
    {
        var labels = content.Labels;
        page.Size(PageSizes.Letter);
        page.Margin(54);
        page.DefaultTextStyle(style => style.FontSize(11).FontColor(Ink).LineHeight(1.3f));

        page.Header().PaddingBottom(12).Row(row =>
        {
            row.RelativeItem().Text(content.BusinessName).FontSize(8).FontColor(Muted);
            row.RelativeItem().AlignRight().Text(labels.Title).FontSize(8).FontColor(Muted);
        });

        page.Footer().PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Text(labels.Disclaimer).FontSize(7).FontColor(Muted);
            row.ConstantItem(80).AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                text.Span($"{labels.Page} ");
                text.CurrentPageNumber();
                text.Span($" {labels.Of} ");
                text.TotalPages();
            });
        });

        page.Content().Column(column =>
        {
            Cover(column, content);
            foreach (var item in content.Items)
            {
                column.Item().PageBreak();
                Poster(column, item, labels);
            }
        });
    }

    private static void Cover(ColumnDescriptor column, PosterPackContent content)
    {
        var labels = content.Labels;
        column.Item().PaddingTop(80).Text(labels.Title).FontSize(28).Bold();
        column.Item().PaddingTop(8).Text(content.BusinessName).FontSize(16);
        column.Item().Text(content.Jurisdiction).FontSize(12).FontColor(Muted);
        column.Item().PaddingTop(4).Text(labels.PreparedOn).FontSize(12).FontColor(Muted);

        column.Item().PaddingTop(36).Text(labels.HowTo).FontSize(14).Bold();
        var number = 1;
        foreach (var step in labels.Steps)
        {
            column.Item().PaddingTop(6).Row(row =>
            {
                row.ConstantItem(22).Text($"{number++}.").SemiBold();
                row.RelativeItem().Text(step);
            });
        }
        column.Item().PaddingTop(14).Text(labels.NotCopies).FontSize(10).Italic().FontColor(Muted);

        column.Item().PaddingTop(28).Text(labels.Contents).FontSize(14).Bold();
        if (content.Items.Count == 0)
        {
            column.Item().PaddingTop(6).Text(labels.None).FontColor(Muted);
        }
        foreach (var item in content.Items)
        {
            column.Item().PaddingTop(4).Row(row =>
            {
                row.ConstantItem(16).PaddingTop(4).Width(8).Height(8)
                    .Background(item.IsPosted ? Colors.Green.Darken2 : Colors.Red.Darken2);
                row.RelativeItem().Text(item.Title);
                row.ConstantItem(160).AlignRight().Text(item.StatusText).FontSize(9)
                    .FontColor(item.IsPosted ? Colors.Green.Darken2 : Colors.Red.Darken2);
            });
        }
    }

    private static void Poster(ColumnDescriptor column, PosterPackItem item, PosterPackLabels labels)
    {
        column.Item().Text(item.Title).FontSize(24).Bold();
        column.Item().PaddingTop(6).Text($"{labels.Status} {item.StatusText}").FontSize(11).SemiBold()
            .FontColor(item.IsPosted ? Colors.Green.Darken2 : Colors.Red.Darken2);

        column.Item().PaddingTop(20).Text(labels.Where).FontSize(13).Bold();
        column.Item().PaddingTop(4).Text(item.Where);

        if (item.Why.Length > 0)
        {
            column.Item().PaddingTop(16).Text(labels.Why).FontSize(13).Bold();
            column.Item().PaddingTop(4).Text(item.Why);
        }
        if (item.Sources.Count > 0)
        {
            column.Item().PaddingTop(8).Text(labels.Sources).FontSize(10).SemiBold().FontColor(Muted);
            foreach (var source in item.Sources)
            {
                column.Item().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(9));
                    text.Span($"{source.Title} — ");
                    text.Hyperlink(source.Url, source.Url).FontColor(Brand).Underline();
                });
            }
        }

        column.Item().PaddingTop(24).Background(Colors.Grey.Lighten4).Padding(16).Row(row =>
        {
            row.RelativeItem().Column(box =>
            {
                box.Item().Text(item.DownloadUrl is null ? labels.OfficialSource : labels.Get).FontSize(14).Bold();
                if (item.DownloadUrl is null) box.Item().PaddingTop(4).Text(labels.OwnDocument).FontSize(10);
                if (item.QrUrl is { } url)
                {
                    box.Item().PaddingTop(8).Text(text => text.Hyperlink(url, url).FontSize(14).SemiBold().FontColor(Brand).Underline());
                }
            });
            if (item.QrUrl is { } qr)
            {
                row.ConstantItem(150).PaddingLeft(16).Width(134).Height(134).Image(QrPng(qr)).FitArea();
            }
        });
    }
}
