using System.Globalization;
using System.Text;

namespace Complice.Core.Support;

/// <param name="AckOnly">A person must answer (privacy, billing, complaint or a legal matter): the draft is only an acknowledgement.</param>
/// <param name="UrgentReason">Why the operator is emailed at once; null when not urgent.</param>
public sealed record SupportClassification(string Category, bool AckOnly, string? UrgentReason)
{
    public bool IsUrgent => UrgentReason is not null;
}

/// <summary>
/// Sorts a support message by keywords, in English and French (roadmap #80). It errs on the careful side: anything
/// that looks like privacy, billing, a complaint or a legal matter gets no drafted answer, and the AI's own reading can
/// only make a ticket more careful, never less.
/// </summary>
public static class SupportClassifier
{
    private static readonly string[] PrivacyWords =
    [
        "privacy", "personal information", "personal data", "my data", "delete my data", "delete my information", "erase my", "erasure",
        "delete my account", "account deletion", "data deletion", "access request", "right to access", "unsubscribe me from everything", "law 25", "pipeda", "data breach",
        "confidentialite", "vie privee", "renseignements personnels", "donnees personnelles", "mes donnees",
        "supprimer mes", "supprimer mon compte", "suppression de mes", "effacer mes", "droit d'acces", "loi 25",
        "demande d'acces", "incident de confidentialite",
    ];

    private static readonly string[] ComplaintWords =
    [
        "complaint", "complain", "unacceptable", "disappointed", "scam", "fraud", "report you", "better business bureau",
        "plainte", "inacceptable", "decu", "decue", "arnaque", "fraude", "office de la protection du consommateur",
    ];

    private static readonly string[] LegalWords =
    [
        "lawyer", "attorney", "legal advice", "lawsuit", "sue you", "suing", "court", "tribunal", "legal action",
        "demand letter", "is it legal", "is this legal", "legally required", "legally obliged",
        "avocat", "avocate", "notaire", "avis juridique", "conseil juridique", "poursuite", "poursuivre",
        "mise en demeure", "est-ce legal", "est-ce que c'est legal", "obligation legale",
    ];

    private static readonly string[] BillingWords =
    [
        "invoice", "receipt", "charged", "charge on my", "payment", "refund", "subscription", "credit card", "billing",
        "chargeback", "payment dispute", "cancel my plan", "price",
        "facture", "preleve", "paiement", "rembourse", "abonnement", "carte de credit", "facturation",
        "contestation", "annuler mon forfait", "prix", "tarif",
    ];

    private static readonly string[] BugWords =
    [
        "error", "bug", "broken", "doesn't work", "does not work", "not working", "won't load", "crash", "blank page",
        "page not found", "error 500", "glitch",
        "erreur", "bogue", "ne fonctionne pas", "ne marche pas", "marche pas", "plantage", "page blanche", "introuvable",
    ];

    private static readonly string[] HowtoWords =
    [
        "how do i", "how can i", "how to", "where do i", "where can i", "where is", "can i ", "is there a way", "help me",
        "comment ", "ou est", "ou puis-je", "est-ce que je peux", "puis-je", "aidez-moi", "est-il possible",
    ];

    private static readonly string[] SignInWords =
    [
        "can't sign in", "cannot sign in", "can't log in", "cannot log in", "can't login", "cannot login", "unable to sign in",
        "unable to log in", "locked out", "sign-in code", "sign in code", "login code", "didn't get the code", "no code",
        "ne peux pas me connecter", "impossible de me connecter", "incapable de me connecter", "code de connexion",
        "pas recu le code", "pas recu de code", "je n'arrive pas a me connecter",
    ];

    private static readonly string[] PaymentFailedWords =
    [
        "payment failed", "payment was declined", "card declined", "card was declined", "could not pay", "can't pay",
        "paiement refuse", "paiement a echoue", "echec du paiement", "carte refusee", "impossible de payer",
    ];

