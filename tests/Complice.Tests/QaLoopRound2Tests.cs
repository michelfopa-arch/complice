using System.Text.RegularExpressions;

namespace Complice.Tests;

/// <summary>
/// Quality loop, round 2 (docs/qa/qa-report-loop-round2-2026-12-16.md): the bugs found by the bug hunter that live in
/// the pages and code.
/// </summary>
public class QaLoopRound2Tests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static IEnumerable<(string Path, string Text)> Sources(params string[] folder) =>
        Directory.GetFiles(Path.Combine([Root(), "src", .. folder]), "*.cs*", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Select(p => (p, File.ReadAllText(p)));

    /// <summary>LR2-02: the background sender reads the claimed emails by column name. With Dapper's constructor
    /// mapping, a column missing, added or of another type (a deploy with code and database briefly out of step) threw
    /// and the claimed rows stayed claimed.</summary>
    [Fact]
    public async Task LR2_02_claimed_emails_are_read_even_when_the_columns_differ()
    {
        var table = new System.Data.DataTable();
        table.Columns.Add("EmailOutboxId", typeof(long));            // another type
        table.Columns.Add("ToAddress", typeof(string));
        table.Columns.Add("Subject", typeof(string));
        table.Columns.Add("HtmlBody", typeof(string));
        table.Columns.Add("TextBody", typeof(string));
        table.Columns.Add("JurisdictionCode", typeof(string));
        table.Columns.Add("SomethingNew", typeof(int));              // a column the code does not know yet
        // no ListUnsubscribeUrl, FromName or attachment columns
        table.Rows.Add(7L, "a@example.com", "Sujet", "<p>x</p>", "x", "QC", 1);
        table.Rows.Add(8L, "b@example.com", "Subject", DBNull.Value, DBNull.Value, DBNull.Value, 2);

        var emails = await Complice.Core.Email.OutboxData.ReadAsync(table.CreateDataReader());

        Assert.Equal(2, emails.Count);
        Assert.Equal(7, emails[0].EmailOutboxId);
        Assert.Equal("QC", emails[0].JurisdictionCode);
        Assert.Null(emails[0].FromName);
        Assert.Null(emails[0].AttachmentFileKey);
        Assert.Null(emails[1].HtmlBody);
        Assert.Equal("b@example.com", emails[1].ToAddress);
        // The claim itself no longer maps through a constructor.
        var source = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Core", "Email", "OutboxData.cs"));
        Assert.DoesNotContain("QueryAsync<OutboxEmail>", source);
    }

    /// <summary>LR2-03: adding a person emails nothing (only "Send for signature" does); the message after adding says
    /// so, in both languages, and points to the policies when there is nothing to send yet.</summary>
    [Fact]
    public void LR2_03_the_message_after_adding_a_person_says_nothing_was_emailed()
    {
        var view = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Employees.cshtml"));
        Assert.Contains("EmployeeAddedNothingSent", view);
        Assert.Contains("data-added-adopt", view);
        // The dashboard counts the people with an address who were sent nothing yet.
        var dashboard = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Index.cshtml"));
        Assert.Contains("T[\"DashNothingSentYet\", Model.NothingSentYet]", dashboard);
        var model = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Index.cshtml.cs"));
        Assert.Contains("p.Email is not null && p.LastEmailedUtc is null && p.LastShownUtc is null && p.LastRequestedUtc is null", model);
        foreach (var resx in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var text = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Resources", resx));
            Assert.Contains("name=\"EmployeeAddedNothingSent\"", text);
            Assert.Contains("name=\"DashNothingSentYet\"", text);
            var newHire = Regex.Match(text, @"name=""EmployeeAddedNewHire""[^>]*>\s*<value>([^<]*)<").Groups[1].Value;
            Assert.Matches(resx.Contains(".fr.") ? "Aucun courriel" : "Nothing is emailed", newHire);
        }
    }

    /// <summary>LR2-01: the app runs in UTC on Azure; "today" is the Eastern date (OntarioClock), never the server's
    /// date. The holiday pay tools took DateTime.Today: from 7 or 8 pm the default holiday skipped today's, and on
    /// 31 December evening the list started at next year.</summary>
    [Fact]
    public void LR2_01_no_page_takes_the_server_date_for_today()
    {
        foreach (var (path, text) in Sources("Complice.Web").Concat(Sources("Complice.Core")))
        {
            if (path.EndsWith("OntarioClock.cs")) continue;
            Assert.False(Regex.IsMatch(text, @"DateTime\.(Today|Now)\b"), $"{path} uses the server's date");
        }
    }

    /// <summary>LR2-05: in the data export, a text starting with a tab or a carriage return also gets the leading
    /// apostrophe (OWASP CSV injection), as text starting with = + - @ already did.</summary>
    [Fact]
    public void LR2_05_the_csv_export_neutralises_every_formula_start()
    {
        var source = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Account", "BusinessExport.cs"));
        var rule = Regex.Match(source, @"string s when s\.Length > 0 && s\[0\] is (?<chars>[^=]+?=[^>]*?) => ""'"" \+ s").Groups["chars"].Value;
        foreach (var start in new[] { "'='", "'+'", "'-'", "'@'", @"'\t'", @"'\r'" })
            Assert.Contains(start, rule);
    }

    // LR2-04 (owner report; Director decision 2026-12-16): the Québec harassment policy's Annexe 2 ends with
    // "{name}, {title}. Signature : ____ Date : ____" lines, read on screen as an empty signature and date. The text is
    // never changed; only how the pair is drawn.

    private static string QuebecHarassmentBody(string culture) => File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "LawChanges",
        "2026-12-16-template-qc-harassment_policy-2026.3", $"body.{culture}.md"));

    private static IReadOnlyList<Complice.Core.Policies.DocumentBlock> Annexe(string culture) =>
        Complice.Core.Policies.TemplateRenderer.Render(QuebecHarassmentBody(culture), new Dictionary<string, string?>
        {
            ["business_name"] = "Café Côté", ["report_to_name"] = "Sophie Tremblay", ["report_to_title"] = "Directrice",
            ["alternate_name"] = "Madeleine Ducharme", ["alternate_title"] = "Superviseure", ["signed_by_name"] = "Sophie Tremblay",
            ["signed_by_title"] = "Directrice", ["adopted_on"] = "16 décembre 2026",
        }, field => $"[{field}]");

    private static readonly Complice.Core.Policies.SignatureLineSigner Sophie = new("sophie  TREMBLAY", new DateOnly(2026, 12, 16), false);

    /// <summary>(a) The person named on the line signed this adopted policy (name matched with case, accents and
    /// spaces ignored): the line reads "signed electronically on {date}", on screen and in the binder.</summary>
    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void LR2_04a_a_signature_pair_reads_as_signed_when_the_named_person_signed(string culture)
    {
        var blocks = Annexe(culture);
        Assert.True(Complice.Core.Policies.SignatureLines.AnyIn(blocks));
        var lines = blocks.Where(b => b.Segments.Any(s => Complice.Core.Policies.SignatureLines.Pair().IsMatch(s.Text))).ToList();
        Assert.Equal(2, lines.Count);
        Assert.Equal("Sophie Tremblay", Complice.Core.Policies.SignatureLines.NameOn(lines[0]));
        Assert.Equal("helene cote", Complice.Core.Policies.SignatureLines.NameKey(" Hélène   CÔTÉ "));

        var printed = Complice.Core.Policies.SignatureLines.ForPrint(blocks, [Sophie], s => $"SIGNED {s.SignedOn:yyyy-MM-dd}");
        var text = Complice.Core.Policies.TemplateRenderer.ToPlainText(printed);
        Assert.Contains("Sophie Tremblay, Directrice. SIGNED 2026-12-16", text);
        Assert.Matches("Madeleine Ducharme, Superviseure\\. Signature[  ]?: _+ Date[  ]?: _+", text);   // (c) not signed: lines kept
    }

    /// <summary>(b) Nobody on the line signed: on screen a muted "to come (electronic signature or printed copy)",
    /// with the real lines kept for printing (c); the texts never name Complice (the policy is the business's).</summary>
    [Fact]
    public void LR2_04b_an_unsigned_pair_reads_to_come_on_screen_and_keeps_its_lines_on_paper()
    {
        var blocks = Annexe("fr");
        var line = blocks.First(b => b.Segments.Any(s => Complice.Core.Policies.SignatureLines.Pair().IsMatch(s.Text)));
        var parts = line.Segments.SelectMany(s => Complice.Core.Policies.SignatureLines.Split(line, s, [])).ToList();
        var pair = Assert.Single(parts.OfType<Complice.Core.Policies.SignatureLine>());
        Assert.Null(pair.Signer);
        Assert.Matches("^Signature : _+ Date : _+$", pair.Original);

        var partial = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "Shared", "_PolicyDocument.cshtml"));
        Assert.Contains("text-muted d-print-none\\\" data-signature-to-come", partial);
        Assert.Contains("d-none d-print-inline\\\" data-signature-paper>{Encode(line.Original)}", partial);
        foreach (var resx in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var all = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Resources", resx));
            foreach (var key in new[] { "SignatureLineSigned", "SignatureLineSignedPaper", "SignatureLineToCome" })
            {
                var value = Regex.Match(all, $@"name=""{key}""[^>]*>\s*<value>([^<]*)<").Groups[1].Value;
                Assert.StartsWith("Signature", value);
                Assert.DoesNotContain("Complice", value);
            }
        }
    }

    /// <summary>(c) Display only: drawing never changes the text that is signed and hashed. With nobody signed the
    /// printed blocks are the rendered ones, character for character; every "___" line of every template is such a pair.</summary>
    [Fact]
    public void LR2_04c_the_signed_text_is_unchanged_and_every_blank_line_is_a_recognised_pair()
    {
        foreach (var culture in new[] { "fr", "en" })
        {
            var blocks = Annexe(culture);
            var before = Complice.Core.Policies.TemplateRenderer.ToPlainText(blocks);
            var printed = Complice.Core.Policies.SignatureLines.ForPrint(blocks, [], _ => "x");
            Assert.Equal(before, Complice.Core.Policies.TemplateRenderer.ToPlainText(printed));
        }
        var bodies = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Database", "LawChanges"), "body.*.md", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .Concat(Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Database", "Seed"), "Templates*.sql").Select(File.ReadAllText));
        foreach (var line in bodies.SelectMany(b => b.Split('\n')).Where(l => l.Contains("___")))
            Assert.Matches(Complice.Core.Policies.SignatureLines.Pair(), line);
    }
}
