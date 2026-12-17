using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Data;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// French is gender-neutral, without point médian (CLAUDE.md, roadmap #54): "membre du personnel", "personne
/// propriétaire", "personnes candidates". This keeps gendered forms from coming back into the interface texts.
/// </summary>
public class GenderNeutralFrenchTests
{
    // Official titles quoted from a statute or a government body keep their legal wording.
    private static readonly string[] LegalTitles =
    [
        "agent de liaison en santé et en sécurité",
        "délégué à la santé et à la sécurité",
        "représentant en santé et en sécurité",
        "relation avocat-client",
        "recrutement de travailleurs étrangers temporaires",                   // the agencies the CNESST licenses, as Revenu Québec names them
        "Sensibilisation des travailleurs à la santé et à la sécurité en 4 étapes",   // Ontario's free course, by its name
    ];

    private static readonly (string Pattern, string Why)[] Forbidden =
    [
        (@"(?<!personnes?\s)\bemployée?s?\b", "use \"membre du personnel\", \"le personnel\" or \"personne employée\""),
        (@"\bemployée?\(", "no \"employé(s)\" or \"employé(e)\": rephrase the count"),
        (@"\w\(e\)|\w\(es\)", "no parentheses for gender like \"inscrit(e)\": rephrase"),
        (@"\w·\w", "no point médian"),
        (@"\w/(e|es)\b", "no slash forms like \"employé/e\""),
        (@"\bcandidats?\b", "use \"personnes candidates\" or \"candidatures\""),
        (@"(?<!travailleuses et )(?<!travailleuse ou ((un|le|le premier) )?)\btravailleurs?\b", "use \"le personnel\" or \"travailleuses et travailleurs\""),
        (@"\bsalariés?\b", "use \"personnes salariées\""),
        (@"\b(le|du|au|un|son) propriétaire\b", "use \"la personne propriétaire\""),
        (@"\b(le|du|au|un) (gestionnaire|comptable)s?\b", "use \"une personne gestionnaire\" or \"votre comptable\""),
        (@"\butilisateurs?\b", "use \"comptes\" or \"personnes\""),
        (@"\binspecteurs?\b", "use \"lors d'une inspection\""),
        (@"\bsuperviseurs?\b", "use \"la personne qui supervise\""),
        (@"\bnouvel\b", "use \"personne nouvellement embauchée\" or \"nouvelle embauche\""),
    ];

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static Dictionary<string, string> French()
    {
        var file = Path.Combine(Root(), "src", "Complice.Web", "Resources", "SharedResource.fr.resx");
        return XDocument.Load(file).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
    }

