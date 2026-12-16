using Complice.Core.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Complice.Core.Proof;

/// <summary>One line of facts: a label and its value, already in the reader's language.</summary>
public sealed record ProofFact(string Label, string Value);

/// <summary>One signature as printed: its facts, the quiz, and the exact text (null when it cannot be shown as signed).</summary>
public sealed record ProofSection(
    string Heading, IReadOnlyList<ProofFact> Facts, IReadOnlyList<(string Question, string Answer)> Quiz, string? AnnexText, string AnnexNote,
    string AnnexFileName);

/// <summary>A certificate or a receipt, every word already written out.</summary>
public sealed record ProofContent(
    ProofMode Mode, string Title, string BusinessName, string Intro, IReadOnlyList<ProofSection> Sections,
    string QuizTitle, string CheckTitle, string AnnexTitle, string Footer, string Page, string Of)
{
    /// <summary>Roadmap #103: a new hire's receipt starts with every step of their checklist and when it was done.</summary>
    public IReadOnlyList<ProofFact>? Steps { get; init; }
    public string? StepsTitle { get; init; }
}

/// <summary>
/// The signature certificate the owner prints and the receipt the employee keeps (roadmap #93): for each signature a
/// page of facts, then the exact text signed as an annex. One builder for both; the receipt leaves out the IP address
/// and the browser and shows the employee's own address in full. Wording states what Complice recorded, nothing more:
/// no promise about what a court or an inspector will make of it.
/// </summary>
public static class ProofDocument
{
    private static readonly string Ink = Colors.Grey.Darken4;
    // Quality round 3 (paper): a darker grey and nothing under 8 pt, readable on a plain office printer.
    private static readonly string Muted = Colors.Grey.Darken2;
    private static readonly string Rule = Colors.Grey.Lighten2;

