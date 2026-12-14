using System.Globalization;
using System.IO.Compression;
using System.Net.Mail;
using System.Text;
using System.Xml;

namespace Complice.Core.Employees;

/// <summary>Why a row of an imported list is skipped. Each has a message in the app's resources (ImportSkip_*).</summary>
/// <remarks>DateFormat: the start date is written in a way that cannot be read for sure (15/03/2024 is day-month or month-day,
/// QA2-006); DateInvalid: it is read, but before 1950 or more than a year ahead.</remarks>
public enum ImportProblem { None, NameMissing, EmailInvalid, EmailRepeated, EmailTaken, DateInvalid, DateFormat }

/// <summary>One person read from the file. <paramref name="Line"/> is the row number as the spreadsheet shows it.</summary>
public sealed record ImportRow(
    int Line, string FullName, string? Email, string? JobTitle, string Culture, DateOnly? StartedOn, ImportProblem Problem = ImportProblem.None)
{
    public bool IsValid => Problem == ImportProblem.None;
}

public enum ImportFileProblem { None, Empty, Unreadable, NoNameColumn, TooManyRows }

public sealed record ImportPreview(ImportFileProblem Problem, IReadOnlyList<ImportRow> Rows)
{
    public IEnumerable<ImportRow> ToAdd => Rows.Where(r => r.IsValid);
    public IEnumerable<ImportRow> Skipped => Rows.Where(r => !r.IsValid);
}

/// <summary>
/// Reads a list of employees from a CSV file or an Excel workbook (.xlsx, first sheet), roadmap #42. The first row names
/// the columns, in English or French: name (or first name and last name), email, language, job title, start date.
/// Nothing is saved here: <see cref="Preview"/> says who would be added and who is skipped, and why.
/// </summary>
public static class EmployeeImport
{
    public const int MaxBytes = 1_000_000;
    public const int MaxRows = 500;

    // Limits while reading a workbook: on rows, columns, shared texts and unpacked size. Reading stops as soon as one
    // is passed, before anything is built, and the file is shown as unreadable.
    /// <summary>A row past this cannot belong to a list of at most <see cref="MaxRows"/> people, blank lines included.</summary>
    public const int MaxSheetRow = 10_000;
    /// <summary>Column "GR": far more than a list of employees has.</summary>
    public const int MaxColumns = 200;
    public const int MaxSharedStrings = 50_000;
    /// <summary>The most one part of the workbook may unpack to, as its header says and as it really reads.</summary>
    public const long MaxEntryBytes = 5_000_000;
    /// <summary>The most all the parts read together may unpack to.</summary>
    public const long MaxUnpackedBytes = 10_000_000;

    private enum Column { FullName, FirstName, LastName, Email, Culture, JobTitle, StartedOn }

    // Header words, compared without accents, case, spaces or punctuation.
    private static readonly Dictionary<string, Column> Headers = new()
    {
        ["name"] = Column.FullName, ["fullname"] = Column.FullName, ["employee"] = Column.FullName, ["employeename"] = Column.FullName,
        ["nomcomplet"] = Column.FullName, ["employe"] = Column.FullName, ["personne"] = Column.FullName,
        ["firstname"] = Column.FirstName, ["givenname"] = Column.FirstName, ["prenom"] = Column.FirstName,
        ["lastname"] = Column.LastName, ["surname"] = Column.LastName, ["familyname"] = Column.LastName, ["nomdefamille"] = Column.LastName,
        ["email"] = Column.Email, ["emailaddress"] = Column.Email, ["courriel"] = Column.Email, ["adressecourriel"] = Column.Email,
        ["adressedecourriel"] = Column.Email, ["mail"] = Column.Email,
        ["language"] = Column.Culture, ["preferredlanguage"] = Column.Culture, ["langue"] = Column.Culture,
        ["jobtitle"] = Column.JobTitle, ["job"] = Column.JobTitle, ["title"] = Column.JobTitle, ["position"] = Column.JobTitle,
        ["poste"] = Column.JobTitle, ["titre"] = Column.JobTitle, ["fonction"] = Column.JobTitle,
        ["startdate"] = Column.StartedOn, ["started"] = Column.StartedOn, ["startedon"] = Column.StartedOn, ["hiredate"] = Column.StartedOn,
        ["hired"] = Column.StartedOn, ["datedembauche"] = Column.StartedOn, ["dateembauche"] = Column.StartedOn,
        ["datededebut"] = Column.StartedOn, ["debut"] = Column.StartedOn, ["embauche"] = Column.StartedOn,
    };

