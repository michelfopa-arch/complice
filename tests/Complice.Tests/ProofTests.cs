using System.Text;
using System.Text.RegularExpressions;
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
/// Roadmap #93, slices 1 and 2: the signature certificate the owner prints and the receipt the employee downloads.
/// The text rebuilt from the records is the text signed (or is not printed), the certificate holds what was recorded,
/// the receipt leaves out the IP address, and nobody reads another business's or another link's signatures.
/// </summary>
public class ProofTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(LongDate.EasternTime(DateTime.UtcNow));

    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly SignatureProofData _proof;
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];

    public ProofTests() => _proof = new SignatureProofData(Connections, _policies);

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

    private async Task<(int UserId, int TenantId)> BusinessAsync(string province, string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name.ToLowerInvariant()) });
        _users.Add(userId);
        var answers = province == "QC"
            ? new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no" }
            : new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
            };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, province, $"Proof Test {name} Café inc.", province == "QC" ? "fr" : "en", answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    private async Task<int> AdoptAsync(int tenantId, int userId, string province, string code)
    {
        var template = (await _policies.GetVersionAsync(province, code))!;
        var result = await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => $"Réponse « {f.FieldCode} » é"), Today);
        Assert.True(result.AdoptedPolicyId is not null, $"{province} {code} was not adopted: {result.Status}");
        return result.AdoptedPolicyId!.Value;
    }

    private async Task<(int EmployeeId, string Token)> PersonWithLinkAsync(int tenantId, int userId, string name, string culture)
    {
        var employeeId = (await _employees.SaveAsync(tenantId, null, name, Email(name.ToLowerInvariant()), "Clerk", culture)).EmployeeId!.Value;
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(tenantId, userId, null, employeeId, token)).Status);
        return (employeeId, token);
    }

    /// <summary>Signs every pending policy through the link exactly as the signing page does: the text of the policy as
    /// shown (its version or own text, the answers, the business's name, the adoption date, in the language read).</summary>
    private async Task<int> SignAllAsync(string token, string name, string culture, bool? employerSignedIn = null, SignatureReceiptEmail? receipt = null)
    {
        var quiz = new PolicyQuiz(Connections);
        var signed = 0;
        while ((await _employees.GetSigningBundleAsync(token))! is { Pending.Count: > 0 } bundle)
        {
            var policy = bundle.Pending[0];
            var version = policy.OwnPolicyId is { } ownPolicyId
                ? OwnPolicies.AsVersion(ownPolicyId, null, policy.TitleEn, policy.TitleFr, policy.BodyEn, policy.BodyFr, policy.AdoptedOn)
                : (await _policies.GetVersionAsync(bundle.JurisdictionCode, policy.TemplateCode, policy.TemplateVersionId))!;
            var text = TemplateRenderer.ToPlainText(ProofText.Render(version, policy.Values, bundle.LegalName, policy.AdoptedOn, culture));
            var questions = await quiz.ForTemplateAsync(bundle.JurisdictionCode, policy.TemplateCode);
            var status = await _employees.SignAsync(bundle.TenantId, token, name, culture, text, "203.0.113.7", "Test browser",
                questions.Count == 0 ? null : questions.ToDictionary(q => q.QuestionCode, q => q.Choices.Single(c => c.IsCorrect).ChoiceCode),
                policy.AdoptedPolicyId, EmployeeData.HashDocument(text), employerSignedIn: employerSignedIn, receipt: receipt);
            Assert.Equal(SignStatus.Signed, status);
            signed++;
        }
        return signed;
    }

    [Fact]
    public async Task Each_signature_queues_the_persons_receipt_email_and_nobody_without_an_address_gets_one()
    {
        // Roadmap #93, slice 3: the receipt email is queued with the signature, to the address on file; the receipt PDF
        // is attached when it is sent, named by the signature ("proof-receipt/{tenant}/{signature}"), never stored.
        var (userId, tenantId) = await BusinessAsync("QC", "Receipt");
        await AdoptAsync(tenantId, userId, "QC", "harassment_policy");
        var (employeeId, token) = await PersonWithLinkAsync(tenantId, userId, "Rita", "fr");
        var receipt = new SignatureReceiptEmail("Votre copie", "<p>Reçu</p>", "Reçu", "Proof Test via Complice", "recu-signature.pdf");
        Assert.Equal(1, await SignAllAsync(token, "Rita", "fr", receipt: receipt));

        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        var acknowledgmentId = await connection.QuerySingleAsync<int>(
            "SELECT AcknowledgmentId FROM tenant.Acknowledgment WHERE TenantId = @TenantId AND EmployeeId = @EmployeeId", new { TenantId = tenantId, EmployeeId = employeeId });
        var queued = (await connection.QueryAsync<(string Subject, string FromName, string Key, string Name, string Type, string Province)>("""
            SELECT Subject, FromName, AttachmentFileKey, AttachmentName, AttachmentContentType, JurisdictionCode
            FROM ops.EmailOutbox WHERE ToAddress = @To
            """, new { To = Email("rita") })).ToList();
        var email = Assert.Single(queued);
        Assert.Equal(("Votre copie", "Proof Test via Complice", $"proof-receipt/{tenantId}/{acknowledgmentId}", "recu-signature.pdf", "application/pdf", "QC"), email);

        // Someone without an email address signs on the owner's phone: nothing is queued for them.
        var noEmail = (await _employees.SaveAsync(tenantId, null, "Sans Courriel", null, "Clerk", "fr")).EmployeeId!.Value;
        var link = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(tenantId, userId, null, noEmail, link)).Status);
        var before = await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE AttachmentFileKey LIKE @Key", new { Key = $"proof-receipt/{tenantId}/%" });
        Assert.Equal(1, await SignAllAsync(link, "Sans Courriel", "fr", receipt: receipt));
        Assert.Equal(before, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE AttachmentFileKey LIKE @Key", new { Key = $"proof-receipt/{tenantId}/%" }));
    }

    [Theory]
    [InlineData("ON")]
    [InlineData("QC")]
    public async Task The_text_rebuilt_from_the_records_hashes_to_the_fingerprint_for_every_template_in_both_languages(string province)
    {
        var (userId, tenantId) = await BusinessAsync(province, $"Hash{province}");
        await using (var connection = await Connections.OpenAsync())
        {
            var codes = await connection.QueryAsync<string>(
                "SELECT TemplateCode FROM rules.Template WHERE JurisdictionCode = @Province ORDER BY SortOrder", new { Province = province });
            foreach (var code in codes)
                if (await _policies.GetVersionAsync(province, code) is not null)
                    await AdoptAsync(tenantId, userId, province, code);
        }
        // A policy the business wrote itself, in one language only (French in Québec): the other language shows the same text.
        var own = province == "QC"
            ? new OwnPolicyInput(null, "Tenue", null, "## Souliers\nSouliers fermés « toujours ».\n- En cuisine", null, Today)
            : new OwnPolicyInput("Dress code", null, "## Shoes\nClosed shoes « always ».\n- In the kitchen", null, null, Today);
        Assert.Equal(OwnPolicySaveStatus.Saved, (await _policies.SaveOwnAsync(tenantId, userId, null, own)).Status);

        foreach (var culture in new[] { "en", "fr" })
        {
            var (_, token) = await PersonWithLinkAsync(tenantId, userId, $"Signer{culture}", culture);
            var count = await SignAllAsync(token, $"Signer {culture}", culture);
            Assert.True(count >= 3, $"only {count} policies were signed in {province}");

            var receipt = await _proof.ForLinkAsync(token);
            Assert.Equal(count, receipt!.Count);
            foreach (var signature in receipt)
            {
                Assert.True(signature.TextMatches, $"{province} {signature.Record.TemplateCode} {culture}: the text rebuilt does not hash to DocumentHash");
                Assert.Equal(signature.Record.DocumentHash, ProofText.Hash(Encoding.UTF8.GetString(ProofText.FileBytes(signature.Text))));
                Assert.Equal(culture, signature.Record.Culture);
                var alone = await _proof.GetAsync(tenantId, signature.Record.AcknowledgmentId, null);
                Assert.True(alone!.TextMatches);
                // The journal entry that recorded it (slice 4) is printed on the certificate and the receipt.
                Assert.NotNull(signature.Journal);
                Assert.Contains($"Entry {signature.Journal!.Seq} · fingerprint {ProofText.Hex(signature.Journal.EntryHash)}",
                    Facts(ProofDocument.Build([signature], ProofMode.Receipt, Words("en"), "en", DateTime.UtcNow)));
            }
        }
    }

    [Fact]
    public async Task Another_business_cannot_read_a_signature_and_a_receipt_holds_only_its_own_links_signatures()
    {
        var (userA, tenantA) = await BusinessAsync("ON", "Alpha");
        var (_, tenantB) = await BusinessAsync("ON", "Beta");
        await AdoptAsync(tenantA, userA, "ON", "harassment_policy");
        var (anaId, anaToken) = await PersonWithLinkAsync(tenantA, userA, "Ana", "en");
        var (_, benToken) = await PersonWithLinkAsync(tenantA, userA, "Ben", "fr");
        await SignAllAsync(anaToken, "Ana Silva", "en");

        // The policy page and the person's page link each signed line to its certificate.
        var (_, rows) = await _employees.SignaturesForPolicyAsync(tenantA, "harassment_policy");
        var ackId = rows.Single(r => r.EmployeeId == anaId).AcknowledgmentId;
        Assert.NotNull(ackId);
        Assert.Null(rows.Single(r => r.EmployeeId != anaId).AcknowledgmentId);

        Assert.NotNull(await _proof.GetAsync(tenantA, ackId, null));
        Assert.Null(await _proof.GetAsync(tenantB, ackId, null));   // the page answers 404
        Assert.Null(await _proof.GetAsync(tenantA, null, null));

        // Ben's link signed nothing: his receipt is empty, never Ana's signature.
        Assert.Empty((await _proof.ForLinkAsync(benToken))!);
        Assert.Single((await _proof.ForLinkAsync(anaToken))!);
        Assert.Null(await _proof.ForLinkAsync(LoginCodes.GenerateLinkToken()));

        // A link shown on the owner's screen, signed in a browser where the employer's account was open: said as such,
        // never whose device it was.
        var (_, cleoToken) = await PersonWithLinkAsync(tenantA, userA, "Cleo", "en");
        await SignAllAsync(cleoToken, "Cleo", "en", employerSignedIn: true);
        var cleo = Assert.Single((await _proof.ForLinkAsync(cleoToken))!);
        Assert.True(cleo.Record.EmployerSignedIn);
        var cleoFacts = Facts(ProofDocument.Build([cleo], ProofMode.Certificate, Words("en"), "en", DateTime.UtcNow));
        Assert.Contains("The employer's Complice account was open in the browser used to sign. Complice does not know whose device it was.", cleoFacts);
        Assert.Contains($"Entry {cleo.Journal!.Seq} · fingerprint", cleoFacts);

        // Past its date, the link no longer gives the receipt.
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.SigningToken SET ExpiresUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TokenHash = @Hash",
                new { Hash = LoginCodes.HashLinkToken(anaToken) });
        Assert.Null(await _proof.ForLinkAsync(anaToken));
    }

    [Fact]
    public async Task A_paper_record_prints_the_text_of_its_version_and_a_removed_record_prints_nothing()
    {
        var (userId, tenantId) = await BusinessAsync("ON", "Paper");
        var policyId = await AdoptAsync(tenantId, userId, "ON", "harassment_policy");
        var employeeId = (await _employees.SaveAsync(tenantId, null, "Lina Roy", null, "Cook", "fr")).EmployeeId!.Value;
        Assert.Equal(SignatureActionStatus.Done, await _employees.RecordPaperSignatureAsync(tenantId, userId,
            new NewPaperSignature(policyId, employeeId, Today, "fr", null)));

        var (_, rows) = await _employees.SignaturesForPolicyAsync(tenantId, "harassment_policy");
        var paperId = rows.Single(r => r.EmployeeId == employeeId).PaperSignatureId;
        var paper = await _proof.GetAsync(tenantId, null, paperId);
        Assert.True(paper!.Record.IsOnPaper);
        Assert.True(paper.TextMatches);
        Assert.Equal(paper.TextHash, paper.Fingerprint);
        Assert.Equal("fr", paper.Record.Culture);
        Assert.Contains("Proof Test Paper Café inc.", paper.Text);

        var content = ProofDocument.Build([paper], ProofMode.Certificate, Words("fr"), "fr", DateTime.UtcNow);
        var facts = Facts(content);
        Assert.Contains("Sur papier", facts);
        Assert.Contains("non téléversée", facts);
        Assert.DoesNotContain("Adresse IP", facts);
        Assert.NotNull(content.Sections[0].AnnexText);

        Assert.NotNull(paper.Journal);   // the paper.recorded entry

        // A scan with its fingerprint kept at upload: the certificate prints that one, and says so.
        var scanHash = ProofText.Hash("scan bytes");
        var otherId = (await _employees.SaveAsync(tenantId, null, "Noah Roy", null, "Cook", "en")).EmployeeId!.Value;
        Assert.Equal(SignatureActionStatus.Done, await _employees.RecordPaperSignatureAsync(tenantId, userId,
            new NewPaperSignature(policyId, otherId, Today, "en", new PaperSignatureFile("t/paper/x.png", "sheet.png", "image/png", scanHash))));
        var (_, after) = await _employees.SignaturesForPolicyAsync(tenantId, "harassment_policy");
        var scanned = await _proof.GetAsync(tenantId, null, after.Single(r => r.EmployeeId == otherId).PaperSignatureId);
        Assert.Contains($"uploaded: sheet.png · SHA-256 of the file computed at upload: {ProofText.Hex(scanHash)}",
            Facts(ProofDocument.Build([scanned!], ProofMode.Certificate, Words("en"), "en", DateTime.UtcNow)));
        // Without a kept fingerprint, the file as stored today, and the certificate says which.
        var old = scanned! with { Record = scanned.Record with { PaperFileHash = null }, ScanSha256Today = "abc" };
        Assert.Contains("SHA-256 of the file as stored today: abc (no fingerprint was kept",
            Facts(ProofDocument.Build([old], ProofMode.Certificate, Words("en"), "en", DateTime.UtcNow)));

        Assert.True(await _employees.RemovePaperSignatureAsync(tenantId, userId, paperId!.Value));
        Assert.Null(await _proof.GetAsync(tenantId, null, paperId));
    }

    private static SignatureRecord Record(string text, byte[]? hash = null) => new()
    {
        AcknowledgmentId = 41, EmployeeId = 7, EmployeeName = "Dana Tremblay", EmployeeEmail = "dana@example.com",
        LegalName = "Bistro Lumière inc.", JurisdictionCode = "ON", AdoptedPolicyId = 3, TemplateCode = "harassment_policy",
        TemplateVersionId = 9, VersionLabel = "2026.1", AdoptedOn = new DateTime(2026, 12, 1), TitleEn = "Workplace harassment policy",
        TitleFr = "Politique sur le harcèlement au travail", SignedUtc = new DateTime(2026, 12, 15, 13, 44, 2, DateTimeKind.Utc), Culture = "fr",
        TypedName = "Dana T.", DocumentHash = hash ?? ProofText.Hash(text), IpAddress = "203.0.113.7", UserAgent = "Mozilla/5.0 (iPhone) Test",
        QuizJson = """[{"question":"Qui contacter?","answer":"La personne désignée"}]""",
        SigningTokenId = 5, LinkChannel = "email", LinkSentTo = "dana@example.com", LinkCreatedUtc = new DateTime(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc),
    };

    private const string Signed = "Politique sur le harcèlement\nBistro Lumière inc. s'engage.\n- Signaler à Ana\n";

    [Theory]   // NH-05: "typed" only when typed in an empty box; signatures made while the box was prefilled say "confirmed".
    [InlineData("typed", "en", "Name typed to sign")]
    [InlineData("kept", "en", "Name typed on the first policy and kept")]
    [InlineData(null, "en", "Name confirmed to sign")]
    [InlineData("typed", "fr", "Nom saisi pour signer")]
    [InlineData("kept", "fr", "Nom saisi à la première politique et conservé")]
    [InlineData(null, "fr", "Nom confirmé pour signer")]
    public void The_certificate_says_how_the_name_was_entered(string? entry, string language, string label)
    {
        var record = Record(Signed) with { NameEntry = entry };
        var facts = Facts(ProofDocument.Build([new ProofSignature(record, Signed)], ProofMode.Certificate, Words(language), language, DateTime.UtcNow));
        Assert.Contains(label, facts);
        foreach (var other in new[] { "Name typed to sign", "Name typed on the first policy and kept", "Name confirmed to sign",
                     "Nom saisi pour signer", "Nom saisi à la première politique et conservé", "Nom confirmé pour signer" }.Where(o => o != label))
            Assert.DoesNotContain(other, facts);
    }

    [Fact]
    public void The_certificate_holds_the_fingerprint_the_masked_address_the_IP_and_the_exact_text()
    {
        var signature = new ProofSignature(Record(Signed), Signed);
        var content = ProofDocument.Build([signature], ProofMode.Certificate, Words("en"), "en", DateTime.UtcNow);
        var facts = Facts(content);

        Assert.Contains(ProofText.Hex(ProofText.Hash(Signed)), facts);
        Assert.Matches("^[0-9a-f]{64}$", ProofText.Hex(signature.Fingerprint));
        Assert.Contains("through the link emailed to d…@example.com on December 14, 2026", facts);
        Assert.DoesNotContain("dana@example.com", facts);
        Assert.Contains("203.0.113.7", facts);
        Assert.Contains("Mozilla/5.0 (iPhone) Test", facts);
        Assert.Contains("December 15, 2026, 08:44 (Eastern time) · 2026-12-15 13:44:02 UTC", facts);
        Assert.Contains("Dana T.", facts);
        Assert.Contains("Template “Workplace harassment policy”, version 2026.1", facts);   // NH-15: the title, not the code
        Assert.Contains($"signed-text-{ProofText.Hex(ProofText.Hash(Signed))[..8]}.txt", facts);
        Assert.Equal(("Qui contacter?", "La personne désignée"), Assert.Single(content.Sections[0].Quiz));
        Assert.Equal(Signed, content.Sections[0].AnnexText);

        var pdf = ProofDocument.Generate(content);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.Equal(2, PageCount(pdf));   // the facts, then the annex
    }

    [Fact]
    public void The_receipt_shows_the_persons_own_address_and_no_IP_address_or_browser()
    {
        var content = ProofDocument.Build([new ProofSignature(Record(Signed), Signed)], ProofMode.Receipt, Words("fr"), "fr", DateTime.UtcNow);
        var facts = Facts(content);

        Assert.Contains("au moyen du lien envoyé par courriel à dana@example.com le 14 décembre 2026", facts);
        Assert.DoesNotContain("203.0.113.7", facts);
        Assert.DoesNotContain("Mozilla", facts);
        Assert.DoesNotContain("Adresse IP", facts);
        Assert.Contains(ProofText.Hex(ProofText.Hash(Signed)), facts);
        Assert.Equal("Reçu de signature", content.Title);
        Assert.Equal(Signed, content.Sections[0].AnnexText);
        Assert.Equal(2, PageCount(ProofDocument.Generate(content)));
    }

    [Fact]
    public void A_text_that_does_not_hash_to_the_fingerprint_is_never_printed()
    {
        var signature = new ProofSignature(Record(Signed, ProofText.Hash("The text as it was signed.\n")), Signed);
        Assert.False(signature.TextMatches);

        var content = ProofDocument.Build([signature], ProofMode.Certificate, Words("en"), "en", DateTime.UtcNow);
        var section = Assert.Single(content.Sections);
        Assert.Null(section.AnnexText);
        Assert.StartsWith("The text rebuilt today does not give the fingerprint", section.AnnexNote);
        // The fingerprint printed is the one recorded, not the rebuilt text's.
        Assert.Contains(ProofText.Hex(ProofText.Hash("The text as it was signed.\n")), Facts(content));
        Assert.DoesNotContain(ProofText.Hex(ProofText.Hash(Signed)), Facts(content));
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(ProofDocument.Generate(content), 0, 5));
    }

    [Fact]
    public void A_link_shown_on_screen_says_the_device_is_not_recorded_and_the_text_file_has_no_byte_order_mark()
    {
        var shown = new ProofSignature(Record(Signed) with { LinkChannel = "shown", LinkSentTo = null, LinkCreatedBy = "Ana" }, Signed);
        var facts = Facts(ProofDocument.Build([shown], ProofMode.Certificate, Words("en"), "en", DateTime.UtcNow));
        Assert.Contains("through a link shown by Ana (QR code or text message)", facts);
        Assert.Contains("Complice does not record which device was used to sign.", facts);   // before the journal
        var notOpen = shown with { Record = shown.Record with { EmployerSignedIn = false } };
        Assert.Contains("The employer's Complice account was not open in the browser used to sign. Complice does not know whose device it was.",
            Facts(ProofDocument.Build([notOpen], ProofMode.Receipt, Words("en"), "en", DateTime.UtcNow)));

        var bytes = ProofText.FileBytes("é\n");
        Assert.Equal([0xC3, 0xA9, 0x0A], bytes);
        Assert.Equal(ProofText.Hash("é\n"), System.Security.Cryptography.SHA256.HashData(bytes));
    }

    /// <summary>Facts, not promises: no word about courts, validity or compliance on the certificate or the receipt.</summary>
    [Fact]
    public void The_proof_wording_states_facts_and_french_spacing_is_right()
    {
        foreach (var (texts, language) in new[] { (English, "en"), (French, "fr") })
        {
            var keys = texts.Keys.Where(k => k.StartsWith("Proof", StringComparison.Ordinal) || k.StartsWith("SignReceipt", StringComparison.Ordinal)).ToList();
            Assert.True(keys.Count >= 40, $"{language}: {keys.Count} proof texts");
            foreach (var key in keys)
            {
                var value = texts[key];
                Assert.DoesNotMatch(new Regex(@"\b(court|tribunal|legally|juridiquement|valid|valide|compliant|conforme|guarantee|garanti)", RegexOptions.IgnoreCase), value);
                if (language == "fr")
                {
                    Assert.DoesNotMatch(@"[^ ]:(\s|$)", value);   // a non-breaking space before ":"
                    Assert.DoesNotContain("employé", value);
                }
            }
        }
    }

    /// <summary>The pages: certificate and text on each signed line, the receipt on the person's page and the signing page.</summary>
    [Fact]
    public void The_pages_offer_the_certificate_the_text_and_the_receipt()
    {
        var person = Web("Pages", "App", "Employee.cshtml");
        foreach (var handler in new[] { "Certificate", "SignedText", "Receipt" })
            Assert.Contains($"asp-page-handler=\"{handler}\"", person);
        Assert.Contains("data-receipt-hint", person);
        var policy = Web("Pages", "App", "PolicyDocument.cshtml");
        Assert.Contains("asp-page-handler=\"Certificate\"", policy);
        Assert.Contains("asp-page-handler=\"SignedText\"", policy);

        var sign = Web("Pages", "Sign.cshtml.cs");
        Assert.Contains("proof.ForLinkAsync(Token", sign);
        Assert.Contains("ProofMode.Receipt", sign);
        Assert.DoesNotContain("ProofMode.Certificate", sign);
        Assert.Contains("data-receipt-download", Web("Pages", "Sign.cshtml"));

        // Paper: the owner is told to give the person a copy of the signed sheet.
        Assert.Contains("PaperGiveCopy", Web("Pages", "App", "PolicyDocument.cshtml.cs"));
        Assert.Contains("PaperGiveCopy", Web("Pages", "App", "Signatures.cshtml.cs"));
        // Another business's signature, or another person's on the person's page: 404.
        Assert.Contains("return page.NotFound();", Web("Signing", "ProofFiles.cs"));
    }

    private static string Facts(ProofContent content) =>
        string.Join("\n", content.Sections.SelectMany(s => s.Facts).Select(f => $"{f.Label}: {f.Value}"));

    private static int PageCount(byte[] pdf) =>
        Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page(?![s\w])").Count;

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly Dictionary<string, string> English = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> French = Texts("SharedResource.fr.resx");

    /// <summary>The app's texts as the localizer gives them.</summary>
    private static ProofWords Words(string language)
    {
        var texts = language == "fr" ? French : English;
        var culture = LongDate.CultureOf(language);
        return (key, arguments) => TextFormat.Format(texts[key], arguments, culture, culture);
    }
}
