using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Complice.Core.Policies;

namespace Complice.Core.LawChanges;

/// <summary>A field of a new template version: one blank the business fills in.</summary>
public sealed record LawChangeField
{
    public string Code { get; init; } = "";
    public int SortOrder { get; init; }
    public string LabelEn { get; init; } = "";
    public string LabelFr { get; init; } = "";
    public string? HintEn { get; init; }
    public string? HintFr { get; init; }
    public bool Required { get; init; } = true;
    public int MaxLength { get; init; } = 100;
    public string? DefaultValue { get; init; }
    /// <summary>Words to translate (a job title): the form shows an English and a French box.</summary>
    public bool Translatable { get; init; }
}

public sealed record LawChangeCondition(string Question, string Option);

public sealed record LawChangeSource(string TitleEn, string TitleFr, string UrlEn, string? UrlFr);

/// <summary>
/// One law change (roadmap #18), kept as a folder under src/Complice.Database/LawChanges: change.json, and for a
/// template the two texts body.en.md and body.fr.md. scripts/law-change.ps1 creates, checks and builds them into
/// Seed/LawChanges.sql, which every publish runs after the main seed files.
/// </summary>
public sealed record LawChange
{
    public const string TemplateKind = "template";
    public const string RuleKind = "rule";

    /// <summary>Placeholders the app fills itself; a template may use them without declaring a field.</summary>
    public static readonly string[] BuiltInPlaceholders =
        [TemplateRenderer.BusinessNameField, TemplateRenderer.AdoptedOnField, TemplateRenderer.PreparedOnField];

    /// <summary>The line of a Québec English template saying which version governs (legal review 2026-12-17, m-03).</summary>
    public const string UnofficialEnglishLine =
        "Unofficial English translation for information. The French version is the one given to staff and is the reference text.";

    public static readonly string[] Categories =
        ["policy", "posting", "training", "committee", "safety", "registration", "pay", "accessibility", "hiring", "language", "privacy"];   // as CK_Obligation_Category

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string Kind { get; init; } = "";
    public string Jurisdiction { get; init; } = "ON";
    /// <summary>Why the change, with the law or page it comes from: kept with the change, not shown to businesses.</summary>
    public string? Note { get; init; }

    // Template version
    public string? Template { get; init; }
    public string? VersionLabel { get; init; }
    public DateOnly? PublishedOn { get; init; }
    public string? ChangeSummaryEn { get; init; }
    public string? ChangeSummaryFr { get; init; }
    public List<LawChangeField> Fields { get; init; } = [];

    // Rule version
    public string? Obligation { get; init; }
    public DateOnly? EffectiveFrom { get; init; }
    public string? Category { get; init; }
    public int SortOrder { get; init; }
    public int? ReviewMonths { get; init; }
    public DateOnly? DueOn { get; init; }
    public string? TitleEn { get; init; }
    public string? TitleFr { get; init; }
    public string? SummaryEn { get; init; }
    public string? SummaryFr { get; init; }
    public List<LawChangeCondition> Conditions { get; init; } = [];
    public List<LawChangeSource> Sources { get; init; } = [];

    /// <summary>Template texts, read from body.en.md and body.fr.md (not part of change.json).</summary>
    [JsonIgnore] public string BodyEn { get; init; } = "";
    [JsonIgnore] public string BodyFr { get; init; } = "";
    /// <summary>The folder's name, used in messages and in the generated SQL.</summary>
    [JsonIgnore] public string Name { get; init; } = "";

    public static LawChange Load(string folder)
    {
        var change = JsonSerializer.Deserialize<LawChange>(File.ReadAllText(Path.Combine(folder, "change.json")), Json)
            ?? throw new InvalidDataException($"{folder}: change.json is empty.");
        string Read(string file) => File.Exists(Path.Combine(folder, file)) ? Normalize(File.ReadAllText(Path.Combine(folder, file))) : "";
        return change with { Name = Path.GetFileName(folder), BodyEn = Read("body.en.md"), BodyFr = Read("body.fr.md") };
    }

