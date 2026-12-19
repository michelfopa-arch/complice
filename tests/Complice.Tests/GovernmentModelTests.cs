using System.Security.Cryptography;
using System.Text;
using Complice.Core.Data;
using Complice.Core.LawChanges;
using Complice.Core.Policies;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Roadmap #99, government models first (docs/legal/government-models-2026-12-16.md). Every policy template is
/// classified: the official model whose structure it follows, or the official sources it is written from when no model
/// exists. Since 2026.4 (legal review 2026-12-17, m-03) that is said to the owner (TemplateProvenance: screen and
/// binder), not inside the policy text. Québec English is marked as an unofficial translation, French being the
/// reference. Published versions never change: their bodies are pinned by hash.
/// </summary>
public class GovernmentModelTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private const string ModelEn = "Based on the structure of the official model: ";
    private const string ModelFr = "Texte fondé sur la structure du modèle officiel : ";
    private const string OurTextEn = "Our text, written from the official sources listed; no government model exists as of ";
    private const string OurTextFr = "Notre texte, rédigé à partir des sources officielles indiquées; aucun modèle gouvernemental n'existe en date du ";
    private const string UnofficialEn = "Unofficial English translation for information. The French version is the one given to staff and is the reference text.";

    /// <summary>Templates with an official model (option b) and the link each must give, English then French.</summary>
    private static readonly Dictionary<string, (string En, string Fr)> Models = new()
    {
        ["QC/harassment_policy"] = (
            "https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement",
            "https://www.cnesst.gouv.qc.ca/fr/organisation/documentation/formulaires-publications/modele-politique-en-matiere-harcelement"),
        ["ON/harassment_policy"] = (
            "https://www.ontario.ca/page/code-practice-address-workplace-harassment",
            "https://www.ontario.ca/fr/page/code-de-pratique-sur-le-harcelement-au-travail"),
        ["ON/violence_policy"] = (
            "https://www.ontario.ca/page/understand-law-workplace-violence-and-harassment",
            "https://www.ontario.ca/fr/page/comprendre-la-loi-traitant-de-violence-et-de-harcelement-au-travail"),
        ["ON/ohs_policy"] = (
            "https://www.ontario.ca/document/guide-occupational-health-and-safety-act/appendices",
            "https://www.ontario.ca/fr/document/guide-de-la-loi-sur-la-sante-et-la-securite-au-travail/annexes"),
    };

    /// <summary>Templates without a model (option c).</summary>
    private static readonly string[] OurText =
        ["QC/prevention_action_plan", "QC/prevention_program", "QC/privacy_policy", "ON/disconnect_policy", "ON/monitoring_policy"];

    /// <summary>
    /// SHA-256 of BodyEn + "|" + BodyFr (UTF-16, carriage returns removed) of every version published before
    /// 2026-12-19. A published version never changes: a wrong one is corrected by a newer version.
    /// </summary>
    private static readonly Dictionary<string, string> PublishedBodies = new()
    {
        ["ON/disconnect_policy/2026.1"] = "49C0F6CEF49669DB9DBF5DD11AD8D203C69591DACD9FD60A56A7119C0288635D",
        ["ON/disconnect_policy/2026.2"] = "5958C6180B7BDB7410DA1BAAD2621AE6C43B644E70581AFA3DBA77CCB40539A4",
        ["ON/harassment_policy/2026.1"] = "46A3124FFC73A5737F1077A4C9AC27A3FE6E78CAFB93CA1A4BA09A1860E36FF4",
        ["ON/harassment_policy/2026.2"] = "6FFEDA9DDF623E724C904809A5CADD60677D6218F7F1D4344C04B190F250F341",
        ["ON/monitoring_policy/2026.1"] = "28889268CFCF7F2CCCFF2BCA97589442E118CCBA6DD840183E3829C2815D7A9F",
        ["ON/monitoring_policy/2026.2"] = "D41EBC548FF832300ABCB6F128C5331B9461F79D679C1A2619EB4ACC8E7C2557",
        ["ON/ohs_policy/2026.1"] = "B7FD94C2FCBD44F099F1A50AA8597B4FC88D325B724315E49FF7B1428F6959BA",
        ["ON/ohs_policy/2026.2"] = "B47AD388A6B2F46F580A90C3C0CD6D8F24A5B264A9563023E685EA63DC20194E",
        ["ON/violence_policy/2026.1"] = "1D9D34A6555755EE9647FFB121F8ACFFE3B9163995B453DEE5AA813D9E20150A",
        ["ON/violence_policy/2026.2"] = "12E71EAD07EAA61BF618CCFBB437C7660CC9EF12C1CB7A87EFAD4029B57A3F91",
        ["QC/harassment_policy/2026.1"] = "138259CFC54F15790E8AD3ABB916547044134DA3604F67795B0CC3AC1B536A52",
        ["QC/harassment_policy/2026.2"] = "A69774BF688904AD6189E73B025B04798EE7B7177C599164D4B842FCE7C7AE9A",
        ["QC/prevention_action_plan/2026.1"] = "A4D6A7FD20D888DD7B499A3426D596A8F4C9D8C3E2F4F8F784384D7B64E64D72",
        ["QC/prevention_action_plan/2026.2"] = "93A230E910CE24625D3FCC60657FCA78D76BC0CC2120169432DC1C466E42987E",
        ["QC/prevention_program/2026.1"] = "E6E01A1494B623FD738231973E1C3567B6E2AEE5279A73C04FF174BE624C54EC",
        ["QC/prevention_program/2026.2"] = "5DC9368E9F50039F166A21F371CBE90EEB2AFBD3921A6CDCADB72A48333D8E0D",
        ["QC/privacy_policy/2026.1"] = "3C1551FEF6510E7831BE6111F0D6548D9F58F98C7312891324590CCB9500F5AF",
        // Published 2026-12-16 (government models first, roadmap #99), pinned when 2026.4 was added.
        ["ON/disconnect_policy/2026.3"] = "E2902CDDD3CC1B1F4846146A8352B041A9FB8AB17B2B5DEC251EAFA8D6DDFEE3",
        ["ON/harassment_policy/2026.3"] = "CC57B257EA351FCB172A03A45E64F3556F408E25AD454EF6C1EB368625AB2BFF",
        ["ON/monitoring_policy/2026.3"] = "2DD44BD3AF589F77087FCE90DB54F06EEF00489C0C7E34CDABA6350426BAF08F",
        ["ON/ohs_policy/2026.3"] = "80474B6C339620589AFAC3C08A6B950525A4EB5D5154602C921050C8B8282E6A",
        ["ON/violence_policy/2026.3"] = "AA0B29C08C128314464040CE1EDB07E1854153D00CB44C7DFD468F1FCA041DEC",
        ["QC/harassment_policy/2026.3"] = "1E777171F4C7149FBCC69FFC4F9BD9CF4D487ADF899D96E68B099EED621DDF8C",
        ["QC/prevention_action_plan/2026.3"] = "5AE11987BCDBA96F554150DCE203EC82F86082723BA15F68AE95B753686FA6E4",
        ["QC/prevention_program/2026.3"] = "403061283429773A57914CA355AF9BD7DBCFCA8D2E6877763492FBF035C717BB",
        ["QC/privacy_policy/2026.2"] = "3F5F6C512F0A86DCE79D6FF0172AF93A84A5B220B4939895CD90D6153C3AEBDD",
        // Published 2026-12-17 (no source note in the text), pinned when the Ontario 2026.5 was added.
        ["ON/disconnect_policy/2026.4"] = "7F2A37C5691BE6634E737D1E2123EFAD0FFF6DF0104A8F34F6CED75DC7E4BF64",
        ["ON/harassment_policy/2026.4"] = "98DA90F18220A609DEB14D97C878B94DA16BDA7BD1883BD441DC97A42C62F113",
        ["ON/monitoring_policy/2026.4"] = "33ED22E0511B68C42F97B4785795328C367CFEC03E4E2910175DF6AB38B63AF1",
        ["ON/ohs_policy/2026.4"] = "226376024579E312A64CB3EE358302076C0C54FA703563822C1B8281A852854D",
        ["ON/violence_policy/2026.4"] = "5C9BF28D90A0E122A3103B0A601EF1720FA34DB84665928766346B51DA03470D",
        ["QC/harassment_policy/2026.4"] = "3D0513D3D95B9C4C6477B2DB2A6F989DF869C3C8ECEECB523FCDE9D178741264",
        ["QC/prevention_action_plan/2026.4"] = "5EE859CD7030681DD809B5BE443EBFF9BFADE48C0E19C00059C93893E4BEDD64",
        ["QC/prevention_program/2026.4"] = "0E0814C737F117BF419397A5E3B3B1A4EE965A705222328D372A8267F726C5F3",
        ["QC/privacy_policy/2026.4"] = "1436A72AC1A7092FA1C5F87A40741D3A889037B84134F846F04674608B29ED10",
    };

    private sealed record Version(string Key, string Label, DateTime PublishedOn, string BodyEn, string BodyFr);

    /// <summary>Seeded versions only: rows added by other tests have labels starting with t, or a 2999 date.</summary>
    private static async Task<List<Version>> SeededVersionsAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return (await connection.QueryAsync<Version>("""
            SELECT CONCAT(t.JurisdictionCode, '/', t.TemplateCode) AS [Key], v.VersionLabel AS Label, v.PublishedOn,
                   v.BodyEn, v.BodyFr
            FROM rules.TemplateVersion v
            JOIN rules.Template t ON t.TemplateId = v.TemplateId
            WHERE v.VersionLabel NOT LIKE 't%' AND v.PublishedOn < '2900-01-01'
            """)).AsList();
    }

    private static async Task<List<Version>> NewestAsync() =>
        (await SeededVersionsAsync()).GroupBy(v => v.Key)
            .Select(g => g.OrderByDescending(v => v.PublishedOn).ThenByDescending(v => v.Label, StringComparer.Ordinal).First())
            .ToList();

    /// <summary>The first lines of a body: its title heading and the paragraph right under it.</summary>
    private static string Top(string body) => string.Join("\n", body.Replace("\r", "").Split('\n').Take(2));

    [Fact]
    public async Task Every_template_is_classified_as_following_a_model_or_as_our_text()
    {
        var keys = (await NewestAsync()).Select(v => v.Key).Order().ToList();
        Assert.Equal(Models.Keys.Concat(OurText).Order().ToList(), keys);
        Assert.Equal(keys, TemplateProvenance.Templates.Keys.Order().ToList());
    }

    /// <summary>Legal review 2026-12-17 (m-03): the provenance moved out of the policy text to the owner's screen and
    /// the binder. The model or sources the text gave are the ones the provenance gives.</summary>
    [Fact]
    public void Templates_with_an_official_model_give_it_to_the_owner_and_the_others_their_official_sources()
    {
        foreach (var (key, (urlEn, urlFr)) in Models)
        {
            var model = TemplateProvenance.Templates[key].Model;
            Assert.True(model is not null, $"{key}: no official model");
            Assert.Equal(urlEn, model!.UrlEn);
            Assert.Equal(urlFr, model.UrlFr);
        }
        foreach (var key in OurText)
        {
            var provenance = TemplateProvenance.Templates[key];
            Assert.Null(provenance.Model);
            Assert.NotEmpty(provenance.Sources);
            Assert.All(provenance.Sources, s => Assert.True(s.UrlEn.StartsWith("https://") && s.UrlFr.StartsWith("https://"), key));
        }
    }

    /// <summary>Legal review 2026-12-17 (m-03): nothing on where the text comes from stays inside the policy text of
    /// the newest versions, in either language, and the rendered text (as signed and posted) has none either.</summary>
    [Fact]
    public async Task The_newest_policy_texts_have_no_source_note()
    {
        foreach (var v in await NewestAsync())
        {
            foreach (var body in new[] { v.BodyEn, v.BodyFr })
            {
                var rendered = TemplateRenderer.ToPlainText(TemplateRenderer.Render(body, new Dictionary<string, string?>(), f => "x"));
                foreach (var note in new[] { ModelEn, ModelFr, OurTextEn, OurTextFr, "Our text, written", "Notre texte, rédigé", "Texte fondé sur la structure", "Based on the structure" })
                    Assert.False(rendered.Contains(note, StringComparison.Ordinal), $"{v.Key} {v.Label}: \"{note}\" is still in the text");
            }
        }
    }

    [Fact]
    public async Task Quebec_English_is_an_unofficial_translation_and_French_needs_no_such_line()
    {
        foreach (var v in (await NewestAsync()).Where(v => v.Key.StartsWith("QC/", StringComparison.Ordinal)))
        {
            Assert.True(Top(v.BodyEn).Contains(UnofficialEn), $"{v.Key} {v.Label}: the English text is not marked as an unofficial translation");
            Assert.Equal(UnofficialEn, LawChange.UnofficialEnglishLine);
            Assert.DoesNotContain("Traduction", v.BodyFr);
        }
        foreach (var v in (await NewestAsync()).Where(v => v.Key.StartsWith("ON/", StringComparison.Ordinal)))
            Assert.DoesNotContain(UnofficialEn, v.BodyEn);
    }

    [Fact]
    public async Task French_model_and_source_lines_use_non_breaking_spaces()
    {
        foreach (var v in await NewestAsync())
        {
            var top = Top(v.BodyFr);
            Assert.DoesNotContain(" :", top);
            Assert.DoesNotContain("« ", v.BodyFr);
            Assert.DoesNotContain(" »", v.BodyFr);
        }
    }

    [Fact]
    public async Task Quebec_privacy_policy_is_the_governance_policy_not_the_website_confidentiality_policy()
    {
        var v = (await NewestAsync()).Single(v => v.Key == "QC/privacy_policy");
        Assert.StartsWith("## Personal Information Governance Policy", v.BodyEn);
        Assert.StartsWith("## Politique de gouvernance en matière de protection des renseignements personnels", v.BodyFr);
        Assert.Contains("section 3.2", v.BodyEn);
        Assert.Contains("section 8.2", v.BodyEn);
        Assert.Contains("article 3.2", v.BodyFr);
        Assert.Contains("article 8.2", v.BodyFr);
        Assert.DoesNotContain("This policy is published on our website", v.BodyEn);
        Assert.DoesNotContain("Cette politique est publiée sur notre site Web", v.BodyFr);
    }

    [Fact]
    public async Task Published_versions_never_change()
    {
        var published = (await SeededVersionsAsync()).Where(v => v.PublishedOn < new DateTime(2026, 12, 19))
            .ToDictionary(v => $"{v.Key}/{v.Label}", v => Hash(v.BodyEn, v.BodyFr));
        Assert.Equal(PublishedBodies.Keys.Order().ToList(), published.Keys.Order().ToList());
        foreach (var (key, hash) in PublishedBodies)
            Assert.True(published[key] == hash, $"{key}: a published text changed. Add a new version instead.");
    }

    private static string Hash(string en, string fr) =>
        Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(en.Replace("\r", "") + "|" + fr.Replace("\r", ""))));
}
