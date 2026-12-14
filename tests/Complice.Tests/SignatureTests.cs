using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Employees, signing links and signatures (AD-7), for a new test business each time.</summary>
public class SignatureTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;
    private int _adoptedPolicyId;

    /// <summary>The right answers to the harassment policy's quiz.</summary>
    private static readonly Dictionary<string, string> Passed = new() { ["alternate"] = "b", ["online"] = "a", ["reprisal"] = "c" };

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Signature Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;

        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern;
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.PaperSignature WHERE TenantId = @TenantId;
            DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private async Task<int> AddAsync(string name, bool withEmail = true) =>
        (await _employees.SaveAsync(_tenantId, null, name, withEmail ? Email(name.ToLowerInvariant()) : null, "Clerk", "fr")).EmployeeId!.Value;

    private async Task<Dictionary<int, string>> RequestAsync(params int[] employeeIds)
    {
        var tokens = employeeIds.ToDictionary(id => id, _ => LoginCodes.GenerateLinkToken());
        await _employees.RequestSignaturesAsync(_tenantId, _userId, _adoptedPolicyId,
            tokens.Select(t => new SignatureRequest(t.Key, t.Value, "Sign", "<p>link</p>", "link")));
        return tokens;
    }

    [Fact]
    public async Task Employees_are_added_changed_and_cannot_share_an_email()
    {
        var id = await AddAsync("Ana");
        Assert.Equal(SaveEmployeeStatus.Saved, (await _employees.SaveAsync(_tenantId, id, "Ana Silva", Email("ana"), null, "en")).Status);
        Assert.Equal(SaveEmployeeStatus.EmailTaken, (await _employees.SaveAsync(_tenantId, null, "Other", Email("ana"), null, "en")).Status);
        Assert.Equal(SaveEmployeeStatus.NameRequired, (await _employees.SaveAsync(_tenantId, null, " ", null, null, "en")).Status);

        var ana = Assert.Single(await _employees.ListAsync(_tenantId));
        Assert.Equal("Ana Silva", ana.FullName);
        Assert.Equal((0, 1), (ana.SignedCount, ana.PolicyCount));
    }

    [Fact]
    public async Task A_request_queues_a_sensitive_email_only_for_those_with_an_address()
    {
        var withEmail = await AddAsync("Ben");
        var withoutEmail = await AddAsync("Cleo", withEmail: false);

        var tokens = await RequestAsync(withEmail, withoutEmail);

        await using var connection = await Connections.OpenAsync();
        var queued = await connection.QueryAsync<bool>("SELECT IsSensitive FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("ben") });
        Assert.True(Assert.Single(queued));
        Assert.Null(await _employees.GetSigningPageAsync(tokens[withoutEmail]));

        var page = await _employees.GetSigningPageAsync(tokens[withEmail]);
        Assert.Equal(("ok", "Ben", "harassment_policy", "fr"), (page!.LinkStatus, page.FullName, page.TemplateCode, page.PreferredCulture));
    }

    private static async Task<int> SignedCountAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>(
            "SELECT ISNULL(SUM([Count]), 0) FROM ops.UsageDaily WHERE [Day] = rules.fn_Today() AND JurisdictionCode = 'ON' AND EventCode = 'ack.signed' AND Detail = 'harassment_policy'");
    }

    [Fact]
    public async Task Signing_records_the_proof_once_and_uses_up_the_link()
    {
        var id = await AddAsync("Dana");
        var token = (await RequestAsync(id))[id];
        var page = (await _employees.GetSigningPageAsync(token))!;

        var signedBefore = await SignedCountAsync();
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(page.TenantId, token, "Dana P.", "fr", "the text", "203.0.113.7", "Test browser", Passed));
        Assert.True(await SignedCountAsync() > signedBefore, "the signature is counted (roadmap #19)");
        Assert.Equal(SignStatus.LinkInvalid, await _employees.SignAsync(page.TenantId, token, "Dana P.", "fr", "the text", null, null));

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var proof = await connection.QuerySingleAsync<(string TypedName, string Culture, byte[] DocumentHash, string IpAddress)>(
            "SELECT TypedName, Culture, DocumentHash, IpAddress FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id });
        Assert.Equal(("Dana P.", "fr", "203.0.113.7"), (proof.TypedName, proof.Culture, proof.IpAddress));
        Assert.Equal(EmployeeData.HashDocument("the text"), proof.DocumentHash);

        Assert.NotNull((await _employees.GetSigningPageAsync(token))!.SignedUtc);
        Assert.Equal(new SignatureSummary(1, 1), await _employees.SummaryAsync(_tenantId));
    }

    [Fact]
    public async Task Signing_needs_the_quiz_right_and_keeps_the_questions_and_answers_in_the_language_read()
    {
        var id = await AddAsync("Gus");
        var token = (await RequestAsync(id))[id];

        Assert.Equal(SignStatus.QuizNotPassed, await _employees.SignAsync(_tenantId, token, "Gus", "fr", "t", null, null));
        Assert.Equal(SignStatus.QuizNotPassed, await _employees.SignAsync(_tenantId, token, "Gus", "fr", "t", null, null,
            new Dictionary<string, string>(Passed) { ["reprisal"] = "a" }));
        Assert.Null((await _employees.GetSigningPageAsync(token))!.SignedUtc);   // the link still works

        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, token, "Gus", "fr", "t", null, null, Passed));

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var quiz = await connection.QuerySingleAsync<string>("SELECT QuizJson FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id });
        var items = System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(quiz)!;
        Assert.Equal(3, items.Count);
        Assert.StartsWith("La personne", items[0]["question"]);
        Assert.Equal("Le signaler à l'autre personne nommée dans la politique", items[0]["answer"]);

        var signature = Assert.Single((await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees);
        Assert.True(signature.QuizAnswered);
    }

    [Fact]
    public async Task Each_policy_has_a_quiz_with_one_right_answer_per_question()
    {
        var quiz = new PolicyQuiz(Connections);
        foreach (var code in new[] { "ohs_policy", "violence_policy", "harassment_policy", "disconnect_policy", "monitoring_policy" })
        {
            var questions = await quiz.ForTemplateAsync("ON", code);
            Assert.InRange(questions.Count, 2, 3);
            Assert.All(questions, q => Assert.Single(q.Choices, c => c.IsCorrect));
        }
        var harassment = await quiz.ForTemplateAsync("ON", "harassment_policy");
        Assert.Empty(PolicyQuiz.Wrong(harassment, Passed));
        Assert.Equal(["alternate", "reprisal"], PolicyQuiz.Wrong(harassment, new Dictionary<string, string> { ["online"] = "a", ["reprisal"] = "b" }));
    }

    [Fact]
    public async Task A_new_request_replaces_the_old_link_and_signed_employees_are_not_asked_again()
    {
        var id = await AddAsync("Eli");
        var first = (await RequestAsync(id))[id];
        var second = (await RequestAsync(id))[id];

        Assert.Equal("expired", (await _employees.GetSigningPageAsync(first))!.LinkStatus);
        var page = (await _employees.GetSigningPageAsync(second))!;
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(page.TenantId, second, "Eli", "en", "t", null, null, Passed));

        var third = (await RequestAsync(id))[id];
        Assert.Null(await _employees.GetSigningPageAsync(third));
    }

    [Fact]
    public async Task A_link_for_a_policy_adopted_again_since_cannot_be_used()
    {
        var id = await AddAsync("Faye");
        var token = (await RequestAsync(id))[id];
        Assert.True((await _employees.GetSigningPageAsync(token))!.IsInForce);

        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, template.Fields.ToDictionary(f => f.FieldCode, f => "y"), Today);

        var page = (await _employees.GetSigningPageAsync(token))!;
        Assert.False(page.IsInForce);
        Assert.Equal(SignStatus.LinkInvalid, await _employees.SignAsync(page.TenantId, token, "Faye", "en", "old text", null, null));
    }

    [Fact]
    public async Task Adopting_again_keeps_the_signatures_of_employees_whose_wording_did_not_change()
    {
        static byte[] Hash(string text) => EmployeeData.HashDocument(text);
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        var answers = template.Fields.ToDictionary(f => f.FieldCode, f => "x");
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today,
            new ContentHashes(Hash("english v1"), Hash("french v1")))).AdoptedPolicyId!.Value;

        var anna = (await _employees.SaveAsync(_tenantId, null, "Anna", Email("anna"), "Clerk", "en")).EmployeeId!.Value;
        var bo = await AddAsync("Bo");  // reads French
        var tokens = await RequestAsync(anna, bo);
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, tokens[anna], "Anna", "en", "english v1", null, null, Passed));
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, tokens[bo], "Bo", "fr", "french v1", null, null, Passed));

        // Same wording in both languages (only the date changes): nobody signs again.
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today,
            new ContentHashes(Hash("english v1"), Hash("french v1")))).AdoptedPolicyId!.Value;
        Assert.Equal(new SignatureSummary(2, 2), await _employees.SummaryAsync(_tenantId));

        // Only the English text changes: Anna signs again, Bo keeps his signature.
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today,
            new ContentHashes(Hash("english v2"), Hash("french v1")))).AdoptedPolicyId!.Value;
        var signatures = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.ToDictionary(s => s.EmployeeId);
        Assert.Null(signatures[anna].SignedUtc);
        Assert.NotNull(signatures[bo].SignedUtc);
        Assert.Equal(new SignatureSummary(2, 1), await _employees.SummaryAsync(_tenantId));
        Assert.Equal([0, 1], (await _employees.ListAsync(_tenantId)).OrderBy(e => e.FullName).Select(e => e.SignedCount));

        var asked = await _employees.RequestSignaturesAsync(_tenantId, _userId, _adoptedPolicyId,
            [new SignatureRequest(anna, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link"),
             new SignatureRequest(bo, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")]);
        Assert.Equal(1, asked);  // only Anna

        // Adoptions saved before the wording was recorded never carry a signature over.
        await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today);
        Assert.Equal(new SignatureSummary(2, 0), await _employees.SummaryAsync(_tenantId));
    }

    [Fact]
    public async Task Archived_employees_and_other_businesses_cannot_sign()
    {
        var id = await AddAsync("Fay");
        var token = (await RequestAsync(id))[id];

        Assert.Equal(SignStatus.LinkInvalid, await _employees.SignAsync(1, token, "Fay", "en", "t", null, null));

        await _employees.SetArchivedAsync(_tenantId, id, true);
        Assert.Equal("expired", (await _employees.GetSigningPageAsync(token))!.LinkStatus);
        Assert.Equal(SignStatus.LinkInvalid, await _employees.SignAsync(_tenantId, token, "Fay", "en", "t", null, null));
        Assert.Empty(await _employees.ListAsync(_tenantId));
        Assert.Single(await _employees.ListAsync(_tenantId, includeArchived: true));
    }

    [Fact]
    public async Task Another_business_cannot_see_the_employees()
    {
        await AddAsync("Gus");

        await using var other = await Connections.OpenForTenantAsync(1);
        var rows = await other.QueryAsync("tenant.Employee_List", new { TenantId = _tenantId }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Empty(rows);
    }

    // --- QA-002: staff without an email address (a link to copy or scan, a signature on paper) ---

    private Task<SignatureActionStatus> PaperAsync(int employeeId, DateOnly? on = null, string culture = "fr", PaperSignatureFile? file = null) =>
        _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(_adoptedPolicyId, employeeId, on ?? Today, culture, file));

    [Fact]
    public async Task A_copied_link_works_for_an_employee_without_email_and_earlier_links_keep_working()
    {
        var id = await AddAsync("Marc", withEmail: false);
        var first = LoginCodes.GenerateLinkToken();
        var second = LoginCodes.GenerateLinkToken();

        var (status, expires) = await _employees.CreateSigningLinkAsync(_tenantId, _userId, _adoptedPolicyId, id, first);
        Assert.Equal(SignatureActionStatus.Done, status);
        Assert.InRange(expires!.Value, DateTime.UtcNow.AddDays(EmployeeData.LinkValidDays - 1), DateTime.UtcNow.AddDays(EmployeeData.LinkValidDays + 1));
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, _adoptedPolicyId, id, second)).Status);

        await using (var connection = await Connections.OpenAsync())
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern",
                new { Pattern = $"%-{_suffix}@test.complice.local" }));   // nothing is emailed

        // QA2-009: the page says "link created", never "request sent": nothing was sent.
        var shown = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(s => s.EmployeeId == id);
        Assert.Null(shown.LastRequestedUtc);
        Assert.NotNull(shown.LastLinkUtc);

        var page = (await _employees.GetSigningPageAsync(first))!;
        Assert.Equal(("ok", "Marc"), (page.LinkStatus, page.FullName));
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, second, "Marc", "fr", "the text", null, null, Passed));

        var signature = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single();
        Assert.NotNull(signature.SignedUtc);
        Assert.False(signature.IsOnPaper);
        Assert.Equal(SignatureActionStatus.AlreadySigned, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, _adoptedPolicyId, id, LoginCodes.GenerateLinkToken())).Status);
    }

    [Fact]
    public async Task A_paper_signature_counts_and_shows_who_recorded_it()
    {
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.AppUser SET DisplayName = N'Pat Owner' WHERE UserId = @UserId", new { UserId = _userId });
        var marc = await AddAsync("Marc", withEmail: false);
        var lea = await AddAsync("Lea");

        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(marc, file: new PaperSignatureFile("tenants/x/paper-signatures/a.pdf", "sheet.pdf", "application/pdf")));
        Assert.Equal(SignatureActionStatus.AlreadySigned, await PaperAsync(marc));

        var signatures = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.ToDictionary(s => s.EmployeeId);
        var paper = signatures[marc];
        Assert.True(paper.IsOnPaper);
        Assert.Equal(Today.ToDateTime(TimeOnly.MinValue), paper.PaperSignedOn);
        Assert.Equal("Pat Owner", paper.PaperRecordedBy);
        Assert.NotNull(paper.PaperRecordedUtc);
        // QA2-003: with no name, no one is named; the sign-in email never shows on the page or in the binder.
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.AppUser SET DisplayName = NULL WHERE UserId = @UserId", new { UserId = _userId });
        Assert.Null((await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(s => s.EmployeeId == marc).PaperRecordedBy);
        Assert.True(paper.PaperHasFile);
        Assert.False(paper.QuizAnswered);
        Assert.Equal("sheet.pdf", (await _employees.GetPaperSignatureFileAsync(_tenantId, paper.PaperSignatureId!.Value))!.FileName);
        Assert.Null(signatures[lea].SignedUtc);

        Assert.Equal(new SignatureSummary(2, 1), await _employees.SummaryAsync(_tenantId));
        Assert.Equal([0, 1], (await _employees.ListAsync(_tenantId)).OrderBy(e => e.FullName).Select(e => e.SignedCount));   // Lea, Marc

        // No signing link can be made for Marc any more.
        Assert.Equal(SignatureActionStatus.AlreadySigned, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, _adoptedPolicyId, marc, LoginCodes.GenerateLinkToken())).Status);

        // Lea was emailed a link, then signed on paper (in English): the paper record keeps the language and who recorded it.
        var leaToken = (await RequestAsync(lea))[lea];
        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(lea, culture: "en"));
        Assert.Equal(0, await _employees.RequestSignaturesAsync(_tenantId, _userId, _adoptedPolicyId,
            [new SignatureRequest(lea, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")]));   // not asked again
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            var row = await connection.QuerySingleAsync<(string Culture, int RecordedByUserId)>(
                "SELECT Culture, RecordedByUserId FROM tenant.PaperSignature WHERE EmployeeId = @Id", new { Id = lea });
            Assert.Equal(("en", _userId), row);
        }

        // She then signs with the emailed link too: the electronic signature is what shows from then on.
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, leaToken, "Lea", "fr", "the text", null, null, Passed));
        var lea2 = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(s => s.EmployeeId == lea);
        Assert.False(lea2.IsOnPaper);
        Assert.Null(lea2.PaperRecordedBy);
        Assert.NotNull(lea2.LastRequestedUtc);   // she was emailed a link: "request sent"
        Assert.Null(lea2.LastLinkUtc);
        Assert.True(lea2.QuizAnswered);

        // The business export has both paper records, with the file's key for the ZIP.
        var export = (await new Complice.Core.Account.AccountData(Connections).ExportBusinessAsync(_tenantId)).Single(t => t.Name == "paper-signatures");
        Assert.Equal(2, export.Rows.Count);
        Assert.Contains("FileKey", export.Columns);
    }

    [Fact]
    public async Task A_paper_signature_entered_by_mistake_is_removed_and_kept_as_history()
    {
        var marc = await AddAsync("Marc", withEmail: false);
        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(marc));
        var id = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single().PaperSignatureId!.Value;

        Assert.False(await new EmployeeData(Connections).RemovePaperSignatureAsync(1, _userId, id), "another business cannot remove it");
        Assert.True(await _employees.RemovePaperSignatureAsync(_tenantId, _userId, id));
        Assert.False(await _employees.RemovePaperSignatureAsync(_tenantId, _userId, id));

        Assert.Null((await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single().SignedUtc);
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(_userId, await connection.ExecuteScalarAsync<int?>("SELECT RemovedByUserId FROM tenant.PaperSignature WHERE PaperSignatureId = @id", new { id }));
        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(marc));   // recorded again, correctly
    }

    [Fact]
    public async Task A_paper_signature_needs_a_date_from_the_adoption_to_today_and_an_active_employee()
    {
        var marc = await AddAsync("Marc", withEmail: false);
        Assert.Equal(SignatureActionStatus.InvalidDate, await PaperAsync(marc, Today.AddDays(1)));
        Assert.Equal(SignatureActionStatus.InvalidDate, await PaperAsync(marc, Today.AddDays(-1)));   // adopted today

        await _employees.SetArchivedAsync(_tenantId, marc, true);
        Assert.Equal(SignatureActionStatus.EmployeeInvalid, await PaperAsync(marc));
        Assert.Equal(SignatureActionStatus.EmployeeInvalid, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, _adoptedPolicyId, marc, LoginCodes.GenerateLinkToken())).Status);
    }

    [Fact]
    public async Task A_new_wording_needs_a_new_paper_signature_in_the_language_read()
    {
        static byte[] Hash(string text) => EmployeeData.HashDocument(text);
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        var answers = template.Fields.ToDictionary(f => f.FieldCode, f => "x");
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today,
            new ContentHashes(Hash("english v1"), Hash("french v1")))).AdoptedPolicyId!.Value;
        var anna = await AddAsync("Anna", withEmail: false);
        var bo = await AddAsync("Bo", withEmail: false);
        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(anna, culture: "en"));
        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(bo, culture: "fr"));

        // Same wording: both still count.
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today,
            new ContentHashes(Hash("english v1"), Hash("french v1")))).AdoptedPolicyId!.Value;
        Assert.Equal(new SignatureSummary(2, 2), await _employees.SummaryAsync(_tenantId));
        Assert.True((await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.All(s => s.IsOnPaper));

        // The English text changes: Anna, who read it in English, signs again; Bo keeps his.
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId, answers, Today,
            new ContentHashes(Hash("english v2"), Hash("french v1")))).AdoptedPolicyId!.Value;
        var signatures = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.ToDictionary(s => s.EmployeeId);
        Assert.Null(signatures[anna].SignedUtc);
        Assert.True(signatures[bo].IsOnPaper);
        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(anna, culture: "en"));
        Assert.Equal(new SignatureSummary(2, 2), await _employees.SummaryAsync(_tenantId));
    }

    [Fact]
    public async Task Another_business_cannot_record_or_read_paper_signatures_of_this_one()
    {
        var marc = await AddAsync("Marc", withEmail: false);
        var other = new NewPaperSignature(_adoptedPolicyId, marc, Today, "fr", null);
        Assert.Equal(SignatureActionStatus.PolicyNotInForce, await _employees.RecordPaperSignatureAsync(1, _userId, other));
        Assert.Equal(SignatureActionStatus.PolicyNotInForce,
            (await _employees.CreateSigningLinkAsync(1, _userId, _adoptedPolicyId, marc, LoginCodes.GenerateLinkToken())).Status);

        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(marc, file: new PaperSignatureFile("tenants/x/paper-signatures/b.png", "b.png", "image/png")));
        var id = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single().PaperSignatureId!.Value;
        Assert.Null(await _employees.GetPaperSignatureFileAsync(1, id));

        await using var connection = await Connections.OpenForTenantAsync(1);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.PaperSignature WHERE TenantId = @TenantId", new { TenantId = _tenantId }));
    }
}
