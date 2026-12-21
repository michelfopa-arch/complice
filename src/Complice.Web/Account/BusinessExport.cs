using System.Globalization;
using System.IO.Compression;
using System.Text;
using Complice.Core.Account;
using Complice.Core.Policies;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Complice.Web.Signing;

namespace Complice.Web.Account;

/// <summary>
/// The owner's "Download everything" (roadmap #13): one ZIP with a CSV per table, the text of each policy in force
/// in English and French, and the uploaded proof files. Built in memory: a small business's data is a few megabytes.
/// </summary>
public sealed class BusinessExport(AccountData account, BusinessData business, PolicyData policies, IFileStore files)
{
    private static readonly UTF8Encoding Utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);

    public async Task<byte[]> BuildAsync(int tenantId, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken)
            ?? throw new InvalidOperationException("The business was not found.");
        var tables = await account.ExportBusinessAsync(tenantId, cancellationToken);
        var prefix = $"tenants/{profile.PublicId:N}/";

        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "README.txt", Readme(profile.LegalName));

            foreach (var table in tables)
            {
                // FileKey (training, posters, paper signatures) and LogoFileKey (the business, roadmap #33).
                var fileKeys = Enumerable.Range(0, table.Columns.Count).Where(i => table.Columns[i].EndsWith("FileKey", StringComparison.Ordinal)).ToList();
                foreach (var row in table.Rows)
                foreach (var fileKey in fileKeys)
                {
                    // Copy the uploaded file and point the CSV at its place in the ZIP.
                    if (row[fileKey] is string key && key.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        var entry = "files/" + key[prefix.Length..];
                        await using var content = await files.OpenReadAsync(key, cancellationToken);
                        if (content is not null)
                        {
                            await using var target = zip.CreateEntry(entry).Open();
                            await content.CopyToAsync(target, cancellationToken);
                            row[fileKey] = entry;
                        }
                    }
                }
                Write(zip, $"data/{table.Name}.csv", Csv(table));
            }

            foreach (var summary in await policies.InForceAsync(tenantId, cancellationToken))
            {
                var adopted = await policies.GetLatestAdoptionAsync(tenantId, summary.TemplateCode, cancellationToken);
                if (adopted is null) continue;
                var version = await policies.VersionOfAsync(profile.JurisdictionCode, summary.TemplateCode, adopted, cancellationToken);
                if (version is null) continue;
                foreach (var culture in new[] { "en", "fr" })
                {
                    var blocks = PolicyText.Render(version, adopted.Values, adopted.LegalName, adopted.AdoptedOn, culture);
                    var text = new StringBuilder().Append("# ").AppendLine(version.Title(culture)).AppendLine();
                    foreach (var block in blocks)
                    {
                        text.AppendLine(block.Kind switch
                        {
                            BlockKind.Heading => "## " + block.PlainText,
                            BlockKind.ListItem => "- " + block.PlainText,
                            _ => block.PlainText,
                        });
                        if (block.Kind != BlockKind.ListItem) text.AppendLine();
                    }
                    Write(zip, $"policies/{summary.TemplateCode}-{culture}.txt", text.ToString());
                }
            }
        }
        return buffer.ToArray();
    }

    private static void Write(ZipArchive zip, string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open(), Utf8WithBom);
        writer.Write(text);
    }

    /// <summary>RFC 4180 CSV. Dates in UTC as yyyy-MM-dd HH:mm:ss. Text that a spreadsheet would run as a formula
    /// (starting with = + - @, a tab or a carriage return, OWASP CSV injection) gets a leading apostrophe.</summary>
    internal static string Csv(ExportTable table)
    {
        var csv = new StringBuilder();
        csv.AppendJoin(',', table.Columns.Select(Quote)).Append("\r\n");
        foreach (var row in table.Rows)
        {
            csv.AppendJoin(',', row.Select(value => Quote(Format(value)))).Append("\r\n");
        }
        return csv.ToString();
    }

    private static string Format(object? value) => value switch
    {
        null => "",
        DateTime d when d.TimeOfDay == TimeSpan.Zero && d.Kind != DateTimeKind.Utc => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        DateTimeOffset d => d.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        string s when s.Length > 0 && s[0] is '=' or '+' or '-' or '@' or '\t' or '\r' => "'" + s,
        _ => value.ToString() ?? "",
    };

    private static string Quote(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;

    private static string Readme(string legalName) => $"""
        Complice — {legalName}
        Exported {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC

        data/       One CSV file per kind of record (UTF-8, comma-separated). Times are UTC.
                    business, business-answers, team, employees, policies-adopted, signatures,
                    obligation-records, training, posters, new-hire-steps, subscription, paper-signatures,
                    subcontractors, subcontractor-documents, own-policy-drafts (PDFs uploaded and not adopted yet),
                    own-trainings, own-training-versions, training-assignments, training-completions (your own trainings).
        policies/   The text of each policy in force, in English (-en) and French (-fr).
        files/      The proof files you uploaded (training certificates, poster photos, signed paper sheets, subcontractor documents),
                    your own policies uploaded as PDF (adopted or still drafts), your own trainings uploaded as PDF and your logo.
                    The FileKey column of training.csv, posters.csv, paper-signatures.csv, subcontractor-documents.csv, policies-adopted.csv, own-policy-drafts.csv and own-training-versions.csv gives each file's place here.

        ---

        Données exportées le {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC

        data/       Un fichier CSV par type de données (UTF-8, séparé par des virgules). Heures en UTC.
        policies/   Le texte de chaque politique en vigueur, en anglais (-en) et en français (-fr).
        files/      Les preuves téléversées (attestations de formation, photos d'affiches, feuilles signées sur papier, documents de sous-traitance),
                    vos propres politiques téléversées en PDF (adoptées ou encore à l'état de brouillon), vos propres formations téléversées en PDF et votre logo.
                    La colonne FileKey de training.csv, posters.csv, paper-signatures.csv, subcontractor-documents.csv, policies-adopted.csv, own-policy-drafts.csv et own-training-versions.csv indique où trouver chaque fichier.

        """;
}
