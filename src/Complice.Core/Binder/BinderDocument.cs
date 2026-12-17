using Complice.Core.Policies;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Complice.Core.Binder;

/// <summary>Every word the binder prints around the business's own data, already in the reader's language.</summary>
public sealed record BinderLabels
{
    public string Title { get; init; } = "";
    public string PreparedOn { get; init; } = "";
    public string Intro { get; init; } = "";
    public string Disclaimer { get; init; } = "";
    public string Obligations { get; init; } = "";
    public string ColObligation { get; init; } = "";
    public string ColStatus { get; init; } = "";
    public string ColCompleted { get; init; } = "";
    public string ColNextReview { get; init; } = "";
    public string ColNote { get; init; } = "";
    public string Policies { get; init; } = "";
    public string NoPolicies { get; init; } = "";
    public string Signatures { get; init; } = "";
    public string ColEmployee { get; init; } = "";
    public string ColSigned { get; init; } = "";
    public string NoEmployees { get; init; } = "";
    public string Training { get; init; } = "";
    public string ColExpires { get; init; } = "";
    public string ColProvider { get; init; } = "";
    public string NoTrainingRows { get; init; } = "";
    public string Posters { get; init; } = "";
    public string ColPoster { get; init; } = "";
    public string ColPostedOn { get; init; } = "";
    public string ColLocation { get; init; } = "";
    public string Subcontractors { get; init; } = "";
    public string SubcontractorsIntro { get; init; } = "";
    public string ColDocument { get; init; } = "";
    public string ColObtained { get; init; } = "";
    public string Page { get; init; } = "";
    public string Of { get; init; } = "";
    /// <summary>Roadmap #102: the contracts section, its note, and its columns.</summary>
    public string Contracts { get; init; } = "";
    public string ContractsNote { get; init; } = "";
    public string ColPerson { get; init; } = "";
    public string ColEmployer { get; init; } = "";
}

/// <param name="Status">The raw status (missing, done, review_due, changed), which sets the colour.</param>
/// <param name="StatusText">The status in the reader's language.</param>
public sealed record BinderObligationRow(
    string Title, string Category, string Status, string StatusText, string? Completed, string? NextReview, string? Note);

/// <param name="Signed">When the employee signed, or the "not signed" text.</param>
public sealed record BinderSignatureRow(string Employee, bool IsSigned, string Signed);

/// <param name="SourceNote">Legal review 2026-12-17 (m-03): where the template's text comes from (the official model it
/// follows, or the official sources it is written from), printed under the adoption line, never inside the policy text.</param>
public sealed record BinderPolicy(
    string Title, string AdoptedLine, IReadOnlyList<DocumentBlock> Blocks, IReadOnlyList<BinderSignatureRow> Signatures, string? SourceNote = null);

/// <param name="IsOk">False when the training is missing or expired, which prints in red.</param>
public sealed record BinderTrainingRow(string Employee, bool IsOk, string StateText, string? Completed, string? Expires, string? Provider);

public sealed record BinderTraining(string Title, IReadOnlyList<BinderTrainingRow> Rows);

/// <param name="IsPosted">False prints the status in red.</param>
public sealed record BinderPosterRow(string Title, bool IsPosted, string StatusText, string? PostedOn, string? Location);

/// <param name="IsOk">False when the document is missing or expired, which prints in red.</param>
/// <param name="IsEarlier">An earlier document of the same kind, kept as history: printed in grey.</param>
public sealed record BinderSubcontractorRow(string Document, bool IsOk, string StateText, string? Obtained, string? Expires, bool IsEarlier = false);

/// <summary>One person's copy of a contract (roadmap #102): when they signed and when the employer countersigned, or
/// the status text. <paramref name="IsComplete"/> false prints the row in red.</summary>
public sealed record BinderContractRow(string Person, string PersonSigned, string EmployerSigned, bool IsComplete);