    /// <summary>The cells of each row of a .xlsx or .csv file. Null when the file cannot be read.</summary>
    public static List<string[]>? ReadRows(byte[] content, string fileName)
    {
        try
        {
            var isZip = content.Length > 4 && content[0] == 'P' && content[1] == 'K';
            if (isZip) return ReadXlsx(content);
            return fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ? null : ReadCsv(Decode(content));
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException or FormatException or IOException or OverflowException)
        {
            return null;
        }
    }

    /// <summary>
    /// Who would be added. <paramref name="takenEmails"/>: emails of the business's employees, archived ones included
    /// (an email is used once per business). <paramref name="defaultCulture"/>: the language when the cell is empty.
    /// </summary>
    public static ImportPreview Preview(List<string[]>? rows, ISet<string> takenEmails, string defaultCulture, DateOnly today)
    {
        if (rows is null) return new(ImportFileProblem.Unreadable, []);
        var filled = rows.Select((cells, index) => (Cells: cells, Line: index + 1))
                         .Where(r => r.Cells.Any(c => !string.IsNullOrWhiteSpace(c))).ToList();
        if (filled.Count == 0) return new(ImportFileProblem.Empty, []);

        var columns = MapHeader(filled[0].Cells);
        if (!columns.ContainsKey(Column.FullName) && !columns.ContainsKey(Column.FirstName) && !columns.ContainsKey(Column.LastName))
            return new(ImportFileProblem.NoNameColumn, []);
        if (filled.Count - 1 > MaxRows) return new(ImportFileProblem.TooManyRows, []);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<ImportRow>();
        foreach (var (cells, line) in filled.Skip(1))
        {
            string? Cell(Column column) =>
                columns.TryGetValue(column, out var i) && i < cells.Length && !string.IsNullOrWhiteSpace(cells[i])
                    ? Collapse(cells[i])
                    : null;

            var name = Cell(Column.FullName) ?? string.Join(" ", new[] { Cell(Column.FirstName), Cell(Column.LastName) }.OfType<string>());
            var email = Cell(Column.Email);
            var (startedOn, dateReadable) = ParseDate(Cell(Column.StartedOn));
            var row = new ImportRow(line, Truncate(name, 200), email?.ToLowerInvariant(), Truncate(Cell(Column.JobTitle), 100),
                ParseCulture(Cell(Column.Culture)) ?? defaultCulture, startedOn);

            var problem =
                row.FullName.Length == 0 ? ImportProblem.NameMissing
                : email is not null && !IsEmail(email) ? ImportProblem.EmailInvalid
                : email is not null && !seen.Add(email) ? ImportProblem.EmailRepeated
                : email is not null && takenEmails.Contains(email) ? ImportProblem.EmailTaken
                : !dateReadable ? ImportProblem.DateFormat
                : startedOn < new DateOnly(1950, 1, 1) || startedOn > today.AddYears(1) ? ImportProblem.DateInvalid
                : ImportProblem.None;
            result.Add(row with { Problem = problem });
        }
        return new(ImportFileProblem.None, result);
    }

    private static Dictionary<Column, int> MapHeader(string[] header)
    {
        var columns = new Dictionary<Column, int>();
        var words = header.Select(Key).ToList();
        var hasFirstName = words.Any(w => Headers.GetValueOrDefault(w) == Column.FirstName);
        for (var i = 0; i < words.Count; i++)
        {
            // Beside a first name, "nom" (French) or "name" is the last name; alone, it is the whole name.
            Column? column = words[i] is "nom" ? (hasFirstName ? Column.LastName : Column.FullName)
                : Headers.TryGetValue(words[i], out var known) ? (known == Column.FullName && hasFirstName && words[i] == "name" ? Column.LastName : known)
                : null;
            if (column is { } c) columns.TryAdd(c, i);
        }
        return columns;
    }