    /// <summary>Every change folder, in name order (names start with the date, so this is the order they happened).</summary>
    public static IReadOnlyList<LawChange> LoadAll(string root) =>
        Directory.Exists(root)
            ? Directory.GetDirectories(root).Order(StringComparer.Ordinal).Where(d => File.Exists(Path.Combine(d, "change.json"))).Select(Load).ToList()
            : [];

    public void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "change.json"), JsonSerializer.Serialize(this, Json) + "\n", new UTF8Encoding(false));
        if (Kind == TemplateKind)
        {
            File.WriteAllText(Path.Combine(folder, "body.en.md"), BodyEn + "\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "body.fr.md"), BodyFr + "\n", new UTF8Encoding(false));
        }
    }

    /// <summary>Line endings to \n and no trailing blank lines: the stored text is the same on every laptop.</summary>
    public static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd('\n', ' ', '\r');

    /// <summary>Checks that need no database: complete, both languages, placeholders matching the fields.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        void Need(bool ok, string message) { if (!ok) errors.Add(message); }

        Need(Jurisdiction is { Length: 2 } && Jurisdiction.All(char.IsAsciiLetterUpper), "jurisdiction must be two capital letters, such as ON.");
        if (Kind == TemplateKind)
        {
            Need(Template is { Length: > 0 } && Regex.IsMatch(Template, "^[a-z0-9_]+$"), "template must be a template code such as harassment_policy.");
            Need(VersionLabel is { } label && Regex.IsMatch(label, @"^\d{4}\.\d{1,3}$"), "versionLabel must look like 2027.1.");
            Need(PublishedOn is not null, "publishedOn is missing.");
            Need(!string.IsNullOrWhiteSpace(ChangeSummaryEn) && !string.IsNullOrWhiteSpace(ChangeSummaryFr), "changeSummaryEn and changeSummaryFr are required: businesses read them before adopting.");
            Need(BodyEn.Length > 0 && BodyFr.Length > 0, "body.en.md and body.fr.md must both have the text.");
            errors.AddRange(CheckFields());
            errors.AddRange(CheckPlaceholders());
            // A Québec English text has one line the French has no reason to have: it is an unofficial translation.
            var (en, fr) = (Shape(string.Join('\n', BodyEn.Split('\n').Where(l => l.Trim() != UnofficialEnglishLine))), Shape(BodyFr));
            Need(en == fr, $"the English and French texts differ in shape (English: {en}; French: {fr}): a heading or list item is missing in one language.");
        }
        else if (Kind == RuleKind)
        {
            Need(Obligation is { Length: > 0 } && Regex.IsMatch(Obligation, "^[a-z0-9_]+$"), "obligation must be an obligation code such as ohs_policy.");
            Need(EffectiveFrom is not null, "effectiveFrom is missing.");
            Need(Category is not null && Categories.Contains(Category), $"category must be one of: {string.Join(", ", Categories)}.");
            Need(!string.IsNullOrWhiteSpace(TitleEn) && !string.IsNullOrWhiteSpace(TitleFr), "titleEn and titleFr are required.");
            Need(!string.IsNullOrWhiteSpace(SummaryEn) && !string.IsNullOrWhiteSpace(SummaryFr), "summaryEn and summaryFr are required.");
            Need((TitleEn?.Length ?? 0) <= 200 && (TitleFr?.Length ?? 0) <= 200, "titles are at most 200 characters.");
            Need((SummaryEn?.Length ?? 0) <= 1000 && (SummaryFr?.Length ?? 0) <= 1000, "summaries are at most 1000 characters.");
            Need(ReviewMonths is null or > 0, "reviewMonths must be positive, or left out.");
            Need(DueOn is null || EffectiveFrom is null || DueOn >= EffectiveFrom, "dueOn cannot be before effectiveFrom.");
            Need(Sources.Count > 0, "at least one official source is required.");
            foreach (var s in Sources)
            {
                Need(!string.IsNullOrWhiteSpace(s.TitleEn) && !string.IsNullOrWhiteSpace(s.TitleFr), "every source needs titleEn and titleFr.");
                Need(IsHttps(s.UrlEn) && (s.UrlFr is null || IsHttps(s.UrlFr)), $"source URLs must start with https:// ({s.UrlEn}).");
            }
            Need(Conditions.Select(c => (c.Question, c.Option)).Distinct().Count() == Conditions.Count, "a condition is listed twice.");
        }
        else
        {
            errors.Add($"kind must be \"{TemplateKind}\" or \"{RuleKind}\".");
        }
        return errors;
    }

    private IEnumerable<string> CheckFields()
    {
        foreach (var f in Fields)
        {
            if (!Regex.IsMatch(f.Code, "^[a-z0-9_]{1,40}$")) yield return $"field \"{f.Code}\": codes are lowercase letters, digits and _.";
            if (BuiltInPlaceholders.Contains(f.Code)) yield return $"field \"{f.Code}\" is filled by the app: remove it from fields.";
            if (string.IsNullOrWhiteSpace(f.LabelEn) || string.IsNullOrWhiteSpace(f.LabelFr)) yield return $"field \"{f.Code}\" needs labelEn and labelFr.";
            if (f.MaxLength is < 1 or > 4000) yield return $"field \"{f.Code}\": maxLength must be between 1 and 4000.";
            // The sizes of rules.TemplateField: a longer text stops the database publish halfway.
            foreach (var (name, text, max) in new[] { ("labelEn", f.LabelEn, 200), ("labelFr", f.LabelFr, 200),
                         ("hintEn", f.HintEn, 300), ("hintFr", f.HintFr, 300), ("defaultValue", f.DefaultValue, 200) })
                if (text?.Length > max) yield return $"field \"{f.Code}\": {name} is {text.Length} characters, at most {max}.";
        }
        foreach (var dup in Fields.GroupBy(f => f.Code).Where(g => g.Count() > 1)) yield return $"field \"{dup.Key}\" is listed twice.";
    }

    private IEnumerable<string> CheckPlaceholders()
    {
        var declared = Fields.Select(f => f.Code).ToHashSet();
        foreach (var (language, body) in new[] { ("English", BodyEn), ("French", BodyFr) })
        {
            var used = Placeholders(body);
            foreach (var p in used.Where(p => !declared.Contains(p) && !BuiltInPlaceholders.Contains(p)))
                yield return $"the {language} text uses {{{{{p}}}}}, which is not in fields.";
            foreach (var f in declared.Where(f => !used.Contains(f)))
                yield return $"field \"{f}\" is never used in the {language} text.";
        }
    }

    public static HashSet<string> Placeholders(string body) =>
        Regex.Matches(body, @"\{\{([a-z0-9_]+)\}\}").Select(m => m.Groups[1].Value).ToHashSet();

    /// <summary>"3 headings, 7 list items, 9 paragraphs": both languages should have the same.</summary>
    public static string Shape(string body)
    {
        var lines = body.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var headings = lines.Count(l => l.StartsWith("## ", StringComparison.Ordinal));
        var items = lines.Count(l => l.StartsWith("- ", StringComparison.Ordinal));
        return $"{headings} headings, {items} list items, {lines.Count - headings - items} paragraphs";
    }

    private static bool IsHttps(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;

    /// <summary>The SQL that applies this change. Safe to run on every publish: it runs after the main seed files.</summary>
    public string ToSql()
    {
        var sql = new StringBuilder();
        sql.Append("-- ").Append(Name).Append('\n');
        if (Kind == TemplateKind) AppendTemplate(sql); else AppendRule(sql);
        return sql.Append('\n').ToString();
    }

    private void AppendTemplate(StringBuilder sql)
    {
        var where = $"t.[JurisdictionCode] = {S(Jurisdiction)} AND t.[TemplateCode] = {S(Template)}";
        var version = $"v.[TemplateId] = t.[TemplateId] AND v.[VersionLabel] = {S(VersionLabel)}";
        // A published version never changes: inserted once.
        sql.Append("INSERT INTO [rules].[TemplateVersion] ([TemplateId], [VersionLabel], [PublishedOn], [BodyEn], [BodyFr], [ChangeSummaryEn], [ChangeSummaryFr])\n")
           .Append($"SELECT t.[TemplateId], {S(VersionLabel)}, {D(PublishedOn)}, {S(BodyEn)}, {S(BodyFr)}, {S(ChangeSummaryEn)}, {S(ChangeSummaryFr)}\n")
           .Append($"FROM [rules].[Template] t\nWHERE {where}\n")
           .Append($"  AND NOT EXISTS (SELECT 1 FROM [rules].[TemplateVersion] v WHERE {version});\n");
        if (Fields.Count == 0) return;

        sql.Append("INSERT INTO [rules].[TemplateField] ([TemplateVersionId], [FieldCode], [SortOrder], [LabelEn], [LabelFr], [HintEn], [HintFr], [IsRequired], [MaxLength], [DefaultValue], [IsTranslatable])\n")
           .Append("SELECT v.[TemplateVersionId], f.[FieldCode], f.[SortOrder], f.[LabelEn], f.[LabelFr], f.[HintEn], f.[HintFr], f.[IsRequired], f.[MaxLength], f.[DefaultValue], f.[IsTranslatable]\n")
           .Append("FROM (VALUES\n")
           .AppendJoin(",\n", Fields.Select(f =>
               $"    ({S(f.Code)}, {f.SortOrder}, {S(f.LabelEn)}, {S(f.LabelFr)}, {S(f.HintEn)}, {S(f.HintFr)}, {B(f.Required)}, {f.MaxLength}, {S(f.DefaultValue)}, {B(f.Translatable)})"))
           .Append("\n) f ([FieldCode], [SortOrder], [LabelEn], [LabelFr], [HintEn], [HintFr], [IsRequired], [MaxLength], [DefaultValue], [IsTranslatable])\n")
           .Append($"JOIN [rules].[Template] t ON {where}\n")
           .Append($"JOIN [rules].[TemplateVersion] v ON {version}\n")
           .Append("WHERE NOT EXISTS (SELECT 1 FROM [rules].[TemplateField] x WHERE x.[TemplateVersionId] = v.[TemplateVersionId] AND x.[FieldCode] = f.[FieldCode]);\n");
        // TemplatesOntario.sql resets this flag from its own list on every publish; set it again for this version.
        var translatable = Fields.Where(f => f.Translatable).Select(f => S(f.Code)).ToList();
        sql.Append("UPDATE x SET [IsTranslatable] = CASE WHEN x.[FieldCode] IN (")
           .Append(translatable.Count == 0 ? "NULL" : string.Join(", ", translatable))
           .Append(") THEN 1 ELSE 0 END\n")
           .Append("FROM [rules].[TemplateField] x\n")
           .Append($"JOIN [rules].[TemplateVersion] v ON v.[TemplateVersionId] = x.[TemplateVersionId]\n")
           .Append($"JOIN [rules].[Template] t ON {version} AND {where};\n");
    }

    private void AppendRule(StringBuilder sql)
    {
        var key = $"[JurisdictionCode] = {S(Jurisdiction)} AND [ObligationCode] = {S(Obligation)}";
        var row = $"o.[JurisdictionCode] = {S(Jurisdiction)} AND o.[ObligationCode] = {S(Obligation)} AND o.[EffectiveFrom] = {D(EffectiveFrom)}";
        // The main seed re-applies its own rows, conditions and sources on every publish, so this runs every time too.
        sql.Append($"UPDATE [rules].[Obligation] SET [EffectiveTo] = {D(EffectiveFrom)}\n")
           .Append($"WHERE {key} AND [EffectiveFrom] < {D(EffectiveFrom)} AND ([EffectiveTo] IS NULL OR [EffectiveTo] > {D(EffectiveFrom)});\n")
           .Append("MERGE [rules].[Obligation] AS [target]\n")
           .Append($"USING (SELECT {S(Jurisdiction)} AS [JurisdictionCode], {S(Obligation)} AS [ObligationCode], {D(EffectiveFrom)} AS [EffectiveFrom]) AS [source]\n")
           .Append("ON [target].[JurisdictionCode] = [source].[JurisdictionCode] AND [target].[ObligationCode] = [source].[ObligationCode] AND [target].[EffectiveFrom] = [source].[EffectiveFrom]\n")
           .Append("WHEN MATCHED THEN\n")
           .Append($"    UPDATE SET [Category] = {S(Category)}, [SortOrder] = {SortOrder}, [ReviewMonths] = {N(ReviewMonths)}, [DueOn] = {D(DueOn)},\n")
           .Append($"               [TitleEn] = {S(TitleEn)}, [TitleFr] = {S(TitleFr)}, [SummaryEn] = {S(SummaryEn)}, [SummaryFr] = {S(SummaryFr)}\n")
           .Append("WHEN NOT MATCHED BY TARGET THEN\n")
           .Append("    INSERT ([JurisdictionCode], [ObligationCode], [Category], [SortOrder], [EffectiveFrom], [EffectiveTo], [ReviewMonths], [DueOn], [TitleEn], [TitleFr], [SummaryEn], [SummaryFr])\n")
           .Append($"    VALUES ({S(Jurisdiction)}, {S(Obligation)}, {S(Category)}, {SortOrder}, {D(EffectiveFrom)}, NULL, {N(ReviewMonths)}, {D(DueOn)}, {S(TitleEn)}, {S(TitleFr)}, {S(SummaryEn)}, {S(SummaryFr)});\n")
           .Append($"DELETE c FROM [rules].[ObligationCondition] c JOIN [rules].[Obligation] o ON o.[ObligationId] = c.[ObligationId] WHERE {row};\n")
           .Append($"DELETE s FROM [rules].[ObligationSource] s JOIN [rules].[Obligation] o ON o.[ObligationId] = s.[ObligationId] WHERE {row};\n");
        if (Conditions.Count > 0)
        {
            sql.Append("INSERT INTO [rules].[ObligationCondition] ([ObligationId], [JurisdictionCode], [QuestionCode], [OptionCode])\n")
               .Append($"SELECT o.[ObligationId], {S(Jurisdiction)}, c.[QuestionCode], c.[OptionCode]\nFROM (VALUES ")
               .AppendJoin(", ", Conditions.Select(c => $"({S(c.Question)}, {S(c.Option)})"))
               .Append($") c ([QuestionCode], [OptionCode])\nJOIN [rules].[Obligation] o ON {row};\n");
        }
        sql.Append("INSERT INTO [rules].[ObligationSource] ([ObligationId], [SortOrder], [TitleEn], [TitleFr], [UrlEn], [UrlFr])\n")
           .Append("SELECT o.[ObligationId], s.[SortOrder], s.[TitleEn], s.[TitleFr], s.[UrlEn], s.[UrlFr]\nFROM (VALUES\n")
           .AppendJoin(",\n", Sources.Select((s, i) => $"    ({(i + 1) * 10}, {S(s.TitleEn)}, {S(s.TitleFr)}, {S(s.UrlEn)}, {S(s.UrlFr)})"))
           .Append($"\n) s ([SortOrder], [TitleEn], [TitleFr], [UrlEn], [UrlFr])\nJOIN [rules].[Obligation] o ON {row};\n");
    }

    /// <summary>The whole Seed/LawChanges.sql: every change, in order.</summary>
    public static string BuildSql(IReadOnlyList<LawChange> changes)
    {
        var sql = new StringBuilder()
            .Append("-- GENERATED by scripts/law-change.ps1 from src/Complice.Database/LawChanges. Do not edit: change the folders and build again.\n")
            .Append("-- Runs after the main seed files on every publish (Script.PostDeployment.sql). No GO statements: included by :r.\n\n");
        foreach (var change in changes) sql.Append(change.ToSql());
        if (changes.Count == 0) sql.Append("-- No law changes yet.\n");
        return sql.ToString();
    }

    private static string S(string? value) => value is null ? "NULL" : "N'" + value.Replace("'", "''") + "'";
    private static string D(DateOnly? value) => value is { } d ? "'" + d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "'" : "NULL";
    private static string N(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "NULL";
    private static string B(bool value) => value ? "1" : "0";
}
