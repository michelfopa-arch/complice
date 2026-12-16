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
}