    private static string Key(string header)
    {
        var text = header.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(text.Where(ch => char.IsLetterOrDigit(ch) && CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    private static string? ParseCulture(string? value) => value is null ? null : Key(value) switch
    {
        "en" or "eng" or "english" or "anglais" or "a" => "en",
        "fr" or "fra" or "fre" or "french" or "francais" or "f" => "fr",
        _ => null,
    };

    /// <summary>A start date: yyyy-MM-dd (the Canadian default in Excel and Windows), or a date cell of a workbook.</summary>
    private static (DateOnly? Date, bool Readable) ParseDate(string? value)
    {
        if (value is null) return (null, true);
        string[] formats = ["yyyy-MM-dd", "yyyy-M-d", "yyyy/MM/dd", "yyyy/M/d", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"];
        if (DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return (DateOnly.FromDateTime(date), true);  // the range (as tenant.Employee_Save: from 1950 to a year ahead) is checked in Preview
        return (null, false);
    }

    private static bool IsEmail(string email) =>
        email.Length <= 256 && MailAddress.TryCreate(email, out var parsed) && parsed.Address == email && email.Contains('.', StringComparison.Ordinal);

    private static string Collapse(string value) => string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(value))]
    private static string? Truncate(string? value, int max) => value is null ? null : value.Length > max ? value[..max] : value;

    // --- CSV ---

    /// <summary>UTF-8 (with or without its mark); a file that is not valid UTF-8 is read as Windows Latin, as older Excel saves it.</summary>
    private static string Decode(byte[] content)
    {
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(content).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(content);
        }
    }

    /// <summary>Commas or semicolons (French Excel), whichever the first line has more of; quotes as Excel writes them.</summary>
    private static List<string[]> ReadCsv(string text)
    {
        var firstLine = text.Split('\n')[0];
        var separator = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : firstLine.Contains('\t') && !firstLine.Contains(',') ? '\t' : ',';
        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"' && cell.Length == 0) quoted = true;
            else if (c == separator) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                rows.Add([.. row]); row.Clear();
            }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add([.. row]); }
        return rows;
    }

    // --- Excel (.xlsx) ---

