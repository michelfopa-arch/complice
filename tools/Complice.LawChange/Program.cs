// The law-change tool (roadmap #18), run through scripts/law-change.ps1:
//   new-template <code> <versionLabel> <publishedOn>   start a new template version from the current one
//   new-rule <code> <effectiveFrom>                    start a new rule version from the current one
//   check                                              check every change, alone and against the local database
//   build                                              check, then write Seed/LawChanges.sql
//   preview <folder>                                   what changes, and how many businesses it reaches
// Changes live in src/Complice.Database/LawChanges/<folder>. Nothing reaches a database until it is built and published.
using System.Globalization;
using System.Text;
using Complice.Core.Data;
using Complice.Core.LawChanges;

Console.OutputEncoding = Encoding.UTF8;
var root = FindRepositoryRoot();
var changesRoot = Path.Combine(root, "src", "Complice.Database", "LawChanges");
var sqlPath = Path.Combine(root, "src", "Complice.Database", "Seed", "LawChanges.sql");
var connections = new SqlConnectionFactory(Environment.GetEnvironmentVariable("COMPLICE_DB")
    ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");
var data = new LawChangeData(connections);

try
{
    return args switch
    {
        ["new-template", var code, var label, var date, ..] => await NewTemplateAsync(code, label, Date(date), Jurisdiction(args)),
        ["new-rule", var code, var date, ..] => await NewRuleAsync(code, Date(date), Jurisdiction(args)),
        ["check"] => await CheckAsync() ? 0 : 1,
        ["build"] => await BuildAsync(),
        ["preview", var folder] => await PreviewAsync(folder),
        _ => Usage(),
    };
}
catch (Exception ex) when (ex is ArgumentException or InvalidDataException or System.Text.Json.JsonException or Microsoft.Data.SqlClient.SqlException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

async Task<int> NewTemplateAsync(string code, string label, DateOnly publishedOn, string jurisdiction)
{
    var current = await data.CurrentTemplateAsync(jurisdiction, code)
        ?? throw new ArgumentException($"No template \"{code}\" in {jurisdiction}.");
    var change = new LawChange
    {
        Kind = LawChange.TemplateKind,
        Jurisdiction = jurisdiction,
        Template = code,
        VersionLabel = label,
        PublishedOn = publishedOn,
        Note = $"TODO: which law or official page changed, and the section. Started from version {current.VersionLabel}.",
        ChangeSummaryEn = "TODO: what changed, in one or two sentences, for the business.",
        ChangeSummaryFr = "TODO : ce qui a changé, en une ou deux phrases, pour l'entreprise.",
        Fields = current.Fields.Select(f => new LawChangeField
        {
            Code = f.FieldCode, SortOrder = f.SortOrder, LabelEn = f.LabelEn, LabelFr = f.LabelFr, HintEn = f.HintEn, HintFr = f.HintFr,
            Required = f.IsRequired, MaxLength = f.MaxLength, DefaultValue = f.DefaultValue, Translatable = f.IsTranslatable,
        }).ToList(),
        BodyEn = LawChange.Normalize(current.BodyEn),
        BodyFr = LawChange.Normalize(current.BodyFr),
    };
    return Create(change, $"{publishedOn:yyyy-MM-dd}-template-{code}-{label}",
        "Edit body.en.md and body.fr.md, the fields and both change summaries in change.json, then run: law-change.ps1 preview");
}

async Task<int> NewRuleAsync(string code, DateOnly effectiveFrom, string jurisdiction)
{
    var current = await data.CurrentRuleAsync(jurisdiction, code)
        ?? throw new ArgumentException($"No rule \"{code}\" in {jurisdiction}.");
    var (rule, conditions, sources) = current;
    var change = new LawChange
    {
        Kind = LawChange.RuleKind,
        Jurisdiction = jurisdiction,
        Obligation = code,
        EffectiveFrom = effectiveFrom,
        Note = $"TODO: which law or official page changed, and the section. Started from the version in force since {rule.EffectiveFrom:yyyy-MM-dd}.",
        Category = rule.Category,
        SortOrder = rule.SortOrder,
        ReviewMonths = rule.ReviewMonths,
        DueOn = rule.DueOn is { } due ? DateOnly.FromDateTime(due) : null,
        TitleEn = rule.TitleEn, TitleFr = rule.TitleFr, SummaryEn = rule.SummaryEn, SummaryFr = rule.SummaryFr,
        Conditions = conditions,
        Sources = sources,
    };
    return Create(change, $"{effectiveFrom:yyyy-MM-dd}-rule-{code}",
        "Edit change.json (titles, summaries, conditions, sources), then run: law-change.ps1 preview");
}

int Create(LawChange change, string name, string next)
{
    var folder = Path.Combine(changesRoot, name);
    if (Directory.Exists(folder)) throw new ArgumentException($"{name} already exists.");
    change.Save(folder);
    Console.WriteLine($"Created {Path.GetRelativePath(root, folder)}");
    Console.WriteLine(next);
    return 0;
}

async Task<bool> CheckAsync()
{
    var changes = LawChange.LoadAll(changesRoot);
    var ok = true;
    foreach (var change in changes)
    {
        var errors = await ErrorsAsync(change);
        Console.WriteLine(errors.Count == 0 ? $"OK    {change.Name}" : $"FAIL  {change.Name}");
        foreach (var error in errors) Console.WriteLine($"      - {error}");
        ok &= errors.Count == 0;
    }
    var duplicates = changes.GroupBy(c => c.Kind == LawChange.TemplateKind ? $"{c.Jurisdiction}/{c.Template}/{c.VersionLabel}" : $"{c.Jurisdiction}/{c.Obligation}/{c.EffectiveFrom}")
        .Where(g => g.Count() > 1).ToList();
    foreach (var d in duplicates) { Console.WriteLine($"FAIL  the same version is in two folders: {string.Join(", ", d.Select(c => c.Name))}"); ok = false; }
    if (changes.Count == 0) Console.WriteLine("No law changes yet.");
    return ok;
}

async Task<int> BuildAsync()
{
    if (!await CheckAsync())
    {
        Console.WriteLine("Fix the errors above; nothing was written.");
        return 1;
    }
    var sql = LawChange.BuildSql(LawChange.LoadAll(changesRoot));
    File.WriteAllText(sqlPath, sql, new UTF8Encoding(false));
    Console.WriteLine($"Wrote {Path.GetRelativePath(root, sqlPath)}.");
    return 0;
}

async Task<int> PreviewAsync(string name)
{
    var folder = Path.Combine(changesRoot, name);
    if (!Directory.Exists(folder)) throw new ArgumentException($"No change folder \"{name}\" in {Path.GetRelativePath(root, changesRoot)}.");
    var change = LawChange.Load(folder);
    if (change.Kind == LawChange.TemplateKind)
    {
        var current = await data.CurrentTemplateAsync(change.Jurisdiction, change.Template!);
        Console.WriteLine($"Template {change.Template}: {current?.VersionLabel ?? "none"} -> {change.VersionLabel}, published {change.PublishedOn:yyyy-MM-dd}");
        Console.WriteLine($"Businesses that adopted it and will be asked to update: {await data.BusinessesOnTemplateAsync(change.Jurisdiction, change.Template!)}");
        Console.WriteLine($"\nWhat businesses read before updating:\n  EN: {change.ChangeSummaryEn}\n  FR: {change.ChangeSummaryFr}");
        var oldFields = current?.Fields.Select(f => f.FieldCode).ToHashSet() ?? [];
        var newFields = change.Fields.Select(f => f.Code).ToHashSet();
        foreach (var f in newFields.Except(oldFields)) Console.WriteLine($"  New blank to fill in: {f}");
        foreach (var f in oldFields.Except(newFields)) Console.WriteLine($"  Blank removed: {f}");
        Diff("English text", current?.BodyEn ?? "", change.BodyEn);
        Diff("French text", current?.BodyFr ?? "", change.BodyFr);
    }
    else
    {
        var current = await data.CurrentRuleAsync(change.Jurisdiction, change.Obligation!);
        Console.WriteLine($"Rule {change.Obligation}: new version from {change.EffectiveFrom:yyyy-MM-dd}" +
            (current is { } c ? $"; the version from {c.Rule.EffectiveFrom:yyyy-MM-dd} ends that day." : " (none yet)."));
        if (current is { } now)
        {
            void Field(string label, object? before, object? after)
            {
                if (!Equals(before, after)) Console.WriteLine($"  {label}:\n    - {before}\n    + {after}");
            }
            Field("Category", now.Rule.Category, change.Category);
            Field("Review every (months)", now.Rule.ReviewMonths, change.ReviewMonths);
            Field("Due on", now.Rule.DueOn is { } d ? DateOnly.FromDateTime(d) : null, change.DueOn);
            Field("Title EN", now.Rule.TitleEn, change.TitleEn);
            Field("Title FR", now.Rule.TitleFr, change.TitleFr);
            Field("Summary EN", now.Rule.SummaryEn, change.SummaryEn);
            Field("Summary FR", now.Rule.SummaryFr, change.SummaryFr);
            Field("Applies when", string.Join(", ", now.Conditions.Select(x => $"{x.Question}={x.Option}")), string.Join(", ", change.Conditions.Select(x => $"{x.Question}={x.Option}")));
            Field("Sources", string.Join(" | ", now.Sources.Select(x => x.UrlEn)), string.Join(" | ", change.Sources.Select(x => x.UrlEn)));
        }
    }
    var errors = await ErrorsAsync(change);
    Console.WriteLine(errors.Count == 0 ? "\nChecks: OK" : "\nChecks:\n" + string.Join("\n", errors.Select(e => $"  - {e}")));
    return errors.Count == 0 ? 0 : 1;
}

async Task<List<string>> ErrorsAsync(LawChange change)
{
    var errors = change.Validate().Concat(await data.CheckAsync(change)).ToList();
    var todo = new[] { change.Note, change.ChangeSummaryEn, change.ChangeSummaryFr, change.BodyEn, change.BodyFr, change.SummaryEn, change.SummaryFr }
        .Any(t => t?.Contains("TODO", StringComparison.Ordinal) == true);
    if (todo) errors.Add("a TODO is left in the change.");
    return errors;
}

static void Diff(string title, string before, string after)
{
    var a = before.Replace("\r\n", "\n").Split('\n');
    var b = after.Replace("\r\n", "\n").Split('\n');
    var lcs = new int[a.Length + 1, b.Length + 1];
    for (var i = a.Length - 1; i >= 0; i--)
        for (var j = b.Length - 1; j >= 0; j--)
            lcs[i, j] = a[i] == b[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
    var lines = new List<string>();
    int x = 0, y = 0;
    while (x < a.Length || y < b.Length)
    {
        if (x < a.Length && y < b.Length && a[x] == b[y]) { x++; y++; }
        else if (x < a.Length && (y == b.Length || lcs[x + 1, y] >= lcs[x, y + 1])) lines.Add("  - " + a[x++]);
        else lines.Add("  + " + b[y++]);
    }
    Console.WriteLine($"\n{title}: {(lines.Count == 0 ? "no change" : $"{lines.Count} lines changed")}");
    foreach (var line in lines) Console.WriteLine(line);
}

static DateOnly Date(string text) =>
    DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
        ? d : throw new ArgumentException($"\"{text}\" is not a date like 2027-01-01.");

static string Jurisdiction(string[] args) =>
    args.SkipWhile(a => a != "--jurisdiction").Skip(1).FirstOrDefault()?.ToUpperInvariant() ?? "ON";

static string FindRepositoryRoot()
{
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) return dir.FullName;
    throw new ArgumentException("Run this from inside the Complice repository.");
}

static int Usage()
{
    Console.WriteLine("""
        law-change.ps1 new-template <code> <versionLabel> <publishedOn>   e.g. new-template harassment_policy 2027.1 2027-03-01
        law-change.ps1 new-rule <code> <effectiveFrom>                    e.g. new-rule ohs_policy 2027-03-01
        law-change.ps1 check
        law-change.ps1 preview <folder>
        law-change.ps1 build
        law-change.ps1 publish-local                                      build, publish the local database, run the tests
        Add --jurisdiction QC to new-template or new-rule for another province (default ON).
        """);
    return 2;
}