    internal static IEnumerable<string> Problems(string key, string text)
    {
        foreach (var title in LegalTitles) text = text.Replace(title, "", StringComparison.OrdinalIgnoreCase);
        foreach (var (pattern, why) in Forbidden)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success) yield return $"{key}: \"{match.Value}\" ({why})";
        }
    }

    [Fact]
    public void French_texts_are_gender_neutral()
    {
        var problems = French().SelectMany(kv => Problems(kv.Key, kv.Value)).ToList();
        Assert.True(problems.Count == 0, "Gendered French:\n" + string.Join("\n", problems));
    }

    /// <summary>
    /// Every string under the "fr" object of a content file (guides and news, both provinces), whatever its field.
    /// The "sources" list is left out: its French titles name official documents as their publishers title them.
    /// </summary>
    private static IEnumerable<(string Key, string Text)> FrenchContent(string folder)
    {
        foreach (var file in Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Core", folder, "Content"), "*.json"))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            var province = json.RootElement.TryGetProperty("jurisdiction", out var j) ? j.GetString() : "ON";
            foreach (var text in Strings(json.RootElement.GetProperty("fr"), $"{province}/{Path.GetFileName(file)} fr"))
                yield return text;
        }
    }

    private static IEnumerable<(string Key, string Text)> Strings(JsonElement element, string path) => element.ValueKind switch
    {
        JsonValueKind.String => [(path, element.GetString()!)],
        JsonValueKind.Array => element.EnumerateArray().SelectMany((e, i) => Strings(e, $"{path}[{i}]")),
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Strings(p.Value, $"{path}.{p.Name}")),
        _ => [],
    };

    [Theory]
    [InlineData("Guides")]
    [InlineData("News")]
    public void Guides_and_news_are_gender_neutral_in_French(string folder)
    {
        var texts = FrenchContent(folder).ToList();
        Assert.NotEmpty(texts);
        if (folder == "Guides")
        {
            var guides = Complice.Core.Guides.GuideLibrary.Load();
            Assert.Equal(guides.Count, texts.Select(t => t.Key.Split(' ')[0]).Distinct().Count());
            Assert.Contains(guides, g => g.Jurisdiction == "ON");
            Assert.Contains(guides, g => g.Jurisdiction == "QC");
        }
        var problems = texts.SelectMany(t => Problems(t.Key, t.Text)).ToList();
        Assert.True(problems.Count == 0, $"Gendered French in {folder}:\n" + string.Join("\n", problems));
    }

    /// <summary>
    /// The French pages written directly in Razor (help, where to get a person, legal pages, the complaint form):
    /// their visible text, without Razor comments, tags and attributes (links keep their official addresses).
    /// </summary>
    [Fact]
    public void French_razor_pages_are_gender_neutral()
    {
        var files = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "_*Fr.cshtml", SearchOption.AllDirectories);
        Assert.True(files.Length >= 7, $"only {files.Length} French Razor pages found");
        var problems = files.SelectMany(file =>
        {
            var text = Regex.Replace(File.ReadAllText(file), @"@\*.*?\*@", " ", RegexOptions.Singleline);
            text = Regex.Replace(text, "<[^>]*>", " ");
            return Problems(Path.GetFileName(file), text);
        }).ToList();
        Assert.True(problems.Count == 0, "Gendered French in a Razor page:\n" + string.Join("\n", problems));
    }

    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    /// <summary>
    /// The French of the policy templates in force today (seed and law changes, as published to the test database):
    /// title, text, and every field label and hint. Earlier versions stay as published (they are insert-only).
    /// </summary>
    [Fact]
    public async Task Current_policy_templates_are_gender_neutral_in_French()
    {
        await using var connection = await Connections.OpenAsync();
        var texts = (await connection.QueryAsync<(string Key, string? Text)>("""
            DECLARE @Today DATE = CAST(SYSDATETIME() AS DATE);
            SELECT CONCAT(t.JurisdictionCode, '/', t.TemplateCode, ' ', v.VersionLabel, ' title'), t.TitleFr
            FROM rules.fn_CurrentTemplateVersion(@Today) c
            JOIN rules.Template t ON t.TemplateId = c.TemplateId
            JOIN rules.TemplateVersion v ON v.TemplateVersionId = c.TemplateVersionId
            UNION ALL
            SELECT CONCAT(t.JurisdictionCode, '/', t.TemplateCode, ' ', v.VersionLabel, ' body'), v.BodyFr
            FROM rules.fn_CurrentTemplateVersion(@Today) c
            JOIN rules.Template t ON t.TemplateId = c.TemplateId
            JOIN rules.TemplateVersion v ON v.TemplateVersionId = c.TemplateVersionId
            UNION ALL
            SELECT CONCAT(t.JurisdictionCode, '/', t.TemplateCode, ' ', v.VersionLabel, ' ', f.FieldCode, ' label'), f.LabelFr
            FROM rules.fn_CurrentTemplateVersion(@Today) c
            JOIN rules.Template t ON t.TemplateId = c.TemplateId
            JOIN rules.TemplateVersion v ON v.TemplateVersionId = c.TemplateVersionId
            JOIN rules.TemplateField f ON f.TemplateVersionId = c.TemplateVersionId
            UNION ALL
            SELECT CONCAT(t.JurisdictionCode, '/', t.TemplateCode, ' ', v.VersionLabel, ' ', f.FieldCode, ' hint'), f.HintFr
            FROM rules.fn_CurrentTemplateVersion(@Today) c
            JOIN rules.Template t ON t.TemplateId = c.TemplateId
            JOIN rules.TemplateVersion v ON v.TemplateVersionId = c.TemplateVersionId
            JOIN rules.TemplateField f ON f.TemplateVersionId = c.TemplateVersionId
            WHERE f.HintFr IS NOT NULL
            """)).ToList();

        Assert.Contains(texts, t => t.Key.StartsWith("ON/", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Key.StartsWith("QC/", StringComparison.Ordinal));
        var problems = texts.SelectMany(t => Problems(t.Key, t.Text ?? "")).ToList();
        Assert.True(problems.Count == 0, "Gendered French in a policy template:\n" + string.Join("\n", problems));
    }

    /// <summary>
    /// The rule data in force today, as published to the test database: obligations, posters, training courses, the
    /// set-up questions and their options, and the policy questions and their choices.
    /// </summary>
    [Fact]
    public async Task Rule_data_is_gender_neutral_in_French()
    {
        await using var connection = await Connections.OpenAsync();
        var texts = (await connection.QueryAsync<(string Key, string? Text)>("""
            DECLARE @Today DATE = CAST(SYSDATETIME() AS DATE);
            SELECT CONCAT(JurisdictionCode, '/obligation ', ObligationCode, ' title'), TitleFr FROM rules.Obligation
            WHERE EffectiveTo IS NULL OR EffectiveTo > @Today
            UNION ALL SELECT CONCAT(JurisdictionCode, '/obligation ', ObligationCode, ' summary'), SummaryFr FROM rules.Obligation
            WHERE EffectiveTo IS NULL OR EffectiveTo > @Today
            UNION ALL SELECT CONCAT(JurisdictionCode, '/poster ', PosterCode, ' title'), TitleFr FROM rules.Poster
            UNION ALL SELECT CONCAT(JurisdictionCode, '/poster ', PosterCode, ' hint'), HintFr FROM rules.Poster
            UNION ALL SELECT CONCAT(JurisdictionCode, '/training ', TrainingCode, ' title'), TitleFr FROM rules.TrainingCourse
            UNION ALL SELECT CONCAT(JurisdictionCode, '/training ', TrainingCode, ' hint'), HintFr FROM rules.TrainingCourse
            UNION ALL SELECT CONCAT(JurisdictionCode, '/question ', QuestionCode, ' text'), TextFr FROM rules.ProfileQuestion
            UNION ALL SELECT CONCAT(JurisdictionCode, '/question ', QuestionCode, ' hint'), HintFr FROM rules.ProfileQuestion
            UNION ALL SELECT CONCAT(JurisdictionCode, '/question ', QuestionCode, ' why'), WhyFr FROM rules.ProfileQuestion
            UNION ALL SELECT CONCAT(JurisdictionCode, '/question ', QuestionCode, ' option ', OptionCode), LabelFr FROM rules.ProfileOption
            UNION ALL SELECT CONCAT(JurisdictionCode, '/', TemplateCode, ' question ', QuestionCode, ' prompt'), PromptFr FROM rules.PolicyQuestion
            UNION ALL SELECT CONCAT(JurisdictionCode, '/', TemplateCode, ' question ', QuestionCode, ' explanation'), ExplanationFr FROM rules.PolicyQuestion
            UNION ALL SELECT CONCAT(JurisdictionCode, '/', TemplateCode, ' question ', QuestionCode, ' choice ', ChoiceCode), TextFr FROM rules.PolicyQuestionChoice
            """)).ToList();

        Assert.Contains(texts, t => t.Key.StartsWith("ON/", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Key.StartsWith("QC/", StringComparison.Ordinal));
        var problems = texts.SelectMany(t => Problems(t.Key, t.Text ?? "")).ToList();
        Assert.True(problems.Count == 0, "Gendered French in the rule data:\n" + string.Join("\n", problems));
    }

    [Theory]
    [InlineData("Embaucher votre premier employé")]
    [InlineData("Ajouter un employé")]
    [InlineData("Envoyer un lien de signature à 3 employé(s)")]
    [InlineData("Affichez-la là où vos travailleurs peuvent la voir.")]
    [InlineData("Choisir les candidats")]
    [InlineData("Seul le propriétaire peut inviter des personnes.")]
    [InlineData("Inviter un gestionnaire")]
    [InlineData("Inviter le comptable")]
    [InlineData("Un inspecteur peut le demander.")]
    [InlineData("Les employé·es signent.")]
    [InlineData("Chaque travailleur a le droit de refuser.")]
    [InlineData("Les superviseurs veilleront à la sécurité.")]
    public void Gendered_forms_are_caught(string text) => Assert.NotEmpty(Problems("test", text));

    [Theory]
    [InlineData("Ajouter un membre du personnel")]
    [InlineData("Une personne employée en Ontario")]
    [InlineData("25 personnes employées ou plus")]
    [InlineData("Choisir les personnes candidates")]
    [InlineData("Seule la personne propriétaire peut inviter des personnes.")]
    [InlineData("Inviter votre comptable")]
    [InlineData("Plus de 5 travailleuses et travailleurs")]
    [InlineData("Avec un agent de liaison en santé et en sécurité")]
    [InlineData("Les employeurs de l'Ontario")]
    [InlineData("contre une travailleuse ou un travailleur, dans un lieu de travail")]
    [InlineData("pour chaque travailleuse ou travailleur et chaque personne qui supervise")]
    [InlineData("dès la première travailleuse ou le premier travailleur")]
    [InlineData("Les personnes nouvellement embauchées en reçoivent une copie.")]
    public void Neutral_forms_and_legal_titles_pass(string text) => Assert.Empty(Problems("test", text));
}
