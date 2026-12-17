using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Pre-pilot fixes A (docs/qa/qa-report-prepilot-2026-12-17.md): M-01 a policy adopted later the same day is sent,
/// M-02 no double period after a name that ends with one, m-01 a one-line "- " answer is a list item, m-02 French
/// wording that fits a masculine document, m-04 no English title inside French text, m-07 "Eastern time".
/// </summary>
public class PrePilotFixesATests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private static readonly CultureInfo En = new("en-CA");
    private static readonly CultureInfo Fr = new("fr-CA");
    private static readonly Dictionary<string, string> English = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> French = Texts("SharedResource.fr.resx");

    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Maple Hardware Ltd.", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private static Dictionary<string, string> Texts(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return XDocument.Load(Path.Combine(dir!.FullName, "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
    }

    private async Task<int> AdoptAsync(string code)
    {
        var template = (await _policies.GetVersionAsync("ON", code))!;
        return (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
    }

    private async Task MoveBackAsync(string table, string where, int seconds)
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync($"EXEC sp_set_session_context N'TenantId', @TenantId; UPDATE {table} SET {(table == "auth.SigningToken" ? "CreatedUtc" : "AdoptedUtc")} = DATEADD(SECOND, -@Seconds, {(table == "auth.SigningToken" ? "CreatedUtc" : "AdoptedUtc")}) WHERE TenantId = @TenantId AND {where}",
            new { TenantId = _tenantId, Seconds = seconds });
    }

    // ---- M-01 ----

    [Fact]
    public async Task A_policy_adopted_after_the_last_email_makes_the_person_start_checked_and_be_sent()
    {
        var first = await AdoptAsync("harassment_policy");
        var alex = (await _employees.SaveAsync(_tenantId, null, "Alex", Email("alex"), "Clerk", "en")).EmployeeId!.Value;
        Assert.Equal(1, await _employees.RequestSignaturesAsync(_tenantId, _userId, null,
            [new SignatureRequest(alex, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")]));
        // The first policy was adopted, then emailed a minute later.
        await MoveBackAsync("tenant.AdoptedPolicy", $"AdoptedPolicyId = {first}", 120);
        await MoveBackAsync("auth.SigningToken", "1 = 1", 60);

        var row = (await _employees.PeopleToSignAsync(_tenantId)).Single(p => p.EmployeeId == alex);
        Assert.False(row.HasNewSinceLastEmail);
        Assert.True(row.EmailedRecentlyWithNothingNew(DateTime.UtcNow, 24));   // the same email: starts unchecked

        // Later the same day a second policy is adopted: the last email did not have it.
        await AdoptAsync("violence_policy");
        row = (await _employees.PeopleToSignAsync(_tenantId)).Single(p => p.EmployeeId == alex);
        Assert.Equal(2, row.Pending);
        Assert.True(row.HasNewSinceLastEmail);
        Assert.False(row.EmailedRecentlyWithNothingNew(DateTime.UtcNow, 24));  // starts checked

        // Sent from a page shown now: the double-click guard (links emailed after the page was shown) lets it through.
        var shown = new DateTime(DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond, DateTimeKind.Utc).AddSeconds(-1);
        Assert.Equal(1, await _employees.RequestSignaturesAsync(_tenantId, _userId, null,
            [new SignatureRequest(alex, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")], skipEmailedAfterUtc: shown));
        // A double click on that page sends nothing more, and the person is back to "nothing new".
        Assert.Equal(0, await _employees.RequestSignaturesAsync(_tenantId, _userId, null,
            [new SignatureRequest(alex, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")], skipEmailedAfterUtc: shown));
        row = (await _employees.PeopleToSignAsync(_tenantId)).Single(p => p.EmployeeId == alex);
        Assert.False(row.HasNewSinceLastEmail);
    }

    [Fact]
    public void Never_emailed_or_emailed_long_ago_starts_checked()
    {
        var now = DateTime.UtcNow;
        var never = new PersonToSign(1, "A", "a@x", "en", 1, null, null, null, 0, null) { NewestPolicyUtc = now.AddHours(-1) };
        Assert.False(never.HasNewSinceLastEmail);
        Assert.False(never.EmailedRecentlyWithNothingNew(now, 24));
        var old = never with { LastEmailedUtc = now.AddHours(-30) };
        Assert.False(old.EmailedRecentlyWithNothingNew(now, 24));
        var recent = never with { LastEmailedUtc = now.AddMinutes(-10) };
        Assert.True(recent.EmailedRecentlyWithNothingNew(now, 24));
        Assert.False((recent with { NewestPolicyUtc = now.AddMinutes(-5) }).EmailedRecentlyWithNothingNew(now, 24));
    }

    private static string Say(SendOutcome outcome, Dictionary<string, string> texts, CultureInfo culture) =>
        string.Join(" ", outcome.Sentences.Select(s => TextFormat.Format(texts[s.Key], s.Arguments, culture, culture)));

    [Fact]
    public void Nothing_sent_is_a_neutral_note_that_says_who_was_skipped_and_why()
    {
        var none = SendOutcome.Of(0, 0, ["Alex", "Chloé"], []);
        Assert.True(none.NothingSent);
        var english = Say(none, English, En);
        Assert.StartsWith("No email was sent.", english);
        Assert.Contains("Alex, Chloé", english);
        Assert.Contains("24 hours", english);
        Assert.DoesNotContain("Sent to 0", english);
        var french = Say(none, French, Fr);
        Assert.StartsWith("Aucun courriel n'a été envoyé.", french);
        Assert.DoesNotContain("Envoyé à 0", french);

        Assert.Contains("already emailed since this page was shown", Say(SendOutcome.Of(0, 0, [], ["Alex"]), English, En));
        Assert.Contains("Nobody was checked.", Say(SendOutcome.Of(0, 2, [], []), English, En));

        var sent = SendOutcome.Of(2, 1, ["Sam"], ["Kim", "Alex"]);
        Assert.False(sent.NothingSent);
        var text = Say(sent, English, En);
        Assert.StartsWith("Sent to 2 people. Each signature will show here and on the dashboard.", text);
        Assert.Contains("Not emailed: Sam", text);
    }

    // ---- M-02 ----

    [Theory]
    [InlineData("Maple Hardware Ltd.")]
    [InlineData("Café Belle-Rive inc.")]
    public void A_name_ending_with_a_period_gives_one_period_inside_a_policy_text(string name)
    {
        var blocks = TemplateRenderer.Render("Health and safety are part of every activity at {{business_name}}. We care.\nÀ titre de {{signed_by_title}} de {{business_name}}, je m'engage.",
            new Dictionary<string, string?> { ["business_name"] = name, ["signed_by_title"] = "Dir. gén." }, f => $"[{f}]");
        Assert.DoesNotContain("..", TemplateRenderer.ToPlainText(blocks));
        Assert.Contains($"de {name}, je", blocks[1].PlainText);   // a name not followed by a period keeps its own
        Assert.Equal("Health and safety are part of every activity at " + name + " We care.", blocks[0].PlainText);
    }

    [Theory]
    [InlineData("ON", "ohs_policy", "Maple Hardware Ltd.")]
    [InlineData("QC", "privacy_policy", "Café Belle-Rive inc.")]
    public async Task The_signed_text_of_every_template_has_no_double_period_in_either_language(string province, string code, string name)
    {
        var version = (await _policies.GetVersionAsync(province, code))!;
        var values = version.Fields.ToDictionary(f => f.FieldCode, f => (string?)"Dir. gén.");
        foreach (var culture in new[] { "en", "fr" })
        {
            var text = ProofText.Build(version, values, name, new DateTime(2026, 12, 17), culture);
            Assert.Contains(name, text);
            Assert.DoesNotContain("..", text);
        }
    }

    [Theory]
    [InlineData("Maple Hardware Ltd.")]
    [InlineData("Café Belle-Rive inc.")]
    public void Emails_have_one_period_after_a_name_inside_the_text_too(string name)
    {
        foreach (var (texts, culture) in new[] { (English, En), (French, Fr) })
        {
            var contact = TextFormat.Format(texts["PackEmailContact"], [name], culture, culture);
            Assert.DoesNotContain("..", contact);
            Assert.Contains(name, contact);   // the use not followed by a period keeps the name whole
            var reminder = TextFormat.Format(texts["StaffReminderEmailIntro"], [name, 2, 1], culture, culture);
            Assert.DoesNotContain("..", reminder);
        }
        Assert.Contains("Communiquez directement avec Café Belle-Rive inc. Complice envoie ce courriel pour Café Belle-Rive inc.;",
            TextFormat.Format(French["PackEmailContact"], ["Café Belle-Rive inc."], Fr, Fr));
    }

    // ---- m-01 ----

    [Fact]
    public void A_one_line_answer_starting_with_a_dash_is_a_list_item()
    {
        var body = "## Mesures\n{{measures}}\n{{who}}";
        var blocks = TemplateRenderer.Render(body, new Dictionary<string, string?>
        {
            ["measures"] = "- Coupures : gants, priorité haute, d'ici le 31 mars", ["who"] = "Julie vérifie chaque mois",
        }, f => $"[{f}]");
        Assert.Equal(BlockKind.ListItem, blocks[1].Kind);
        Assert.Equal("Coupures : gants, priorité haute, d'ici le 31 mars", blocks[1].PlainText);
        Assert.Equal(BlockKind.Paragraph, blocks[2].Kind);
        Assert.Equal("Julie vérifie chaque mois", blocks[2].PlainText);
        // The signed text (and so its fingerprint) reads the same as before: one line starting with "- ".
        Assert.Equal("Mesures\n- Coupures : gants, priorité haute, d'ici le 31 mars\nJulie vérifie chaque mois\n", TemplateRenderer.ToPlainText(blocks));
        // An empty answer still shows its blank.
        Assert.True(TemplateRenderer.Render("{{measures}}", new Dictionary<string, string?>(), f => $"[{f}]")[0].Segments[0].IsMissing);
    }

    // ---- m-02 ----

    [Theory]
    [InlineData("PolicyAdoptedOn")]
    [InlineData("PolicyAdoptedMessage")]
    [InlineData("PostReminder")]
    [InlineData("PolicyAdoptedBy")]
    [InlineData("AdoptButton")]
    [InlineData("SignSignedAt")]
    [InlineData("SignListSigned")]
    [InlineData("SignJustSigned")]
    [InlineData("SignJustSignedShort")]
    [InlineData("PackStepSignedOn")]
    [InlineData("PackReceiptSigned")]
    [InlineData("ProofAdoptedOn")]
    [InlineData("ProofSignedAt")]
    [InlineData("SignOffSheetVersion")]
    [InlineData("PersonSheetAdoptedOn")]
    [InlineData("PersonSheetColAdopted")]
    public void French_texts_about_any_document_fit_a_masculine_one(string key)
    {
        var text = French[key];
        foreach (var feminine in new[] { "adoptée", "Adoptée", "signée", "Signée", "cette politique", "Politique adoptée", "Affichez-la" })
            Assert.DoesNotContain(feminine, text);
    }

    // ---- m-04 ----

    [Fact]
    public void A_title_typed_in_English_only_shows_a_neutral_French_word_in_the_French_text()
    {
        var values = new Dictionary<string, string?> { ["signed_by_title:en"] = "Owner", ["signed_by_title:fr"] = "", ["signed_by_name"] = "Priya Shah" };
        Assert.Equal("responsable", PolicyValues.Answer(values, "signed_by_title", "fr"));
        Assert.Equal("Owner", PolicyValues.Answer(values, "signed_by_title", "en"));
        Assert.Equal("Priya Shah", PolicyValues.Answer(values, "signed_by_name", "fr"));
        // A French title is used as typed; a French title alone still shows in English text as typed.
        Assert.Equal("Présidente", PolicyValues.Answer(new Dictionary<string, string?> { ["signed_by_title:en"] = "President", ["signed_by_title:fr"] = "Présidente" }, "signed_by_title", "fr"));
        Assert.Equal("Présidente", PolicyValues.Answer(new Dictionary<string, string?> { ["signed_by_title:fr"] = "Présidente" }, "signed_by_title", "en"));
        // Other words to translate keep showing the other language until translated.
        Assert.Equal("Kitchen", PolicyValues.Answer(new Dictionary<string, string?> { ["workplace:en"] = "Kitchen" }, "workplace", "fr"));

        var field = new TemplateField("signed_by_title", 1, "Title", "Titre", null, null, true, 100, null, IsTranslatable: true);
        Assert.True(PolicyValues.FrenchTitleMissing(field, values));
        Assert.False(PolicyValues.FrenchTitleMissing(field, new Dictionary<string, string?> { ["signed_by_title:en"] = "Owner", ["signed_by_title:fr"] = "Propriétaire" }));
        Assert.False(PolicyValues.FrenchTitleMissing(field, new Dictionary<string, string?>()));
    }

    [Fact]
    public async Task The_French_Ontario_health_and_safety_policy_reads_a_titre_de_responsable()
    {
        var version = (await _policies.GetVersionAsync("ON", "ohs_policy"))!;
        var values = version.Fields.ToDictionary(f => f.IsTranslatable ? PolicyValues.Key(f.FieldCode, "en") : f.FieldCode, f => (string?)"x");
        values[PolicyValues.Key("signed_by_title", "en")] = "Owner";
        var french = ProofText.Build(version, values, "Maple Hardware Ltd.", new DateTime(2026, 12, 17), "fr");
        Assert.DoesNotContain("Owner", french);
        Assert.Contains("À titre de responsable de Maple Hardware Ltd.", french);
        Assert.Contains("Owner", ProofText.Build(version, values, "Maple Hardware Ltd.", new DateTime(2026, 12, 17), "en"));
    }

    // ---- m-07 ----

    [Fact]
    public void Proof_documents_say_Eastern_time_not_Toronto()
    {
        Assert.DoesNotContain(English.Values, v => v.Contains("Toronto time"));
        Assert.DoesNotContain(French.Values, v => v.Contains("heure de Toronto"));
        Assert.Contains("(Eastern time)", English["ProofSignedAtValue"]);
        Assert.Contains("(Eastern time)", English["ProofGenerated"]);
        Assert.Contains("(Eastern time)", English["ContractCertInitialTimes"]);
        Assert.Contains("(heure de l'Est)", French["ContractCertInitialTimes"]);
    }
}
