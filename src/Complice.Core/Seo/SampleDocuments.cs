namespace Complice.Core.Seo;

/// <summary>One sample PDF: what it is (binder, certificate, policy), where the site serves it and its language.</summary>
public sealed record SampleDocument(string Kind, string Path, string Language);

/// <summary>
/// Roadmap #91: the sample documents, made by the real app for a made-up business (scripts/make-samples.ps1,
/// tools/browser/make-samples.mjs) and served from wwwroot/samples/{qc,on}/. The home and pilot pages link only their
/// own province's samples, and a province's sample is never served from the other province's domain (Program.cs).
/// </summary>
public static class SampleDocuments
{
    public const string Folder = "/samples/";

    /// <summary>Québec: Boulangerie Exemple inc., in French; the adopted harassment policy, a certificate, the binder.</summary>
    public static readonly IReadOnlyList<SampleDocument> Quebec =
    [
        new("policy", "/samples/qc/politique-harcelement-exemple.pdf", "fr"),
        new("certificate", "/samples/qc/certificat-de-signature-exemple.pdf", "fr"),
        new("binder", "/samples/qc/cahier-de-preuves-exemple.pdf", "fr"),
    ];

    /// <summary>Ontario: Sample Hardware Ltd., in English; the adopted harassment policy (QT18-07), a certificate, the binder.</summary>
    public static readonly IReadOnlyList<SampleDocument> Ontario =
    [
        new("policy", "/samples/on/harassment-policy-sample.pdf", "en"),
        new("certificate", "/samples/on/signature-certificate-sample.pdf", "en"),
        new("binder", "/samples/on/proof-binder-sample.pdf", "en"),
    ];

    private static bool IsQuebec(string jurisdiction) => string.Equals(jurisdiction, "QC", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<SampleDocument> For(string jurisdiction) => IsQuebec(jurisdiction) ? Quebec : Ontario;

    /// <summary>The fictional business the samples are made for (its legal name, the same in both languages).</summary>
    public static string BusinessName(string jurisdiction) => IsQuebec(jurisdiction) ? "Boulangerie Exemple inc." : "Sample Hardware Ltd.";

    /// <summary>True for an address under /samples/ that is not this province's own folder: answered with 404.</summary>
    public static bool IsOtherProvince(string? path, string jurisdiction)
    {
        if (path is null || !path.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)) return false;
        var own = $"{Folder}{(IsQuebec(jurisdiction) ? "qc" : "on")}/";
        return !path.StartsWith(own, StringComparison.OrdinalIgnoreCase);
    }
}
