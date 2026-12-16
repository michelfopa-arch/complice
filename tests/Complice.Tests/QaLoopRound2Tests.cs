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

    /// <summary>LR2-04 (owner report): the current Québec harassment policy (2026.3) ended with empty lines
    /// "Signature : ____ Date : ____" on every page and PDF. The current version of every template has no blank line
    /// to fill by hand: every blank is a field filled from the form.</summary>
    [Fact]
    public void LR2_04_no_current_template_has_an_empty_signature_or_date_line()
    {
        var folders = Directory.GetDirectories(Path.Combine(Root(), "src", "Complice.Database", "LawChanges"), "*-template-*");
        var latest = folders
            .Select(f => (Folder: f, Match: Regex.Match(Path.GetFileName(f), @"^\d{4}-\d{2}-\d{2}-template-(?<t>.+)-(?<v>\d{4}\.\d+)$")))
            .Where(x => x.Match.Success)
            .GroupBy(x => x.Match.Groups["t"].Value)
            .Select(g => g.OrderBy(x => Version.Parse(x.Match.Groups["v"].Value)).Last().Folder)
            .ToList();
        Assert.Contains(latest, f => f.EndsWith("qc-harassment_policy-2026.4"));
        foreach (var folder in latest)
        foreach (var body in Directory.GetFiles(folder, "body.*.md"))
            Assert.DoesNotContain("___", File.ReadAllText(body));
    }

    /// <summary>LR2-03: adding a person emails nothing (only "Send for signature" does); the message after adding says
    /// so, in both languages, and points to the policies when there is nothing to send yet.</summary>
    [Fact]
    public void LR2_03_the_message_after_adding_a_person_says_nothing_was_emailed()
    {
        var view = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Pages", "App", "Employees.cshtml"));
        Assert.Contains("EmployeeAddedNothingSent", view);
        Assert.Contains("data-added-adopt", view);
        foreach (var resx in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var text = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Resources", resx));
            Assert.Contains("name=\"EmployeeAddedNothingSent\"", text);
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
}
