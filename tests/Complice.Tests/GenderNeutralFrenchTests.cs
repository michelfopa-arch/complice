using System.Text.RegularExpressions;
using System.Xml.Linq;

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
    public void Neutral_forms_and_legal_titles_pass(string text) => Assert.Empty(Problems("test", text));
}