/// <param name="Fingerprint">"SHA-256 of the original file: …" (the exact file every party signed).</param>
public sealed record BinderContract(string Title, string Fingerprint, IReadOnlyList<BinderContractRow> Rows);

/// <summary>A subcontractor and its documents (roadmap #101).</summary>
public sealed record BinderSubcontractor(string Name, IReadOnlyList<BinderSubcontractorRow> Rows);

/// <summary>What goes in the binder, with dates and statuses already written out.</summary>
public sealed record BinderContent(
    string BusinessName,
    string Jurisdiction,
    BinderLabels Labels,
    IReadOnlyList<BinderObligationRow> Obligations,
    IReadOnlyList<BinderPolicy> Policies,
    IReadOnlyList<BinderTraining>? Training = null,
    IReadOnlyList<BinderPosterRow>? Posters = null,
    byte[]? Logo = null,
    IReadOnlyList<BinderSubcontractor>? Subcontractors = null,
    IReadOnlyList<BinderContract>? Contracts = null);

/// <summary>
/// The proof binder: one PDF with the business's obligations and their status,
/// then each policy in force followed by who signed it. Letter size, as printed in Canada.
/// </summary>
public static class BinderDocument
{
    private static readonly string Ink = Colors.Grey.Darken4;
    // Quality round 3 (paper): a darker grey and nothing under 8 pt, readable on a plain office printer.
    private static readonly string Muted = Colors.Grey.Darken2;
    private static readonly string Rule = Colors.Grey.Lighten2;

