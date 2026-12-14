using System.IO.Compression;
using System.Text;
using Complice.Core.Employees;

namespace Complice.Tests;

/// <summary>Reading a list of employees from CSV or Excel (roadmap #42). No database: nothing is saved by the preview.</summary>
public class EmployeeImportTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);
    private static readonly HashSet<string> NoneTaken = new(StringComparer.OrdinalIgnoreCase);

    private static ImportPreview Preview(string csv, ISet<string>? taken = null, string fileName = "list.csv") =>
        EmployeeImport.Preview(EmployeeImport.ReadRows(Encoding.UTF8.GetBytes(csv), fileName), taken ?? NoneTaken, "en", Today);

    [Fact]
    public void English_columns_with_quotes_and_blank_rows_are_read()
    {
        var preview = Preview("Name,Email,Language,Job title,Start date\r\n\"Martin, Alex\",Alex@Example.ca,French,\"Cook \"\"line\"\"\",2025-03-14\r\n\r\nBea Lee,,,,\r\n");

        Assert.Equal(ImportFileProblem.None, preview.Problem);
        Assert.Equal(
            [new ImportRow(2, "Martin, Alex", "alex@example.ca", "Cook \"line\"", "fr", new DateOnly(2025, 3, 14)),
             new ImportRow(4, "Bea Lee", null, null, "en", null)],
            preview.Rows);
    }

    [Fact]
    public void French_columns_with_semicolons_first_and_last_names_and_a_Windows_Latin_file_are_read()
    {
        var bytes = Encoding.Latin1.GetBytes("Prénom;Nom;Courriel;Langue;Date d'embauche\nÉmilie;Côté;emilie@exemple.ca;fr;2024-1-5\n");

        var preview = EmployeeImport.Preview(EmployeeImport.ReadRows(bytes, "liste.csv"), NoneTaken, "en", Today);

        var row = Assert.Single(preview.Rows);
        Assert.Equal(("Émilie Côté", "emilie@exemple.ca", "fr", new DateOnly(2024, 1, 5)), (row.FullName, row.Email, row.Culture, row.StartedOn!.Value));
    }

    [Fact]
    public void Each_problem_skips_its_row_with_the_reason()
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "taken@example.ca" };
        var preview = Preview("""
            Name,Email,Start date
            ,nobody@example.ca,
            Bad Email,not-an-email,
            First,same@example.ca,
            Second,SAME@example.ca,
            Already,taken@example.ca,
            Old,,1949-12-31
            Later,,2028-01-01
            Words,,14 March 2025
            Slashes,,15/03/2024
            Fine,fine@example.ca,2027-06-01
            """, taken);

        Assert.Equal(
            [ImportProblem.NameMissing, ImportProblem.EmailInvalid, ImportProblem.None, ImportProblem.EmailRepeated, ImportProblem.EmailTaken,
             ImportProblem.DateInvalid, ImportProblem.DateInvalid, ImportProblem.DateFormat, ImportProblem.DateFormat, ImportProblem.None],
            preview.Rows.Select(r => r.Problem));
        Assert.Equal(["First", "Fine"], preview.ToAdd.Select(r => r.FullName));
    }

    [Theory]
    [InlineData("", ImportFileProblem.Empty)]
    [InlineData("Email,Language\na@example.ca,en\n", ImportFileProblem.NoNameColumn)]
    public void A_file_without_names_is_refused(string csv, ImportFileProblem problem) =>
        Assert.Equal(problem, Preview(csv).Problem);

    [Fact]
    public void Too_many_rows_and_unreadable_workbooks_are_refused()
    {
        var many = "Name\n" + string.Concat(Enumerable.Range(1, EmployeeImport.MaxRows + 1).Select(i => $"Person {i}\n"));
        Assert.Equal(ImportFileProblem.TooManyRows, Preview(many).Problem);
        Assert.Equal(ImportFileProblem.Unreadable, Preview("not a workbook", fileName: "list.xlsx").Problem);
        Assert.Equal(ImportFileProblem.Unreadable,
            EmployeeImport.Preview(EmployeeImport.ReadRows([(byte)'P', (byte)'K', 3, 4, 0, 0], "list.xlsx"), NoneTaken, "en", Today).Problem);
    }

    [Fact]
    public void An_Excel_workbook_is_read_from_its_first_sheet_with_shared_text_and_date_cells()
    {
        var preview = EmployeeImport.Preview(EmployeeImport.ReadRows(Workbook(), "staff.xlsx"), NoneTaken, "fr", Today);

        Assert.Equal(ImportFileProblem.None, preview.Problem);
        Assert.Equal(
            [new ImportRow(2, "Alex Martin", "alex@example.ca", null, "en", new DateOnly(2025, 3, 14)),
             new ImportRow(4, "Inline Name", null, null, "fr", null)],
            preview.Rows);
    }

    // Workbooks past the reading limits (rows, columns, shared texts, unpacked size) are shown as unreadable.

    private const string Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static ImportFileProblem ProblemOf(byte[] workbook) =>
        EmployeeImport.Preview(EmployeeImport.ReadRows(workbook, "staff.xlsx"), NoneTaken, "en", Today).Problem;

    private static string Sheet(string rows) => $"""<worksheet xmlns="{Ns}"><sheetData><row r="1"><c r="A1" t="inlineStr"><is><t>Name</t></is></c></row>{rows}</sheetData></worksheet>""";

    [Theory]
    [InlineData("""<row r="2000000000"><c r="A2000000000" t="inlineStr"><is><t>Far</t></is></c></row>""")]
    [InlineData("""<row r="99999999999999"><c t="inlineStr"><is><t>Overflow</t></is></c></row>""")]
    [InlineData("""<row r="10001"><c r="A10001" t="inlineStr"><is><t>Just past</t></is></c></row>""")]
    [InlineData("""<row r="2"><c r="ZZZZZZ2" t="inlineStr"><is><t>Wide</t></is></c></row>""")]
    [InlineData("""<row r="2"><c r="ZZZZZZZZZZZZ2" t="inlineStr"><is><t>Overflow</t></is></c></row>""")]
    [InlineData("""<row r="2"><c r="GS2" t="inlineStr"><is><t>Column 201</t></is></c></row>""")]
    public void A_workbook_naming_a_huge_row_or_column_is_unreadable(string rows)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(ImportFileProblem.Unreadable, ProblemOf(Workbook(sheet: Sheet(rows))));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"took {watch.Elapsed}");
    }

    [Fact]
    public void Rows_and_columns_inside_the_limits_are_still_read()
    {
        var rows = $"""<row r="{EmployeeImport.MaxSheetRow}"><c r="A{EmployeeImport.MaxSheetRow}" t="inlineStr"><is><t>Last row</t></is></c><c r="GR{EmployeeImport.MaxSheetRow}" t="inlineStr"><is><t>x</t></is></c></row>""";
        var preview = EmployeeImport.Preview(EmployeeImport.ReadRows(Workbook(sheet: Sheet(rows)), "staff.xlsx"), NoneTaken, "en", Today);
        Assert.Equal(ImportFileProblem.None, preview.Problem);
        Assert.Equal("Last row", Assert.Single(preview.Rows).FullName);
    }

    [Fact]
    public void A_part_that_unpacks_past_the_limit_is_unreadable()
    {
        // About 6 MB of spaces inside one shared string: a few kilobytes once compressed.
        var large = $"""<sst xmlns="{Ns}"><si><t>{new string(' ', 6_000_000)}</t></si></sst>""";
        var workbook = Workbook(sharedStrings: large);
        Assert.True(workbook.Length < 100_000, $"the test file is {workbook.Length} bytes");
        Assert.Equal(ImportFileProblem.Unreadable, ProblemOf(workbook));
    }

    [Fact]
    public void Parts_that_unpack_too_large_together_are_unreadable()
    {
        // Each part is under the per-part limit; together they pass the total.
        var padding = new string(' ', 4_000_000);
        var workbook = Workbook(
            sharedStrings: $"""<sst xmlns="{Ns}"><si><t>Name</t></si></sst><!--{padding}-->""",
            styles: $"""<styleSheet xmlns="{Ns}"><cellXfs count="1"><xf numFmtId="0"/></cellXfs></styleSheet><!--{padding}-->""",
            sheet: $"""{Sheet("")}<!--{padding}-->""");
        Assert.Equal(ImportFileProblem.Unreadable, ProblemOf(workbook));
    }

    [Fact]
    public void A_part_whose_header_understates_its_size_is_unreadable()
    {
        var workbook = Workbook(sharedStrings: $"""<sst xmlns="{Ns}"><si><t>{new string(' ', 6_000_000)}</t></si></sst>""");
        // Rewrite the sizes the zip announces for that part to 100 bytes, in its local header and in the central directory.
        var name = Encoding.ASCII.GetBytes("xl/sharedStrings.xml");
        for (var i = 0; i + 46 < workbook.Length; i++)
        {
            var local = BitConverter.ToUInt32(workbook, i) == 0x04034b50 && workbook.AsSpan(i + 30, name.Length).SequenceEqual(name);
            var central = BitConverter.ToUInt32(workbook, i) == 0x02014b50 && workbook.AsSpan(i + 46, name.Length).SequenceEqual(name);
            if (local) BitConverter.GetBytes(100u).CopyTo(workbook, i + 22);
            if (central) BitConverter.GetBytes(100u).CopyTo(workbook, i + 24);
        }
        Assert.Equal(ImportFileProblem.Unreadable, ProblemOf(workbook));
    }

    [Fact]
    public void Too_many_shared_strings_are_unreadable()
    {
        var many = $"""<sst xmlns="{Ns}">{string.Concat(Enumerable.Repeat("<si/>", EmployeeImport.MaxSharedStrings + 1))}</sst>""";
        Assert.Equal(ImportFileProblem.Unreadable, ProblemOf(Workbook(sharedStrings: many)));
    }

    /// <summary>A minimal .xlsx: a shared-string header, a date cell styled as a date (serial 45730 = 2025-03-14), a skipped row 3 and an inline string.
    /// A test may replace one of its parts.</summary>
    private static byte[] Workbook(string? sheet = null, string? sharedStrings = null, string? styles = null)
    {
        const string ns = Ns;
        var parts = new Dictionary<string, string>
        {
            ["xl/workbook.xml"] = $"""<workbook xmlns="{ns}" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Staff" sheetId="1" r:id="rId7"/></sheets></workbook>""",
            ["xl/_rels/workbook.xml.rels"] = """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId7" Type="worksheet" Target="worksheets/staff.xml"/></Relationships>""",
            ["xl/sharedStrings.xml"] = sharedStrings ?? $"""<sst xmlns="{ns}"><si><t>Name</t></si><si><t>Email</t></si><si><r><t>Start </t></r><r><t>date</t></r></si><si><t>Alex Martin</t></si><si><t>Language</t></si></sst>""",
            ["xl/styles.xml"] = styles ?? $"""<styleSheet xmlns="{ns}"><cellXfs count="2"><xf numFmtId="0"/><xf numFmtId="14"/></cellXfs></styleSheet>""",
            ["xl/worksheets/staff.xml"] = sheet ?? $"""
                <worksheet xmlns="{ns}"><sheetData>
                <row r="1"><c r="A1" t="s"><v>0</v></c><c r="B1" t="s"><v>1</v></c><c r="C1" t="s"><v>2</v></c><c r="D1" t="s"><v>4</v></c></row>
                <row r="2"><c r="A2" t="s"><v>3</v></c><c r="B2" t="inlineStr"><is><t>alex@example.ca</t></is></c><c r="C2" s="1"><v>45730</v></c><c r="D2" t="inlineStr"><is><t>EN</t></is></c></row>
                <row r="4"><c r="A4" t="inlineStr"><is><t>Inline   Name</t></is></c></row>
                </sheetData></worksheet>
                """,
        };
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, xml) in parts)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
                writer.Write(xml);
            }
        }
        return stream.ToArray();
    }
}
