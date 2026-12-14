using System.Text;
using System.Text.RegularExpressions;
using Complice.Core.Binder;
using Complice.Core.Policies;

namespace Complice.Tests;

public class BinderTests
{
    private static readonly BinderLabels Labels = new()
    {
        Title = "Cahier de conformité", PreparedOn = "Préparé le 10 décembre 2026", Intro = "Ce cahier rassemble…",
        Disclaimer = "Information générale, pas un avis juridique.", Obligations = "Obligations", ColObligation = "Obligation",
        ColStatus = "Statut", ColCompleted = "Fait le", ColNextReview = "Prochaine révision", ColNote = "Note",
        Policies = "Politiques en vigueur", NoPolicies = "Aucune politique.", Signatures = "Signatures",
        ColEmployee = "Membre du personnel", ColSigned = "Signature", NoEmployees = "Aucun membre du personnel actif.", Page = "Page", Of = "de",
    };

    private static readonly BinderObligationRow[] Rows =
    [
        new("Politique sur le harcèlement", "Politique", "done", "Fait", "1 décembre 2026", "1 décembre 2027", "Modèle Complice v2026.1"),
        new("Affiche Santé et sécurité", "Affichage", "missing", "À faire", null, null, null),
        new("Formation des superviseurs", "Formation", "review_due", "Révision à faire", "3 mars 2025", "3 mars 2026", null),
    ];

    private static BinderPolicy Policy(string title, params BinderSignatureRow[] signatures) => new(
        title,
        "Version 2026.1 · adoptée le 1 décembre 2026 par Sophie",
        TemplateRenderer.Render("## Objet\nLe Bistro Lumière s'engage à {{promise}}.\n- Signaler à {{contact}}\n- Enquête rapide",
            new Dictionary<string, string?> { ["promise"] = "prévenir le harcèlement" }, field => $"[{field}]"),
        signatures);

    [Fact]
    public void Prints_a_cover_the_obligations_and_one_page_per_policy()
    {
        var pdf = BinderDocument.Generate(new BinderContent("Bistro Lumière inc.", "Ontario", Labels, Rows,
        [
            Policy("Politique sur le harcèlement", new("Marc Dubois", true, "2 décembre 2026, 09:15"), new("Julie Roy", false, "À signer")),
            Policy("Politique sur la violence"),
        ]));

        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.Equal(4, PageCount(pdf));
    }

    [Fact]
    public void Prints_the_business_logo_on_the_cover()   // roadmap #33
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        var pdf = BinderDocument.Generate(new BinderContent("Bistro Lumière inc.", "Ontario", Labels, Rows, [], Logo: png));

        Assert.Equal(2, PageCount(pdf));
        Assert.Contains("/Image", System.Text.Encoding.Latin1.GetString(pdf));
    }

    [Fact]
    public void Prints_a_binder_with_no_policy_yet()
    {
        var pdf = BinderDocument.Generate(new BinderContent("Bistro Lumière inc.", "Ontario", Labels, Rows, []));

        Assert.Equal(2, PageCount(pdf));
    }

    [Fact]
    public void Prints_the_training_records_on_their_own_page()
    {
        var pdf = BinderDocument.Generate(new BinderContent("Bistro Lumière inc.", "Ontario", Labels, Rows, [],
        [
            new BinderTraining("Certificat de secourisme",
            [
                new BinderTrainingRow("Marc Dubois", true, "Valide", "15 janvier 2024", "15 janvier 2027", "Ambulance Saint-Jean"),
                new BinderTrainingRow("Julie Roy", false, "Manquante", null, null, null),
            ]),
            new BinderTraining("Travail en hauteur", []),
        ]));

        Assert.Equal(3, PageCount(pdf));
    }

    [Fact]
    public void Prints_posters_and_training_together_on_one_page()
    {
        var pdf = BinderDocument.Generate(new BinderContent("Bistro Lumière inc.", "Ontario", Labels, Rows, [],
            [new BinderTraining("Certificat de secourisme", [new BinderTrainingRow("Marc Dubois", true, "Valide", "15 janvier 2024", null, null)])],
            [
                new BinderPosterRow("Affiche sur la santé et la sécurité", true, "Affichée", "1 décembre 2026", "Salle du personnel"),
                new BinderPosterRow("Affiche sur les normes d'emploi", false, "Non notée", null, null),
            ]));

        Assert.Equal(3, PageCount(pdf));
    }

    /// <summary>Counts the page objects (not the /Pages tree) in the PDF.</summary>
    private static int PageCount(byte[] pdf) =>
        Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page(?![s\w])").Count;
}
