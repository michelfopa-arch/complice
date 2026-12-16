using System.Security.Cryptography;
using System.Xml.Linq;
using Complice.Core.Auth;
using Complice.Core.Contracts;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// The review reminder of the business's own policies (roadmap #108) and own policies as PDFs uploaded many at once
/// (roadmap #109, step 1; docs/design/own-policy-pdfs-2026-12-16.md), for a new test business each time.
/// </summary>
public class OwnPolicyPdfTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PolicyData _policies = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<(int TenantId, int UserId)> _created = [];
    private int _userId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync() => await CreateAsync("ON");

    private async Task CreateAsync(string jurisdiction)
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email($"owner{_created.Count}") });
        var answers = jurisdiction == "QC"
            ? new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no" }
            : new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
            };
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, jurisdiction, "Own PDF Test", "en", answers)).User!.TenantId!.Value;
        _created.Add((_tenantId, _userId));
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        foreach (var (tenantId, userId) in _created)
        {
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
                DELETE FROM tenant.OwnPolicyDraft WHERE TenantId = @TenantId;
                DELETE FROM tenant.OwnPolicy WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { UserId = userId, TenantId = tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
        }
    }

    private static OwnPolicyInput English(string body, int? reviewMonths = null, DateOnly? adoptedOn = null) =>
        new("Dress code", null, body, null, null, adoptedOn ?? Today, reviewMonths);

    /// <summary>A checked PDF kept as a draft, with a fake file key (the database never reads the file).</summary>
    private async Task<(int DraftId, byte[] Hash)> DraftAsync(string fileName, string language = "en", int pages = 2)
    {
        var bytes = ContractPdfTests.SamplePdf(pages);
        var check = ContractPdf.Inspect(bytes, fileName);
        Assert.True(check.IsOk);
        var (status, id) = await _policies.AddDraftAsync(_tenantId, _userId, new NewOwnPolicyDraft(
            OwnPolicies.TitleFromFileName(fileName), language, $"tenants/test/own-policies/{Guid.NewGuid():N}.pdf", fileName,
            bytes.Length, check.PageCount, check.Sha256!));
        Assert.Equal(DraftStatus.Done, status);
        return (id!.Value, check.Sha256!);
    }

    // ---- Roadmap #108: the review the owner chose ---------------------------------------------------------------------

    [Fact]
    public async Task The_review_counts_from_the_latest_adoption_and_a_new_version_resets_it()
    {
        var saved = await _policies.SaveOwnAsync(_tenantId, _userId, null, English("v1", adoptedOn: Today.AddMonths(-13)));
        var own = Assert.Single(await _policies.ListOwnAsync(_tenantId));
        Assert.Equal(12, own.ReviewMonths);   // the default
        Assert.Equal(Today.AddMonths(-1).ToDateTime(TimeOnly.MinValue), own.NextReviewOn);
        Assert.True(own.IsReviewDue(Today));

        // A new version today resets the date; 24 months moves it further.
        await _policies.SaveOwnAsync(_tenantId, _userId, saved.OwnPolicyId, English("v2", reviewMonths: 24));
        own = Assert.Single(await _policies.ListOwnAsync(_tenantId));
        Assert.Equal((24, Today.AddMonths(24).ToDateTime(TimeOnly.MinValue)), (own.ReviewMonths, own.NextReviewOn));
        Assert.False(own.IsReviewSoon(Today, ReminderDigest.UpcomingDays));

        // Saving without a choice keeps it; "no reminder" leaves no date.
        await _policies.SaveOwnAsync(_tenantId, _userId, saved.OwnPolicyId, English("v3"));
        Assert.Equal(24, Assert.Single(await _policies.ListOwnAsync(_tenantId)).ReviewMonths);
        await _policies.SaveOwnAsync(_tenantId, _userId, saved.OwnPolicyId, English("v4", reviewMonths: 0));
        own = Assert.Single(await _policies.ListOwnAsync(_tenantId));
        Assert.Equal((0, (DateTime?)null), (own.ReviewMonths, own.NextReviewOn));
        Assert.Equal(0, (await _policies.GetLatestAdoptionAsync(_tenantId, own.Code))!.ReviewMonths);

        Assert.Equal(OwnPolicySaveStatus.ReviewInvalid, (await _policies.SaveOwnAsync(_tenantId, _userId, null, English("x", reviewMonths: 6))).Status);
    }

    [Fact]
    public void The_weekly_email_and_the_dashboard_list_reviews_due_or_within_30_days()
    {
        OwnPolicySummary Own(int id, int? daysAhead) => new()
        {
            OwnPolicyId = id, TitleEn = $"P{id}", AdoptedOn = Today.AddYears(-1).ToDateTime(TimeOnly.MinValue),
            ReviewMonths = daysAhead is null ? 0 : 12,
            NextReviewOn = daysAhead is { } d ? Today.AddDays(d).ToDateTime(TimeOnly.MinValue) : null,
        };
        var listed = ReminderDigest.OwnReviewsOf([Own(1, 40), Own(2, 10), Own(3, -5), Own(4, null), Own(5, 30)], Today);

        Assert.Equal([3, 2, 5], listed.Select(p => p.OwnPolicyId));
        var digest = ReminderDigest.Build([], [], Today) with { OwnReviews = listed };
        Assert.Equal(3, digest.ItemCount);
        Assert.False(digest.IsEmpty);
    }

    [Fact]
    public void The_review_choices_are_the_owners_own_and_never_called_a_legal_requirement()
    {
        Assert.Equal([12, 24, 0], OwnPolicies.ReviewChoices);
        Assert.Equal(12, OwnPolicies.CleanReview(null));
        Assert.Equal(12, OwnPolicies.CleanReview(6));
        Assert.Equal(0, OwnPolicies.CleanReview(0));
        foreach (var (texts, words) in new[] { (EnglishTexts, new[] { "own choice", "not a legal requirement" }), (FrenchTexts, ["propre choix", "pas une exigence légale"]) })
        {
            var hint = texts["OwnReviewHint"];
            Assert.All(words, w => Assert.Contains(w, hint, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain("must", texts["DashOwnReviewsHint"]);
        }
    }

    // ---- Roadmap #109: PDFs uploaded many at once ---------------------------------------------------------------------

    [Theory]
    [InlineData("Dress code.pdf", "Dress code")]
    [InlineData(@"C:\docs\health_and_safety.PDF", "health and safety")]
    [InlineData("  .pdf", "Policy")]
    public void A_draft_is_named_after_its_file(string fileName, string title) =>
        Assert.Equal(title, OwnPolicies.TitleFromFileName(fileName));

    [Fact]
    public void The_text_standing_for_a_pdf_names_the_file_its_pages_and_its_fingerprint_never_the_software()
    {
        var hash = SHA256.HashData([1, 2, 3]);
        var pdf = new PolicyPdf("k", "Code {{of}} conduct.pdf", 3, hash);
        var version = OwnPolicies.AsVersion(7, null, null, "Code de conduite", null, null, Today.ToDateTime(TimeOnly.MinValue), pdf);

        Assert.Same(pdf, version.Pdf);
        Assert.Equal(("Code de conduite", "Code de conduite"), (version.TitleEn, version.TitleFr));
        foreach (var culture in new[] { "en", "fr" })
        {
            var text = ProofText.Build(version, new Dictionary<string, string?>(), "Own PDF Test", Today.ToDateTime(TimeOnly.MinValue), culture);
            Assert.Contains(Convert.ToHexString(hash).ToLowerInvariant(), text);
            Assert.Contains("3 pages", text);
            Assert.DoesNotContain("{{", text);
            Assert.DoesNotContain("Complice", text, StringComparison.OrdinalIgnoreCase);
        }
        Assert.Contains("«\u00A0Code ((of)) conduct.pdf\u00A0»", pdf.Body("fr"));
        Assert.Contains("fichier\u00A0:", pdf.Body("fr"));
    }

    [Fact]
    public async Task Adopt_all_turns_each_draft_into_a_pdf_policy_insert_only_and_removes_the_drafts()
    {
        var (dress, dressHash) = await DraftAsync("Dress code.pdf");
        var (safety, _) = await DraftAsync("Safety.pdf", "both", pages: 1);
        var (unwanted, _) = await DraftAsync("Old memo.pdf");
        Assert.Equal(3, (await _policies.ListDraftsAsync(_tenantId)).Count);

        // A draft removed gives back its file key, once.
        Assert.StartsWith("tenants/test/own-policies/", await _policies.RemoveDraftAsync(_tenantId, unwanted));
        Assert.Null(await _policies.RemoveDraftAsync(_tenantId, unwanted));

        Assert.Empty(await _policies.ListOwnAsync(_tenantId));   // nothing adopted before the click
        var (status, adopted) = await _policies.AdoptDraftsAsync(_tenantId, _userId,
            [new DraftChoice(dress, "Dress code 2026", "en"), new DraftChoice(safety, "Safety", "both", "harassment_policy")], Today, 24);
        Assert.Equal((DraftStatus.Done, 2), (status, adopted));
        Assert.Empty(await _policies.ListDraftsAsync(_tenantId));

        var own = await _policies.ListOwnAsync(_tenantId);
        Assert.Equal(["Dress code 2026", "Safety"], own.Select(p => p.Title("en")));
        Assert.All(own, p => Assert.True(p.IsPdf));
        Assert.All(own, p => Assert.Equal(Today.AddMonths(24).ToDateTime(TimeOnly.MinValue), p.NextReviewOn));
        var dressPolicy = (await _policies.GetLatestAdoptionAsync(_tenantId, own[0].Code))!;
        Assert.Equal(("Dress code 2026", (string?)null, (string?)null, "Dress code.pdf", 2), (dressPolicy.TitleEn, dressPolicy.TitleFr, dressPolicy.BodyEn, dressPolicy.FileName, dressPolicy.PageCount));
        Assert.Equal(dressHash, dressPolicy.FileHash);
        Assert.Equal(dressHash, dressPolicy.Pdf!.FileHash);
        Assert.Equal(("Safety", "Safety"), ((await _policies.GetLatestAdoptionAsync(_tenantId, own[1].Code))!.TitleEn, (await _policies.GetLatestAdoptionAsync(_tenantId, own[1].Code))!.TitleFr));

        // The obligation the owner said it meets is done, as for a typed own policy.
        var obligation = Assert.Single(await new Complice.Core.Rules.ObligationData(Connections).ForTenantAsync(_tenantId), o => o.ObligationCode == "harassment_policy");
        Assert.Equal(Complice.Core.Rules.ObligationStatus.Done, obligation.Status);

        // A second click finds nothing left to adopt.
        Assert.Equal(DraftStatus.NotFound, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new DraftChoice(dress, "x", "en")], Today, 12)).Status);

        // Insert-only: a new title adds an adoption with the same file; the first row is unchanged; the content hashes are the file's.
        await _policies.SaveOwnAsync(_tenantId, _userId, own[0].OwnPolicyId, new OwnPolicyInput("Dress code", null, "ignored", null, null, Today));
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var rows = (await connection.QueryAsync<(string? TitleEn, string? BodyEn, byte[] FileHash, byte[] ContentHashEn, byte[] ContentHashFr)>(
            "SELECT TitleEn, BodyEn, FileHash, ContentHashEn, ContentHashFr FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId AND OwnPolicyId = @Id ORDER BY AdoptedPolicyId",
            new { TenantId = _tenantId, Id = own[0].OwnPolicyId })).ToList();
        Assert.Equal(["Dress code 2026", "Dress code"], rows.Select(r => r.TitleEn));
        Assert.All(rows, r =>
        {
            Assert.Null(r.BodyEn);
            Assert.All(new[] { r.FileHash, r.ContentHashEn, r.ContentHashFr }, h => Assert.Equal(dressHash, h));
        });
    }

    [Fact]
    public async Task Adopt_all_is_all_or_none_and_checks_titles_dates_and_reviews()
    {
        var (a, _) = await DraftAsync("A.pdf");
        var (b, _) = await DraftAsync("B.pdf");

        Assert.Equal(DraftStatus.TextMissing, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(a, "A", "en"), new(b, "  ", "en")], Today, 12)).Status);
        Assert.Equal(DraftStatus.InvalidDate, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(a, "A", "en")], Today.AddDays(1), 12)).Status);
        Assert.Equal(DraftStatus.ReviewInvalid, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(a, "A", "en")], Today, 6)).Status);
        Assert.Equal(DraftStatus.ObligationInvalid, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(a, "A", "en", "nope")], Today, 12)).Status);
        Assert.Equal(DraftStatus.NotFound, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(a, "A", "en"), new(int.MaxValue, "X", "en")], Today, 12)).Status);
        Assert.Empty(await _policies.ListOwnAsync(_tenantId));
        Assert.Equal(2, (await _policies.ListDraftsAsync(_tenantId)).Count);

        // Only the drafts listed (those the owner saw) are adopted.
        Assert.Equal((DraftStatus.Done, 1), await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(a, "A", "en")], Today, 0));
        Assert.Equal(b, Assert.Single(await _policies.ListDraftsAsync(_tenantId)).OwnPolicyDraftId);
        Assert.Null(Assert.Single(await _policies.ListOwnAsync(_tenantId)).NextReviewOn);
    }

    [Fact]
    public async Task At_most_twenty_drafts_wait_at_once()
    {
        for (var i = 0; i < OwnPolicies.MaxDraftFiles; i++)
        {
            var (status, _) = await _policies.AddDraftAsync(_tenantId, _userId,
                new NewOwnPolicyDraft($"P{i}", "en", $"k{i}", $"P{i}.pdf", 100, 1, SHA256.HashData([(byte)i])));
            Assert.Equal(DraftStatus.Done, status);
        }
        Assert.Equal(DraftStatus.Full, (await _policies.AddDraftAsync(_tenantId, _userId,
            new NewOwnPolicyDraft("P", "en", "k", "P.pdf", 100, 1, SHA256.HashData([99])))).Status);
    }

    [Fact]
    public async Task In_Quebec_a_document_in_English_only_is_refused()
    {
        await CreateAsync("QC");
        var (english, _) = await DraftAsync("Policy.pdf", "en");
        var (french, _) = await DraftAsync("Politique.pdf", "fr");

        Assert.Equal(DraftStatus.TextMissing, (await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(english, "Policy", "en")], Today, 12)).Status);
        Assert.Equal((DraftStatus.Done, 2), await _policies.AdoptDraftsAsync(_tenantId, _userId,
            [new(english, "Policy", "both"), new(french, "Politique", "fr")], Today, 12));

        // Saving a PDF policy in English only is refused there too.
        var own = (await _policies.ListOwnAsync(_tenantId))[1];
        Assert.Equal(OwnPolicySaveStatus.TextMissing, (await _policies.SaveOwnAsync(_tenantId, _userId, own.OwnPolicyId,
            new OwnPolicyInput("Policy", null, null, null, null, Today))).Status);
    }

    [Fact]
    public async Task Another_business_never_sees_lists_removes_or_adopts_the_drafts()
    {
        var (draft, _) = await DraftAsync("Mine.pdf");
        var mine = (_tenantId, _userId);
        await CreateAsync("ON");
        var other = (_tenantId, _userId);

        Assert.Empty(await _policies.ListDraftsAsync(other._tenantId));
        Assert.Null(await _policies.RemoveDraftAsync(other._tenantId, draft));
        Assert.Equal(DraftStatus.NotFound, (await _policies.AdoptDraftsAsync(other._tenantId, other._userId, [new(draft, "Mine", "en")], Today, 12)).Status);

        // Row-Level Security: a connection for the other business sees no draft of this one, even without a filter.
        await using (var connection = await Connections.OpenForTenantAsync(other._tenantId))
            Assert.Equal(0, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.OwnPolicyDraft WHERE OwnPolicyDraftId = @Id", new { Id = draft }));

        Assert.Single(await _policies.ListDraftsAsync(mine._tenantId));
    }

    [Fact]
    public async Task An_employee_signs_the_pdf_and_the_proof_records_the_files_fingerprint()
    {
        var (draft, hash) = await DraftAsync("Code of conduct.pdf", pages: 3);
        await _policies.AdoptDraftsAsync(_tenantId, _userId, [new(draft, "Code of conduct", "en")], Today, 12);
        var own = Assert.Single(await _policies.ListOwnAsync(_tenantId));
        var employee = (await _employees.SaveAsync(_tenantId, null, "Ana", Email("ana"), null, "fr")).EmployeeId!.Value;

        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await _employees.RequestSignaturesAsync(_tenantId, _userId, own.AdoptedPolicyId,
            [new SignatureRequest(employee, token, "Sign", "<p>link</p>", "link")]));
        var policy = Assert.Single((await _employees.GetSigningBundleAsync(token))!.Pending);
        Assert.Equal(("Code of conduct.pdf", 3), (policy.Pdf!.FileName, policy.Pdf.PageCount));
        Assert.Equal(hash, policy.Pdf.FileHash);

        // A page that showed another file is refused; the file's fingerprint signs.
        Assert.Equal(SignStatus.TextChanged, await _employees.SignAsync(_tenantId, token, "Ana", "fr", "", null, null,
            adoptedPolicyId: own.AdoptedPolicyId, shownHash: SHA256.HashData([9]), documentHash: hash));
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, token, "Ana", "fr", "", null, null,
            adoptedPolicyId: own.AdoptedPolicyId, shownHash: hash, documentHash: hash));

        var proof = new SignatureProofData(Connections, _policies);
        var signed = Assert.Single((await proof.ForLinkAsync(token))!);
        Assert.Equal(hash, signed.Record.DocumentHash);
        Assert.Equal(hash, signed.Fingerprint);
        Assert.True(signed.SignedPdf);
        Assert.True(signed.TextMatches);

        var content = ProofDocument.Build([signed], ProofMode.Certificate, Words("fr"), "fr", DateTime.UtcNow);
        var section = Assert.Single(content.Sections);
        Assert.Contains(section.Facts, f => f.Label == FrenchTexts["ProofFingerprintPdf"] && f.Value == ProofText.Hex(hash));
        Assert.Null(section.AnnexText);
        Assert.Contains("Code of conduct.pdf", section.AnnexNote);
        Assert.Equal("Code of conduct.pdf", section.AnnexFileName);

        // A new title with the same file keeps the signature; a new file asks again.
        await _policies.SaveOwnAsync(_tenantId, _userId, own.OwnPolicyId, new OwnPolicyInput("Our code of conduct", null, null, null, null, Today));
        Assert.NotNull(Assert.Single((await _employees.SignaturesForPolicyAsync(_tenantId, own.Code)).Employees).SignedUtc);
        var other = ContractPdfTests.SamplePdf(1);
        await _policies.SaveOwnAsync(_tenantId, _userId, own.OwnPolicyId, new OwnPolicyInput("Our code of conduct", null, null, null, null, Today),
            newFile: new NewOwnPolicyDraft("x", "en", "tenants/test/own-policies/new.pdf", "New.pdf", other.Length, 1, SHA256.HashData(other)));
        Assert.Null(Assert.Single((await _employees.SignaturesForPolicyAsync(_tenantId, own.Code)).Employees).SignedUtc);
    }

    [Fact]
    public void The_upload_refuses_what_the_contracts_refuse()
    {
        Assert.Equal(ContractPdfStatus.WordFile, ContractPdf.Inspect("PK\u0003\u0004 docx"u8.ToArray(), "policy.docx").Status);
        Assert.Equal(ContractPdfStatus.NotPdf, ContractPdf.Inspect("hello"u8.ToArray(), "policy.txt").Status);
        Assert.Equal(ContractPdfStatus.Empty, ContractPdf.Inspect([], "policy.pdf").Status);
        foreach (var status in Enum.GetValues<ContractPdfStatus>().Where(s => s != ContractPdfStatus.Ok))
        {
            Assert.True(EnglishTexts.ContainsKey(ContractPdf.MessageKey(status)));
            Assert.True(FrenchTexts.ContainsKey(ContractPdf.MessageKey(status)));
        }
    }

    [Fact]
    public void The_purge_and_the_export_cover_the_drafts_and_the_files()
    {
        var purge = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "Tenant_Purge.sql"));
        Assert.True(purge.IndexOf("[OwnPolicyDraft]", StringComparison.Ordinal) is > 0 and var draft
                    && draft < purge.IndexOf("DELETE FROM [tenant].[OwnPolicy] ", StringComparison.Ordinal));
        var rls = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "Security", "TenantIsolation.sql"));
        Assert.Contains("[tenant].[OwnPolicyDraft] AFTER INSERT", rls);
        var export = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "Tenant_Export.sql"));
        Assert.Contains("[FileHash], 2)) AS [FileHashHex] FROM [tenant].[AdoptedPolicy]", export);
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly Dictionary<string, string> EnglishTexts = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> FrenchTexts = Texts("SharedResource.fr.resx");

    private static ProofWords Words(string language)
    {
        var texts = language == "fr" ? FrenchTexts : EnglishTexts;
        var culture = LongDate.CultureOf(language);
        return (key, arguments) => TextFormat.Format(texts[key], arguments, culture, culture);
    }
}
