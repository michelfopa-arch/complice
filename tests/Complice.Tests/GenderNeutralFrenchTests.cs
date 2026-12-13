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
    ];

    private static readonly (string Pattern, string Why)[] Forbidden =
    [
        (@"(?<!personnes?\s)\bemployée?s?\b", "use \"membre du personnel\", \"le personnel\" or \"personne employée\""),
        (@"\bemployée?\(", "no \"employé(s)\" or \"employé(e)\": rephrase the count"),
        (@"\w\(e\)|\w\(es\)", "no parentheses for gender like \"inscrit(e)\": rephrase"),
        (@"\w·\w", "no point médian"),
        (@"\w/(e|es)\b", "no slash forms like \"employé/e\""),
        (@"\bcandidats?\b", "use \"personnes candidates\" or \"candidatures\""),
        (@"(?<!travailleuses et )(?<!travailleuse ou (un|le) )\btravailleurs?\b", "use \"le personnel\" or \"travailleuses et travailleurs\""),
        (@"\bsalariés?\b", "use \"personnes salariées\""),
        (@"\b(le|du|au|un|son) propriétaire\b", "use \"la personne propriétaire\""),
        (@"\b(le|du|au|un) (gestionnaire|comptable)s?\b", "use \"une personne gestionnaire\" or \"votre comptable\""),
        (@"\butilisateurs?\b", "use \"comptes\" or \"personnes\""),
        (@"\binspecteurs?\b", "use \"lors d'une inspection\""),
        (@"\bsuperviseurs?\b", "use \"la personne qui supervise\""),
        (@"\bnouvel\b", "use \"personne nouvellement embauchée\" or \"nouvelle embauche\""),
    ];

    private static Dictionary<string, string> French()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var file = Path.Combine(dir!.FullName, "src", "Complice.Web", "Resources", "SharedResource.fr.resx");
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

    [Theory]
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
    [InlineData("Les personnes nouvellement embauchées en reçoivent une copie.")]
    public void Neutral_forms_and_legal_titles_pass(string text) => Assert.Empty(Problems("test", text));
}