    /// <summary>The first sheet of a workbook. Text, numbers and date cells (shown as yyyy-MM-dd); no formulas are run.</summary>
    private static List<string[]> ReadXlsx(byte[] content)
    {
        using var zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
        var budget = new UnpackBudget();
        var shared = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") is { } sharedEntry)
        {
            using var reader = XmlReader.Create(budget.Open(sharedEntry), Settings);
            while (reader.ReadToFollowing("si", Main))
            {
                if (shared.Count >= MaxSharedStrings) throw new InvalidDataException("Too many shared strings.");
                shared.Add(Text(reader.ReadSubtree()));
            }
        }
        var dateStyles = DateStyles(zip, budget);
        var sheet = zip.GetEntry(FirstSheetPath(zip, budget)) ?? throw new InvalidDataException("no sheet");

        var rows = new SortedDictionary<int, SortedDictionary<int, string>>();
        using (var reader = XmlReader.Create(budget.Open(sheet), Settings))
        {
            var nextRow = 1;
            while (reader.ReadToFollowing("row", Main))
            {
                // A row without a number follows the one before; a number that is not one (too long, signed) is refused.
                var rowNumber = reader.GetAttribute("r") is not { } attribute ? nextRow
                    : int.TryParse(attribute, NumberStyles.None, CultureInfo.InvariantCulture, out var r) ? r : -1;
                if (rowNumber is < 1 or > MaxSheetRow) throw new InvalidDataException("Row number out of range.");
                nextRow = rowNumber + 1;
                var cells = new SortedDictionary<int, string>();
                using var rowReader = reader.ReadSubtree();
                var nextColumn = 0;
                while (rowReader.ReadToFollowing("c", Main))
                {
                    var column = ColumnIndex(rowReader.GetAttribute("r")) ?? nextColumn;
                    if (column >= MaxColumns) throw new InvalidDataException("Column out of range.");
                    nextColumn = column + 1;
                    var type = rowReader.GetAttribute("t");
                    var style = int.TryParse(rowReader.GetAttribute("s"), out var s) ? s : 0;
                    using var cellReader = rowReader.ReadSubtree();
                    string? value = null;
                    if (type == "inlineStr") value = Text(cellReader);
                    else if (cellReader.ReadToFollowing("v", Main)) value = cellReader.ReadElementContentAsString();
                    if (value is null) continue;
                    if (type == "s") value = int.TryParse(value, out var index) && index >= 0 && index < shared.Count ? shared[index] : "";
                    else if (type is null or "n" && dateStyles.Contains(style)
                             && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial) && serial is > 0 and < 2958466)
                        value = DateTime.FromOADate(serial).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    cells[column] = value;
                }
                rows[rowNumber] = cells;
            }
        }
        if (rows.Count == 0) return [];
        var result = new List<string[]>();
        for (var number = 1; number <= rows.Keys.Max(); number++)
        {
            if (!rows.TryGetValue(number, out var cells) || cells.Count == 0) { result.Add([]); continue; }
            var row = new string[cells.Keys.Max() + 1];
            for (var i = 0; i < row.Length; i++) row[i] = cells.GetValueOrDefault(i) ?? "";
            result.Add(row);
        }
        return result;
    }

    /// <summary>
    /// Opens the parts of one workbook within <see cref="MaxEntryBytes"/> each and <see cref="MaxUnpackedBytes"/> in all:
    /// the size a part's header announces is checked before it is opened, and the bytes really unpacked while it is read
    /// (a header can lie). Past a limit, reading throws <see cref="InvalidDataException"/>: the file is unreadable.
    /// </summary>
    private sealed class UnpackBudget
    {
        private long _left = MaxUnpackedBytes;

        public Stream Open(ZipArchiveEntry entry)
        {
            if (entry.Length > MaxEntryBytes || entry.Length > _left) throw new InvalidDataException("Workbook part too large.");
            return new LimitedStream(entry.Open(), this);
        }

        private void Take(int count, ref long entryLeft)
        {
            entryLeft -= count;
            _left -= count;
            if (entryLeft < 0 || _left < 0) throw new InvalidDataException("Workbook unpacks too large.");
        }

        private sealed class LimitedStream(Stream inner, UnpackBudget budget) : Stream
        {
            private long _entryLeft = MaxEntryBytes;

            public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

            public override int Read(Span<byte> buffer) => Count(inner.Read(buffer));

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
                Count(await inner.ReadAsync(buffer, cancellationToken));

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
                ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

            private int Count(int read)
            {
                budget.Take(read, ref _entryLeft);
                return read;
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing) inner.Dispose();
                base.Dispose(disposing);
            }
        }
    }

    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XmlReaderSettings Settings = new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = false };

    /// <summary>All the text runs of a shared or inline string, without phonetic hints.</summary>
    private static string Text(XmlReader reader)
    {
        var text = new StringBuilder();
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "rPh") { reader.Skip(); continue; }
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "t") text.Append(reader.ReadElementContentAsString());
        }
        return text.ToString();
    }

    /// <summary>"C12" → 2. Past <see cref="MaxColumns"/> it stops at <see cref="MaxColumns"/> (no overflow on "ZZZZZZZZ").</summary>
    private static int? ColumnIndex(string? reference)
    {
        if (string.IsNullOrEmpty(reference)) return null;
        var index = 0;
        foreach (var c in reference.TakeWhile(char.IsAsciiLetter))
        {
            index = index * 26 + (char.ToUpperInvariant(c) - 'A' + 1);
            if (index > MaxColumns) return MaxColumns;
        }
        return index == 0 ? null : index - 1;
    }

    /// <summary>The sheet the workbook lists first, from workbook.xml and its relationships.</summary>
    private static string FirstSheetPath(ZipArchive zip, UnpackBudget budget)
    {
        const string fallback = "xl/worksheets/sheet1.xml";
        if (zip.GetEntry("xl/workbook.xml") is not { } workbook || zip.GetEntry("xl/_rels/workbook.xml.rels") is not { } rels) return fallback;
        string? relationId;
        using (var reader = XmlReader.Create(budget.Open(workbook), Settings))
            relationId = reader.ReadToFollowing("sheet", Main)
                ? reader.GetAttribute("id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships")
                : null;
        if (relationId is null) return fallback;
        using (var reader = XmlReader.Create(budget.Open(rels), Settings))
        {
            while (reader.ReadToFollowing("Relationship", "http://schemas.openxmlformats.org/package/2006/relationships"))
            {
                if (reader.GetAttribute("Id") != relationId) continue;
                var target = reader.GetAttribute("Target") ?? "";
                return target.StartsWith('/') ? target.TrimStart('/') : "xl/" + target;
            }
        }
        return fallback;
    }

    /// <summary>The cell styles that show a date: built-in date formats 14 to 22, or a custom format with d, m and y.</summary>
    private static HashSet<int> DateStyles(ZipArchive zip, UnpackBudget budget)
    {
        var styles = new HashSet<int>();
        if (zip.GetEntry("xl/styles.xml") is not { } entry) return styles;
        var custom = new HashSet<int>();
        var formats = new List<int>();
        using (var reader = XmlReader.Create(budget.Open(entry), Settings))
        {
            while (reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element) continue;
                if (reader.LocalName == "numFmt" && int.TryParse(reader.GetAttribute("numFmtId"), out var id))
                {
                    var code = (reader.GetAttribute("formatCode") ?? "").ToLowerInvariant();
                    if (code.Contains('d') && code.Contains('y')) custom.Add(id);
                }
                else if (reader.LocalName == "cellXfs")
                {
                    using var xfs = reader.ReadSubtree();
                    while (xfs.ReadToFollowing("xf", Main))
                        formats.Add(int.TryParse(xfs.GetAttribute("numFmtId"), out var f) ? f : 0);
                }
            }
        }
        for (var i = 0; i < formats.Count; i++)
            if (formats[i] is >= 14 and <= 22 || custom.Contains(formats[i])) styles.Add(i);
        return styles;
    }
}