    /// <param name="topic">The contact form's topic (account, billing, policies, bug, rule, privacy, other) or "pilot"; null for an email.</param>
    public static SupportClassification Classify(string? subject, string? body, string? topic = null)
    {
        var text = Normalize($"{subject}\n{body}");
        var legal = Has(text, LegalWords) || topic == "rule";
        var category = topic switch
        {
            "billing" => SupportCategories.Billing,
            "privacy" => SupportCategories.Privacy,
            "bug" or "rule" => SupportCategories.Bug,
            _ => null,
        } ?? (Has(text, PrivacyWords) ? SupportCategories.Privacy
            : Has(text, ComplaintWords) ? SupportCategories.Complaint
            : Has(text, BillingWords) ? SupportCategories.Billing
            : Has(text, BugWords) ? SupportCategories.Bug
            : topic is "account" or "policies" || Has(text, HowtoWords) || text.Contains('?') ? SupportCategories.Howto
            : SupportCategories.Other);

        // A message about billing or privacy that is also a complaint stays in its own category, but is urgent either way.
        var urgent = Has(text, SignInWords) ? "sign-in"
            : Has(text, PaymentFailedWords) ? "payment"
            : category == SupportCategories.Privacy ? "privacy"
            : category == SupportCategories.Complaint || Has(text, ComplaintWords) ? "complaint"
            : null;
        return new SupportClassification(category, legal || SupportCategories.PersonOnly.Contains(category), urgent);
    }

    /// <summary>The AI's reading can only add care: a person-only category or a legal flag turns the draft into an acknowledgement.</summary>
    public static SupportClassification Merge(SupportClassification rules, string? aiCategory, bool aiNeedsPerson)
    {
        var category = rules.Category;
        if (aiCategory is not null && SupportCategories.PersonOnly.Contains(aiCategory) && !SupportCategories.PersonOnly.Contains(category))
            category = aiCategory;
        return rules with { Category = category, AckOnly = rules.AckOnly || aiNeedsPerson || SupportCategories.PersonOnly.Contains(category) };
    }

    private static readonly string[] FrenchWords =
    [
        " je ", " j'", " vous ", " nous ", " est ", " pas ", " les ", " des ", " une ", " pour ", " avec ", " mon ", " mes ",
        " bonjour", " merci", " comment ", " pourquoi ", " dans ", " sur ", " que ", " qui ", " entreprise", " employe",
    ];

    private static readonly string[] EnglishWords =
    [
        " i ", " i'm ", " you ", " we ", " is ", " not ", " the ", " and ", " for ", " with ", " my ", " hello", " hi ",
        " thanks", " thank you", " how ", " why ", " in ", " on ", " what ", " who ", " business", " employee",
    ];

    /// <summary>"fr" or "en" by counting common words; <paramref name="fallback"/> when it cannot tell.</summary>
    public static string DetectLanguage(string? text, string fallback = "en")
    {
        var padded = " " + Normalize(text ?? "").Replace('\n', ' ').Replace(',', ' ').Replace('.', ' ') + " ";
        var fr = FrenchWords.Sum(w => Count(padded, w));
        var en = EnglishWords.Sum(w => Count(padded, w));
        if (fr == en) return fallback is "fr" ? "fr" : "en";
        return fr > en ? "fr" : "en";
    }

    /// <summary>Lower case, without accents, with straight apostrophes.</summary>
    public static string Normalize(string text)
    {
        var decomposed = text.ToLowerInvariant().Replace('’', '\'').Replace('‘', '\'').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool Has(string text, string[] words) => words.Any(w => text.Contains(w, StringComparison.Ordinal));

    private static int Count(string text, string word)
    {
        var count = 0;
        for (var i = text.IndexOf(word, StringComparison.Ordinal); i >= 0; i = text.IndexOf(word, i + 1, StringComparison.Ordinal)) count++;
        return count;
    }
}