    static ProofDocument()
    {
        // Free for businesses under USD 1M in annual revenue: see questpdf.com/license.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>The words and facts of a certificate or a receipt, in <paramref name="culture"/> (the reader's language).</summary>
    public static ProofContent Build(IReadOnlyList<ProofSignature> signatures, ProofMode mode, ProofWords t, string culture, DateTime nowUtc)
    {
        var certificate = mode == ProofMode.Certificate;
        var business = signatures.Count > 0 ? signatures[0].Record.LegalName : "";
        var generated = ProofWording.SignedText(nowUtc, culture);
        return new ProofContent(
            mode,
            t(certificate ? "ProofCertificateTitle" : "ProofReceiptTitle"),
            business,
            t(certificate ? "ProofCertificateIntro" : "ProofReceiptIntro"),
            signatures.Select(s => Section(s, mode, t, culture)).ToList(),
            t("ProofQuizTitle"),
            t("ProofCheckTitle"),
            t("ProofAnnexTitle"),
            $"{t("ProofGenerated", generated)} {t("BinderDisclaimer")}",
            t("BinderPage"),
            t("BinderOf"));
    }

    private static ProofSection Section(ProofSignature signature, ProofMode mode, ProofWords t, string culture)
    {
        var r = signature.Record;
        var certificate = mode == ProofMode.Certificate;
        var facts = new List<ProofFact>
        {
            new(t("ProofBusiness"), r.LegalName),
            new(t("ProofEmployee"), r.EmployeeName),
        };
        // NH-05: only a name typed in an empty box is "typed"; signatures made while the box was prefilled say "confirmed".
        if (r.TypedName is { } typed)
            facts.Add(new(t(r.NameEntry switch { "typed" => "ProofTypedName", "kept" => "ProofTypedNameKept", _ => "ProofNameConfirmed" }), typed));
        facts.Add(new(t("ProofPolicy"), r.Title(culture)));
        facts.Add(new(t("ProofVersion"), r.IsOwnPolicy ? t("ProofVersionOwn") : t("ProofVersionTemplate", r.Title(culture), r.VersionLabel ?? "")));
        facts.Add(new(t("ProofAdoptedOn"), LongDate.Format(r.AdoptedOn, culture)));

        if (r.IsOnPaper)
        {
            facts.Add(new(t("ProofHow"), ProofWording.PaperText(t, r.SignedUtc, r.PaperRecordedBy, r.PaperRecordedUtc!.Value, culture)));
            // The scan's fingerprint taken at upload when it was kept; else the file as stored today, and it says so.
            facts.Add(new(t("ProofScan"), r.PaperFileName is not { } file ? t("ProofScanNo")
                : r.PaperFileHash is { } atUpload ? t("ProofScanYes", file, ProofText.Hex(atUpload))
                : t("ProofScanToday", file, signature.ScanSha256Today ?? "—")));
        }
        else
        {
            facts.Add(new(t("ProofSignedAt"), t("ProofSignedAtValue", ProofWording.SignedText(r.SignedUtc, culture), $"{r.SignedUtc:yyyy-MM-dd HH:mm:ss}")));
            facts.Add(new(t("ProofHow"),
                ProofWording.LinkText(t, r.LinkChannel, r.LinkSentTo, r.LinkCreatedUtc, r.LinkCreatedBy, mask: certificate, culture)
                ?? t("ProofLinkNotRecorded")));
            // Only what Complice recorded: whether the employer's account was open in the browser used to sign
            // (journal, policy.signed). Never whose device it was.
            var shownLink = r.LinkChannel == "shown" || (r.LinkChannel is null && r.LinkIsShown == true);
            if (shownLink || r.EmployerSignedIn == true)
                facts.Add(new(t("ProofDevice"), r.EmployerSignedIn switch
                {
                    true => t("ProofDeviceSignedIn"),
                    false => t("ProofDeviceNotSignedIn"),
                    null => t("ProofDeviceNotRecorded"),
                }));
        }
        facts.Add(new(t("ProofLanguage"), t(r.Culture == "fr" ? "LanguageFrench" : "LanguageEnglish")));

        if (certificate && !r.IsOnPaper)
        {
            facts.Add(new(t("ProofIp"), r.IpAddress ?? "—"));
            facts.Add(new(t("ProofBrowser"), r.UserAgent ?? "—"));
        }

        // Roadmap #109: a PDF policy is signed as its file; the fingerprint is the file's SHA-256.
        var pdf = signature.SignedPdf ? r.Pdf : null;
        facts.Add(new(t(r.IsOnPaper ? "ProofFingerprintPaper" : pdf is not null ? "ProofFingerprintPdf" : "ProofFingerprint"), ProofText.Hex(signature.Fingerprint)));
        // The journal entry that recorded the signature (tenant.ActivityLog Seq and EntryHash), in both modes.
        if (signature.Journal is { } journal)
            facts.Add(new(t("ProofJournal"), t("ProofJournalValue", journal.Seq, ProofText.Hex(journal.EntryHash))));

        if (pdf is not null)
        {
            facts.Add(new(t("ProofCheckTitle"), t("ProofCheckStepsPdf", pdf.FileName)));
            return new ProofSection(
                r.Title(culture),
                facts,
                r.Quiz,
                null,
                signature.TextMatches ? t("ProofAnnexNotePdf", pdf.FileName, pdf.PageCount) : t("ProofAnnexMismatch"),
                pdf.FileName);
        }

        var fileName = ProofText.FileName(signature.Fingerprint);
        facts.Add(new(t("ProofCheckTitle"), t("ProofCheckSteps", fileName)));

        return new ProofSection(
            r.Title(culture),
            facts,
            r.Quiz,
            signature.TextMatches ? signature.Text : null,
            signature.TextMatches ? t(r.IsOnPaper ? "ProofAnnexNotePaper" : "ProofAnnexNote", fileName) : t("ProofAnnexMismatch"),
            fileName);
    }

    public static byte[] Generate(ProofContent content) =>
        Document.Create(document => document.Page(page => Page(page, content)))
            .WithMetadata(new DocumentMetadata
            {
                Title = $"{content.Title} · {content.BusinessName}",
                Author = content.BusinessName,
                Creator = "Complice",
            })
            .GeneratePdf();

    private static void Page(PageDescriptor page, ProofContent content)
    {
        page.Size(PageSizes.Letter);
        page.Margin(54);
        page.DefaultTextStyle(style => style.FontSize(10).FontColor(Ink).LineHeight(1.3f));

        page.Header().PaddingBottom(12).Row(row =>
        {
            row.RelativeItem().Text(content.BusinessName).FontSize(8).FontColor(Muted);
            row.RelativeItem().AlignRight().Text(content.Title).FontSize(8).FontColor(Muted);
        });

        page.Footer().PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Text(content.Footer).FontSize(8).FontColor(Muted);
            row.ConstantItem(80).AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                text.Span($"{content.Page} ");
                text.CurrentPageNumber();
                text.Span($" {content.Of} ");
                text.TotalPages();
            });
        });

        page.Content().Column(column =>
        {
            var first = true;
            if (content.Steps is { Count: > 0 } steps)
            {
                column.Item().Text(content.Title).FontSize(20).Bold();
                column.Item().PaddingTop(2).PaddingBottom(10).Text(content.StepsTitle ?? "").FontSize(13);
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(4);
                    });
                    foreach (var step in steps)
                    {
                        table.Cell().Element(Cell).Text(step.Label).FontSize(10).SemiBold();
                        table.Cell().Element(Cell).Text(step.Value).FontSize(10);
                    }
                });
                first = false;
            }
            foreach (var section in content.Sections)
            {
                if (!first) column.Item().PageBreak();
                first = false;
                Facts(column, content, section);
                column.Item().PageBreak();
                Annex(column, content, section);
            }
        });
    }

    private static void Facts(ColumnDescriptor column, ProofContent content, ProofSection section)
    {
        column.Item().Text(content.Title).FontSize(20).Bold();
        column.Item().PaddingTop(2).Text(section.Heading).FontSize(13);
        column.Item().PaddingTop(6).PaddingBottom(10).Text(content.Intro).FontSize(10).FontColor(Muted);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2.2f);
                columns.RelativeColumn(5);
            });
            foreach (var fact in section.Facts)
            {
                table.Cell().Element(Cell).Text(fact.Label).FontSize(10).SemiBold().FontColor(Muted);
                table.Cell().Element(Cell).Text(fact.Value).FontSize(10);
            }
        });

        if (section.Quiz.Count > 0)
        {
            column.Item().PaddingTop(14).Text(content.QuizTitle).FontSize(11).Bold();
            var n = 1;
            foreach (var (question, answer) in section.Quiz)
            {
                column.Item().PaddingTop(4).Text($"{n++}. {question}").FontSize(9);
                column.Item().PaddingLeft(12).Text($"→ {answer}").FontSize(9).FontColor(Muted);
            }
        }
    }

    private static void Annex(ColumnDescriptor column, ProofContent content, ProofSection section)
    {
        column.Item().Text(content.AnnexTitle).FontSize(14).Bold();
        column.Item().PaddingTop(2).Text(section.Heading).FontSize(11);
        column.Item().PaddingTop(4).PaddingBottom(10).Text(section.AnnexNote).FontSize(9).FontColor(Muted);
        if (section.AnnexText is not { } text) return;

        // Each line of the plain text as it was hashed (headings, paragraphs and "- " list items are lines).
        column.Item().BorderLeft(1).BorderColor(Rule).PaddingLeft(10).Column(lines =>
        {
            foreach (var line in text.Split('\n').Where(l => l.Length > 0))
                lines.Item().PaddingBottom(3).Text(line).FontSize(10);
        });
    }

    private static IContainer Cell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(4).PaddingRight(6);
}