    static BinderDocument()
    {
        // Free for businesses under USD 1M in annual revenue: see questpdf.com/license.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Generate(BinderContent content) =>
        Document.Create(document => document.Page(page => Page(page, content)))
            .WithMetadata(new DocumentMetadata
            {
                Title = $"{content.Labels.Title} · {content.BusinessName}",
                Author = content.BusinessName,
                Creator = content.BusinessName,   // quality round 5: a business document never names Complice, its metadata included
            })
            .GeneratePdf();

    private static void Page(PageDescriptor page, BinderContent content)
    {
        var labels = content.Labels;
        page.Size(PageSizes.Letter);
        page.Margin(54);
        page.DefaultTextStyle(style => style.FontSize(10).FontColor(Ink).LineHeight(1.3f));

        page.Header().PaddingBottom(12).Row(row =>
        {
            row.RelativeItem().Text(content.BusinessName).FontSize(8).FontColor(Muted);
            row.RelativeItem().AlignRight().Text(labels.Title).FontSize(8).FontColor(Muted);
        });

        page.Footer().PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Text(labels.Disclaimer).FontSize(8).FontColor(Muted);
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
            column.Item().PageBreak();
            Obligations(column, content);

            if (content.Posters is { Count: > 0 } posters)
            {
                column.Item().PageBreak();
                Posters(column, posters, labels);
            }
            if (content.Training is { Count: > 0 } training)
            {
                if (content.Posters is { Count: > 0 }) column.Item().PaddingTop(24);
                else column.Item().PageBreak();
                Training(column, training, labels);
            }
            if (content.Contracts is { Count: > 0 } contracts)
            {
                column.Item().PageBreak();
                Contracts(column, contracts, labels);
            }

            if (content.Subcontractors is { Count: > 0 } subcontractors)
            {
                if (content.Posters is { Count: > 0 } || content.Training is { Count: > 0 }) column.Item().PaddingTop(24);
                else column.Item().PageBreak();
                Subcontractors(column, subcontractors, labels);
            }

            if (content.Policies.Count == 0)
            {
                column.Item().PaddingTop(24).Text(labels.Policies).FontSize(16).Bold();
                column.Item().PaddingTop(6).Text(labels.NoPolicies).FontColor(Muted);
            }
            foreach (var policy in content.Policies)
            {
                column.Item().PageBreak();
                Policy(column, policy, labels);
            }
        });
    }

    private static void Cover(ColumnDescriptor column, BinderContent content)
    {
        var labels = content.Labels;
        // The business's logo (roadmap #33), PNG or JPEG, scaled to fit a 200 x 70 point box.
        if (content.Logo is { } logo)
        {
            column.Item().PaddingTop(60).Height(70).Width(200).AlignLeft().Image(logo).FitArea();
            column.Item().PaddingTop(10).Text(labels.Title).FontSize(26).Bold();
        }
        else
        {
            column.Item().PaddingTop(140).Text(labels.Title).FontSize(26).Bold();
        }
        column.Item().PaddingTop(8).Text(content.BusinessName).FontSize(16);
        column.Item().Text(content.Jurisdiction).FontSize(12).FontColor(Muted);
        column.Item().PaddingTop(4).Text(labels.PreparedOn).FontSize(12).FontColor(Muted);
        column.Item().PaddingTop(36).Width(380).Text(labels.Intro).FontSize(11);
    }

    private static void Obligations(ColumnDescriptor column, BinderContent content)
    {
        var labels = content.Labels;
        column.Item().Text(labels.Obligations).FontSize(16).Bold();
        column.Item().PaddingTop(8).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(5);
                columns.RelativeColumn(2);
                columns.RelativeColumn(2.6f);
                columns.RelativeColumn(2.6f);
                columns.RelativeColumn(2.8f);
            });
            table.Header(header =>
            {
                foreach (var title in new[] { labels.ColObligation, labels.ColStatus, labels.ColCompleted, labels.ColNextReview, labels.ColNote })
                {
                    header.Cell().Element(HeaderCell).Text(title).FontSize(8).Bold().FontColor(Muted);
                }
            });
            // QA pre-pilot PP-10: a row is never split over a page break (its category went to the next page): each cell
            // is shown whole, so a row that does not fit moves to the next page.
            foreach (var row in content.Obligations)
            {
                table.Cell().Element(WholeCell).Column(cell =>
                {
                    cell.Item().Text(row.Title).SemiBold();
                    cell.Item().Text(row.Category).FontSize(8).FontColor(Muted);
                });
                table.Cell().Element(WholeCell).Text(row.StatusText).FontSize(9).SemiBold().FontColor(StatusColour(row.Status));
                table.Cell().Element(WholeCell).Text(row.Completed ?? "—").FontSize(9);
                table.Cell().Element(WholeCell).Text(row.NextReview ?? "—").FontSize(9);
                table.Cell().Element(WholeCell).Text(row.Note ?? "").FontSize(9).FontColor(Muted);
            }

            static IContainer WholeCell(IContainer container) => Cell(container).ShowEntire();
        });
    }

    private static void Posters(ColumnDescriptor column, IReadOnlyList<BinderPosterRow> posters, BinderLabels labels)
    {
        column.Item().Text(labels.Posters).FontSize(16).Bold();
        column.Item().PaddingTop(8).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(5);
                columns.RelativeColumn(2.2f);
                columns.RelativeColumn(2.6f);
                columns.RelativeColumn(3);
            });
            table.Header(header =>
            {
                foreach (var title in new[] { labels.ColPoster, labels.ColStatus, labels.ColPostedOn, labels.ColLocation })
                    header.Cell().Element(HeaderCell).Text(title).FontSize(8).Bold().FontColor(Muted);
            });
            foreach (var row in posters)
            {
                table.Cell().Element(Cell).Text(row.Title).SemiBold();
                table.Cell().Element(Cell).Text(row.StatusText).FontSize(9).SemiBold().FontColor(row.IsPosted ? Colors.Green.Darken2 : Colors.Red.Darken2);
                table.Cell().Element(Cell).Text(row.PostedOn ?? "").FontSize(9);
                table.Cell().Element(Cell).Text(row.Location ?? "").FontSize(8).FontColor(Muted);
            }
        });
    }

    private static void Training(ColumnDescriptor column, IReadOnlyList<BinderTraining> courses, BinderLabels labels)
    {
        column.Item().Text(labels.Training).FontSize(16).Bold();
        foreach (var course in courses)
        {
            column.Item().PaddingTop(14).EnsureSpace(70).Column(section =>
            {
                section.Item().Text(course.Title).FontSize(12).Bold();
                if (course.Rows.Count == 0)
                {
                    section.Item().PaddingTop(4).Text(labels.NoTrainingRows).FontColor(Muted);
                    return;
                }
                section.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3.2f);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2.4f);
                        columns.RelativeColumn(2.4f);
                        columns.RelativeColumn(2.6f);
                    });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { labels.ColEmployee, labels.ColStatus, labels.ColCompleted, labels.ColExpires, labels.ColProvider })
                            header.Cell().Element(HeaderCell).Text(title).FontSize(8).Bold().FontColor(Muted);
                    });
                    foreach (var row in course.Rows)
                    {
                        table.Cell().Element(Cell).Text(row.Employee);
                        table.Cell().Element(Cell).Text(row.StateText).FontSize(9).SemiBold().FontColor(row.IsOk ? Colors.Green.Darken2 : Colors.Red.Darken2);
                        table.Cell().Element(Cell).Text(row.Completed ?? "—").FontSize(9);
                        table.Cell().Element(Cell).Text(row.Expires ?? "—").FontSize(9);
                        table.Cell().Element(Cell).Text(row.Provider ?? "").FontSize(8).FontColor(Muted);
                    }
                });
            });
        }
    }

    private static void Subcontractors(ColumnDescriptor column, IReadOnlyList<BinderSubcontractor> subcontractors, BinderLabels labels)
    {
        column.Item().Text(labels.Subcontractors).FontSize(16).Bold();
        if (labels.SubcontractorsIntro.Length > 0) column.Item().PaddingTop(4).Text(labels.SubcontractorsIntro).FontSize(9).FontColor(Muted);
        foreach (var subcontractor in subcontractors)
        {
            column.Item().PaddingTop(14).EnsureSpace(70).Column(section =>
            {
                section.Item().Text(subcontractor.Name).FontSize(12).Bold();
                section.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(4);
                        columns.RelativeColumn(2.4f);
                        columns.RelativeColumn(2.4f);
                        columns.RelativeColumn(2.4f);
                    });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { labels.ColDocument, labels.ColStatus, labels.ColObtained, labels.ColExpires })
                            header.Cell().Element(HeaderCell).Text(title).FontSize(8).Bold().FontColor(Muted);
                    });
                    foreach (var row in subcontractor.Rows)
                    {
                        Color colour = row.IsEarlier ? Muted : row.IsOk ? Colors.Green.Darken2 : Colors.Red.Darken2;
                        table.Cell().Element(Cell).Text(row.Document).FontColor(row.IsEarlier ? Muted : Ink);
                        table.Cell().Element(Cell).Text(row.StateText).FontSize(9).SemiBold().FontColor(colour);
                        table.Cell().Element(Cell).Text(row.Obtained ?? "—").FontSize(9);
                        table.Cell().Element(Cell).Text(row.Expires ?? "—").FontSize(9);
                    }
                });
            });
        }
    }

    /// <summary>Roadmap #102: each contract with its original's fingerprint and who signed which copy when. The
    /// contracts themselves are the business's own documents and are not printed here.</summary>
    private static void Contracts(ColumnDescriptor column, IReadOnlyList<BinderContract> contracts, BinderLabels labels)
    {
        column.Item().Text(labels.Contracts).FontSize(16).Bold();
        column.Item().PaddingTop(4).Text(labels.ContractsNote).FontSize(9).FontColor(Muted);
        foreach (var contract in contracts)
        {
            column.Item().PaddingTop(14).EnsureSpace(70).Column(section =>
            {
                section.Item().Text(contract.Title).FontSize(12).Bold();
                section.Item().Text(contract.Fingerprint).FontSize(8).FontColor(Muted);
                section.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(3);
                    });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { labels.ColPerson, labels.ColSigned, labels.ColEmployer })
                            header.Cell().Element(HeaderCell).Text(title).FontSize(8).Bold().FontColor(Muted);
                    });
                    foreach (var row in contract.Rows)
                    {
                        table.Cell().Element(Cell).Text(row.Person);
                        table.Cell().Element(Cell).Text(row.PersonSigned).FontSize(9).FontColor(row.IsComplete ? Ink : Colors.Red.Darken2);
                        table.Cell().Element(Cell).Text(row.EmployerSigned).FontSize(9).FontColor(row.IsComplete ? Ink : Colors.Red.Darken2);
                    }
                });
            });
        }
    }

    private static void Policy(ColumnDescriptor column, BinderPolicy policy, BinderLabels labels)
    {
        column.Item().Text(policy.Title).FontSize(16).Bold();
        column.Item().PaddingBottom(policy.SourceNote is null ? 10 : 2).Text(policy.AdoptedLine).FontSize(9).FontColor(Muted);
        if (policy.SourceNote is { } sourceNote) column.Item().PaddingBottom(10).Text(sourceNote).FontSize(8).FontColor(Muted);

        foreach (var block in policy.Blocks)
        {
            switch (block.Kind)
            {
                case BlockKind.Heading:
                    column.Item().PaddingTop(10).PaddingBottom(2).Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(12).Bold());
                        Segments(text, block);
                    });
                    break;
                case BlockKind.ListItem:
                    column.Item().PaddingBottom(2).PaddingLeft(10).Row(row =>
                    {
                        row.ConstantItem(12).Text("•");
                        row.RelativeItem().Text(text => Segments(text, block));
                    });
                    break;
                default:
                    column.Item().PaddingBottom(5).Text(text => Segments(text, block));
                    break;
            }
        }

        // Keeps the heading with at least the first rows instead of leaving it alone at the bottom of a page.
        column.Item().PaddingTop(20).EnsureSpace(90).Column(section => Signatures(section, policy, labels));
    }

    private static void Signatures(ColumnDescriptor column, BinderPolicy policy, BinderLabels labels)
    {
        column.Item().Text(labels.Signatures).FontSize(12).Bold();
        if (policy.Signatures.Count == 0)
        {
            column.Item().PaddingTop(4).Text(labels.NoEmployees).FontColor(Muted);
            return;
        }
        column.Item().PaddingTop(6).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(3);
                columns.RelativeColumn(2);
            });
            table.Header(header =>
            {
                header.Cell().Element(HeaderCell).Text(labels.ColEmployee).FontSize(8).Bold().FontColor(Muted);
                header.Cell().Element(HeaderCell).Text(labels.ColSigned).FontSize(8).Bold().FontColor(Muted);
            });
            foreach (var signature in policy.Signatures)
            {
                table.Cell().Element(Cell).Text(signature.Employee);
                table.Cell().Element(Cell).Text(signature.Signed)
                    .FontColor(signature.IsSigned ? Ink : Colors.Red.Darken2);
            }
        });
    }

    /// <summary>Filled blanks print like the rest of the text; empty blanks stand out so nobody mistakes them for content.</summary>
    private static void Segments(TextDescriptor text, DocumentBlock block)
    {
        foreach (var segment in block.Segments)
        {
            var span = text.Span(segment.Text);
            if (segment.IsMissing) span.FontColor(Colors.Red.Darken2).Italic();
        }
    }

    private static string StatusColour(string status) => status switch
    {
        "done" => Colors.Green.Darken3,
        "missing" => Colors.Red.Darken2,
        _ => Colors.Orange.Darken3,
    };

    private static IContainer HeaderCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Muted).PaddingVertical(4).PaddingRight(10);

    private static IContainer Cell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(5).PaddingRight(10);
}
