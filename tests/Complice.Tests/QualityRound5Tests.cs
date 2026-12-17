using System.Security.Cryptography;
using System.Xml.Linq;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Subcontractors;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Quality round 5 (docs/qa/quality-loop.md), the leftovers of round 3's bug hunt: an own policy naming the business
/// keeps its signed text after a rename; a double click on the subcontractor page adds once; a form sent to no handler
/// answers 404; the accountant's French menu fits a 1280 px laptop; the business's documents never name Complice; the
/// business data export includes the own policies still waiting as drafts. The browser paths "Quality round 5: ..." run
/// the pages for real.
/// </summary>
public class QualityRound5Tests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(LongDate.EasternTime(DateTime.UtcNow));

    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly BusinessData _businesses = new(Connections);
    private readonly SubcontractorData _subcontractors = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var tenantId in _tenants)
        {
            await using var connection = await Connections.OpenForTenantAsync(tenantId);
            await connection.ExecuteAsync("""
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
                EXEC tenant.Tenant_Purge @TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await using var plain = await Connections.OpenAsync();
        await plain.ExecuteAsync("""
            DELETE FROM ops.TenantClosure WHERE TenantId IN @Tenants;
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM auth.AppUser WHERE UserId IN @Users;
            """, new { Tenants = _tenants, Users = _users, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    private static readonly Dictionary<string, string> OntarioAnswers = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "yes",
    };

    private async Task<(int UserId, int TenantId)> BusinessAsync(string legalName)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email($"owner{_users.Count}") });
        _users.Add(userId);
        var tenantId = (await _businesses.CreateAsync(userId, "ON", legalName, "en", OntarioAnswers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    /// <summary>Signs every pending policy of the link exactly as the signing page does (the adoption's answers, the
    /// business's name as the link gives it, the adoption date, in the language read).</summary>
    private async Task SignAllAsync(string token, string name)
    {
        while ((await _employees.GetSigningBundleAsync(token))! is { Pending.Count: > 0 } bundle)
        {
            var policy = bundle.Pending[0];
            var version = OwnPolicies.AsVersion(policy.OwnPolicyId!.Value, null, policy.TitleEn, policy.TitleFr, policy.BodyEn, policy.BodyFr, policy.AdoptedOn);
            var text = TemplateRenderer.ToPlainText(ProofText.Render(version, policy.Values, bundle.LegalName, policy.AdoptedOn, "en"));
            Assert.Equal(SignStatus.Signed, await _employees.SignAsync(bundle.TenantId, token, name, "en", text, "203.0.113.7", "Test browser",
                null, policy.AdoptedPolicyId, EmployeeData.HashDocument(text)));
        }
    }

    /// <summary>Leftover 1: the business's name at adoption is kept with an own policy, so a rename never changes the
    /// text signed: the certificate still prints it (its fingerprint matches) and the journal is intact.</summary>
    [Fact]
    public async Task An_own_policy_naming_the_business_keeps_its_signed_text_after_a_rename()
    {
        var (userId, tenantId) = await BusinessAsync("Round Five Old Name inc.");
        var saved = await _policies.SaveOwnAsync(tenantId, userId, null,
            new OwnPolicyInput("Shoes", null, "## Shoes\n{{business_name}} asks everyone to wear closed shoes.", null, null, Today));
        Assert.Equal(OwnPolicySaveStatus.Saved, saved.Status);

        var employeeId = (await _employees.SaveAsync(tenantId, null, "Rae Fortin", Email("rae"), null, "en")).EmployeeId!.Value;
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(tenantId, userId, null, employeeId, token)).Status);
        await SignAllAsync(token, "Rae Fortin");

        var proof = new SignatureProofData(Connections, _policies);
        var signature = Assert.Single((await proof.ForLinkAsync(token))!);
        Assert.True(signature.TextMatches);
        Assert.Contains("Round Five Old Name inc. asks everyone", signature.Text);

        var profile = (await _businesses.GetAsync(tenantId))!;
        Assert.Equal(SaveBusinessStatus.Saved, await _businesses.SaveAsync(tenantId, userId, "Round Five New Name inc.", profile.Answers));
        Assert.Equal("Round Five New Name inc.", (await _businesses.GetAsync(tenantId))!.LegalName);

        var after = (await proof.GetAsync(tenantId, signature.Record.AcknowledgmentId, null))!;
        Assert.True(after.TextMatches, "a rename broke the proof of a signed own policy");
        Assert.Equal(signature.Text, after.Text);
        Assert.DoesNotContain("New Name", after.Text);
        Assert.True((await new ProofData(Connections).VerifyAsync(tenantId)).Intact);

        // The adoption keeps the name as an answer, as a template's adoption does.
        var adopted = (await _policies.GetLatestAdoptionAsync(tenantId, OwnPolicies.Code(saved.OwnPolicyId!.Value)))!;
        Assert.Equal("Round Five Old Name inc.", adopted.Values[TemplateRenderer.BusinessNameField]);
        var sql = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "OwnPolicy_Save.sql"));
        Assert.Contains("t.[LegalName] AS [business_name],", sql);
        Assert.Contains("FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)", sql);
    }

    /// <summary>Leftover 2: the same subcontractor or document sent twice from the same form (a double click) is added
    /// once and the second click is answered as the first; the same values from a form shown later are added again.</summary>
    [Fact]
    public async Task A_double_click_on_the_subcontractor_page_adds_the_subcontractor_and_its_document_once()
    {
        var (userId, tenantId) = await BusinessAsync("Round Five Subcontractors inc.");
        var shown = DateTime.UtcNow.AddSeconds(-5);
        var first = await _subcontractors.AddAsync(tenantId, userId, "Cy Double", "cy@example.com", null, shownUtc: shown);
        var second = await _subcontractors.AddAsync(tenantId, userId, " Cy Double ", "cy@example.com", null, shownUtc: shown);
        Assert.Equal(SubcontractorResultStatus.Saved, second.Status);
        Assert.Equal(first.Id, second.Id);
        var (subs, _) = await _subcontractors.ListAsync(tenantId);
        Assert.Single(subs, s => s.Name == "Cy Double");
        // Another address is another subcontractor; without the time shown (an import, the tests), no guard.
        Assert.NotEqual(first.Id, (await _subcontractors.AddAsync(tenantId, userId, "Cy Double", "other@example.com", null, shownUtc: shown)).Id);
        Assert.NotEqual(first.Id, (await _subcontractors.AddAsync(tenantId, userId, "Cy Double", "cy@example.com", null)).Id);

        var sub = first.Id!.Value;
        var file = new SubcontractorFile("tenants/test/subcontractors/a.pdf", "clearance.pdf", "application/pdf");
        var document = new NewSubcontractorDocument(sub, "wsib_clearance", Today.AddDays(-3), Today.AddDays(60), file);
        var added = await _subcontractors.AddDocumentAsync(tenantId, userId, document, shownUtc: shown);
        Assert.False(added.Duplicate);
        Assert.False(added.Replaced);
        var again = await _subcontractors.AddDocumentAsync(tenantId, userId, document with { File = file with { FileKey = "tenants/test/subcontractors/b.pdf" } }, shownUtc: shown);
        Assert.True(again.Duplicate);
        Assert.False(again.Replaced);
        Assert.Equal(added.Id, again.Id);
        var (_, documents) = await _subcontractors.ListAsync(tenantId);
        Assert.Single(documents, d => d.ContractorId == sub);

        // A newer clearance from a form shown after the first was saved replaces it; its double click is answered "replaced".
        var later = DateTime.UtcNow.AddSeconds(2);
        await using (var connection = await Connections.OpenForTenantAsync(tenantId))
            await connection.ExecuteAsync("UPDATE tenant.ContractorDocument SET RecordedUtc = DATEADD(MINUTE, -5, RecordedUtc) WHERE TenantId = @TenantId", new { TenantId = tenantId });
        var newer = await _subcontractors.AddDocumentAsync(tenantId, userId, document with { ObtainedOn = Today, File = null }, shownUtc: later.AddMinutes(-1));
        Assert.True(newer.Replaced);
        Assert.False(newer.Duplicate);
        var newerAgain = await _subcontractors.AddDocumentAsync(tenantId, userId, document with { ObtainedOn = Today, File = null }, shownUtc: later.AddMinutes(-1));
        Assert.True(newerAgain.Duplicate);
        Assert.True(newerAgain.Replaced);
        Assert.Equal(newer.Id, newerAgain.Id);
        Assert.Equal(2, (await _subcontractors.ListAsync(tenantId)).Documents.Count(d => d.ContractorId == sub));

        // The page gives the time it was shown and deletes the second click's copy of the file.
        var page = Web("Pages", "App", "Subcontractors.cshtml");
        Assert.Equal(3, page.Split("name=\"ShownTicks\" value=\"@Model.NowTicks\"").Length - 1);
        var model = Web("Pages", "App", "Subcontractors.cshtml.cs");
        Assert.Contains("SignaturesModel.ShownUtc(ShownTicks)", model);
        Assert.Contains("if (result.Duplicate && file is not null) await files.DeleteAsync(file.FileKey, cancellationToken);", model);
    }

    /// <summary>Leftover 3: a POST, PUT, PATCH or DELETE that matches no handler answers 404 before the page runs (it
    /// rendered the page without loading it: a 500 and an app error); GET and HEAD are left alone.</summary>
    [Fact]
    public void A_form_sent_to_no_handler_answers_404()
    {
        var filter = Web("MissingHandler.cs");
        Assert.Contains("class MissingHandler : IPageFilter", filter);
        Assert.Contains("context.HandlerMethod is null && !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method)", filter);
        Assert.Contains("context.Result = new NotFoundResult();", filter);
        var program = Web("Program.cs");
        Assert.Contains("options.Filters.Add(new Complice.Web.MissingHandler());", program);
        // The error page shown for that 404 takes a POST (UseStatusCodePagesWithReExecute keeps the method).
        Assert.Contains("public void OnPost() => Prepare();", Web("Pages", "Error.cshtml.cs"));
    }

    /// <summary>Leftover 4: an accountant's menu has Clients too; from 1200 px their header uses the screen's width.</summary>
    [Fact]
    public void The_accountants_menu_has_room_for_Clients_on_a_1280_laptop()
    {
        var layout = Web("Pages", "Shared", "_Layout.cshtml");
        Assert.Contains("Complice.Web.Auth.UserClaims.HasPractice(User) ? \" has-clients\" : \"\"", layout);
        var css = Web("wwwroot", "css", "site.css");
        var rule = css.IndexOf("header .navbar-expand-xl.has-clients > .container { max-width: 1560px; }", StringComparison.Ordinal);
        Assert.True(rule > 0);
        Assert.Contains("@media (min-width: 1200px)", css[Math.Max(0, rule - 80)..rule]);
    }

    /// <summary>Leftover 5 (owner rule 2026-12-16): the business's documents never name Complice. The binder prints how a
    /// link was shown, the certificate names the policy's version and the sign-off sheet, and the binder and poster
    /// pack PDFs carry the business as their creator. Proof wording about what Complice recorded stays.</summary>
    [Fact]
    public void Older_texts_in_business_documents_do_not_name_Complice()
    {
        foreach (var key in new[] { "BinderLinkShownNoName", "ProofVersionTemplate", "ProofAnnexNotePaper" })
        {
            Assert.DoesNotContain("Complice template", English[key]);
            Assert.DoesNotContain("Modèle Complice", French[key]);
        }
        Assert.Equal("through a link shown on screen (QR code or text message)", English["BinderLinkShownNoName"]);
        Assert.Equal("au moyen d'un lien affiché à l'écran (code QR ou texto)", French["BinderLinkShownNoName"]);
        Assert.Equal("Template “{0}”, version {1}", English["ProofVersionTemplate"]);
        Assert.Equal("Modèle « {0} », version {1}", French["ProofVersionTemplate"]);
        Assert.DoesNotContain("Complice sign-off sheet", English["ProofAnnexNotePaper"]);
        Assert.Contains("The sign-off sheet prints", English["ProofAnnexNotePaper"]);
        Assert.Contains("La feuille de signature porte", French["ProofAnnexNotePaper"]);
        // The proof's own wording (what the recording system recorded) still names it.
        Assert.Contains("Complice", English["ProofCertificateIntro"]);
        Assert.Contains("Complice", English["ProofAnnexNotePaper"]);

        Assert.DoesNotContain("Creator = \"Complice\"", Core("Binder", "BinderDocument.cs"));
        Assert.DoesNotContain("Creator = \"Complice\"", Core("Posters", "PosterPackDocument.cs"));
        Assert.Contains("Creator = content.BusinessName", Core("Binder", "BinderDocument.cs"));
    }

    /// <summary>Leftover 6: the business data export includes the own policies still waiting as drafts (their PDF goes in
    /// the ZIP through FileKey). Drafts are the only draft data a business keeps.</summary>
    [Fact]
    public async Task The_business_export_includes_own_policy_drafts()
    {
        var (userId, tenantId) = await BusinessAsync("Round Five Export inc.");
        var hash = SHA256.HashData([5]);
        var (status, draftId) = await _policies.AddDraftAsync(tenantId, userId,
            new NewOwnPolicyDraft("Dress code", "en", "tenants/test/own-policies/r5.pdf", "Dress code.pdf", 100, 1, hash));
        Assert.Equal(DraftStatus.Done, status);

        var tables = await new AccountData(Connections).ExportBusinessAsync(tenantId);
        Assert.Equal(AccountData.Tables.Length, tables.Count);
        Assert.All(tables, t => Assert.DoesNotContain("table-", t.Name));
        var drafts = Assert.Single(tables, t => t.Name == "own-policy-drafts");
        var row = Assert.Single(drafts.Rows);
        Assert.Equal(draftId, row[drafts.Columns.ToList().IndexOf("OwnPolicyDraftId")]);
        Assert.Equal("Dress code", row[drafts.Columns.ToList().IndexOf("Title")]);
        Assert.Equal("tenants/test/own-policies/r5.pdf", row[drafts.Columns.ToList().IndexOf("FileKey")]);
        Assert.Equal(Convert.ToHexStringLower(hash), row[drafts.Columns.ToList().IndexOf("FileHashHex")]);

        // Every table of the tenant schema holding a business's data is exported.
        var export = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "Tenant_Export.sql"));
        foreach (var table in Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Tables"), "*.sql").Select(Path.GetFileNameWithoutExtension))
            Assert.Contains($"[tenant].[{table}]", export);
        Assert.Contains("own-policy-drafts.csv", Web("Account", "BusinessExport.cs"));
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));
    private static string Core(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Core", .. parts]));

    private static Dictionary<string, string> Entries(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly Dictionary<string, string> English = Entries("SharedResource.resx");
    private static readonly Dictionary<string, string> French = Entries("SharedResource.fr.resx");
}
