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
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.PaperSignature WHERE TenantId = @TenantId;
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

    private async Task<int> AddAsync(string name, bool withEmail = true) =>
        (await _employees.SaveAsync(_tenantId, null, name, withEmail ? Email(name.ToLowerInvariant()) : null, "Clerk", "fr")).EmployeeId!.Value;

    /// <summary>Signs the harassment policy (or <paramref name="policyId"/>) through a per-person link.</summary>
    private Task<SignStatus> SignAsync(string token, string name, string culture, string text, IReadOnlyDictionary<string, string>? quiz = null,
        int? policyId = null, string? ip = null, string? userAgent = null, byte[]? shownHash = null, int? tenantId = null) =>
        _employees.SignAsync(tenantId ?? _tenantId, token, name, culture, text, ip, userAgent, quiz, policyId ?? _adoptedPolicyId, shownHash);

    /// <summary>A one-policy link as they were made before roadmap #87, still valid for 30 days after the change.</summary>
    private async Task<string> OldLinkAsync(int employeeId, int? policyId = null, int days = 30)
    {
        var token = LoginCodes.GenerateLinkToken();
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            INSERT INTO auth.SigningToken (TokenHash, TenantId, EmployeeId, AdoptedPolicyId, ExpiresUtc, CreatedByUserId)
            VALUES (@Hash, @TenantId, @EmployeeId, @PolicyId, DATEADD(DAY, @Days, SYSUTCDATETIME()), @UserId)
            """, new { Hash = LoginCodes.HashLinkToken(token), TenantId = _tenantId, EmployeeId = employeeId, PolicyId = policyId ?? _adoptedPolicyId, Days = days, UserId = _userId });
        return token;
    }

    /// <summary>Adopts an Ontario template with an answer in every field, and the right answers to its quiz.</summary>
    private async Task<(int AdoptedPolicyId, Dictionary<string, string> Quiz)> AdoptAsync(string code, string answer = "x")
    {
        var template = (await _policies.GetVersionAsync("ON", code))!;
        var id = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => answer), Today)).AdoptedPolicyId!.Value;
        var questions = await new PolicyQuiz(Connections).ForTemplateAsync("ON", code);
        return (id, questions.ToDictionary(q => q.QuestionCode, q => q.Choices.Single(c => c.IsCorrect).ChoiceCode));
    }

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
        Assert.Null(await _employees.GetSigningBundleAsync(tokens[withoutEmail]));

        var page = await _employees.GetSigningBundleAsync(tokens[withEmail]);
        Assert.Equal(("ok", "Ben", "harassment_policy", "fr"), (page!.LinkStatus, page.FullName, Assert.Single(page.Pending).TemplateCode, page.PreferredCulture));
        Assert.True(page.IsPerPerson);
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
        var signedBefore = await SignedCountAsync();
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Dana P.", "fr", "the text", Passed, ip: "203.0.113.7", userAgent: "Test browser"));
        Assert.True(await SignedCountAsync() > signedBefore, "the signature is counted (roadmap #19)");
        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(token, "Dana P.", "fr", "the text"));

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var proof = await connection.QuerySingleAsync<(string TypedName, string Culture, byte[] DocumentHash, string IpAddress, string UserAgent, int? SigningTokenId)>(
            "SELECT TypedName, Culture, DocumentHash, IpAddress, UserAgent, SigningTokenId FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id });
        Assert.Equal(("Dana P.", "fr", "203.0.113.7", "Test browser"), (proof.TypedName, proof.Culture, proof.IpAddress, proof.UserAgent));
        Assert.Equal(EmployeeData.HashDocument("the text"), proof.DocumentHash);
        Assert.NotNull(proof.SigningTokenId);

        var after = (await _employees.GetSigningBundleAsync(token))!;
        Assert.Equal("used", after.LinkStatus);
        Assert.NotNull(Assert.Single(after.SignedThroughLink).SignedUtc);
        Assert.Equal(new SignatureSummary(1, 1), await _employees.SummaryAsync(_tenantId));
    }

    [Fact]
    public async Task Signing_needs_the_quiz_right_and_keeps_the_questions_and_answers_in_the_language_read()
    {
        var id = await AddAsync("Gus");
        var token = (await RequestAsync(id))[id];

        Assert.Equal(SignStatus.QuizNotPassed, await SignAsync(token, "Gus", "fr", "t"));
        Assert.Equal(SignStatus.QuizNotPassed, await SignAsync(token, "Gus", "fr", "t", new Dictionary<string, string>(Passed) { ["reprisal"] = "a" }));
        Assert.Equal("ok", (await _employees.GetSigningBundleAsync(token))!.LinkStatus);   // the link still works

        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Gus", "fr", "t", Passed));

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

        Assert.Equal("expired", (await _employees.GetSigningBundleAsync(first))!.LinkStatus);
        Assert.Equal(SignStatus.Signed, await SignAsync(second, "Eli", "en", "t", Passed));

        var third = (await RequestAsync(id))[id];
        Assert.Null(await _employees.GetSigningBundleAsync(third));
    }

    [Fact]
    public async Task A_policy_adopted_again_since_the_link_was_sent_is_signed_in_its_new_version()
    {
        var id = await AddAsync("Faye");
        var token = (await RequestAsync(id))[id];
        var old = await OldLinkAsync(id);
        var first = _adoptedPolicyId;
        Assert.Equal(first, Assert.Single((await _employees.GetSigningBundleAsync(token))!.Pending).AdoptedPolicyId);

        var (again, _) = await AdoptAsync("harassment_policy", "y");

        // The per-person link covers what is pending now: the new adoption, never the replaced one.
        Assert.Equal(again, Assert.Single((await _employees.GetSigningBundleAsync(token))!.Pending).AdoptedPolicyId);
        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(token, "Faye", "en", "old text", Passed, first));

        // A one-policy link made before #87 for the replaced text cannot be used, and offers the rest.
        var oldPage = (await _employees.GetSigningBundleAsync(old))!;
        Assert.Equal((false, false), (oldPage.IsPerPerson, oldPage.LinkPolicy!.IsInForce));
        Assert.Equal(SignStatus.LinkInvalid, await _employees.SignAsync(_tenantId, old, "Faye", "en", "old text", null, null, Passed));

        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Faye", "en", "new text", Passed, again));
    }

    [Fact]
    public async Task One_link_signs_three_policies_in_turn_each_with_its_own_proof()
    {
        var (ohs, ohsQuiz) = await AdoptAsync("ohs_policy");
        var (violence, violenceQuiz) = await AdoptAsync("violence_policy");
        var id = await AddAsync("Dana");
        var token = (await RequestAsync(id))[id];
        await using (var outbox = await Connections.OpenAsync())
            Assert.Equal(1, await outbox.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("dana") }));

        var bundle = (await _employees.GetSigningBundleAsync(token))!;
        Assert.Equal(["ohs_policy", "violence_policy", "harassment_policy"], bundle.Pending.Select(p => p.TemplateCode));   // template order
        Assert.Equal("Dana", bundle.FullName);
        Assert.Null(bundle.LastTypedName);

        var doneBefore = await LinkDoneCountAsync();
        var steps = new (int Policy, Dictionary<string, string> Quiz, string Text)[]
            { (ohs, ohsQuiz, "ohs text"), (violence, violenceQuiz, "violence text"), (_adoptedPolicyId, Passed, "harassment text") };
        foreach (var (policy, quiz, text) in steps)
        {
            Assert.Equal("ok", (await _employees.GetSigningBundleAsync(token))!.LinkStatus);   // used up only at the end
            Assert.Equal(SignStatus.Signed, await SignAsync(token, "Dana Côté", "fr", text, quiz, policy, "203.0.113.9", "Phone", EmployeeData.HashDocument(text)));
            Assert.Equal("Dana Côté", (await _employees.GetSigningBundleAsync(token))!.LastTypedName);   // the next form starts with it
        }

        var after = (await _employees.GetSigningBundleAsync(token))!;
        Assert.Equal("used", after.LinkStatus);
        Assert.Equal(3, after.SignedThroughLink.Count);
        Assert.Empty(after.Pending);
        Assert.Equal(doneBefore + 1, await LinkDoneCountAsync());

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var rows = (await connection.QueryAsync<(int AdoptedPolicyId, byte[] DocumentHash, string TypedName, string Culture, string IpAddress, string UserAgent, string QuizJson, int SigningTokenId, DateTime SignedUtc)>(
            "SELECT AdoptedPolicyId, DocumentHash, TypedName, Culture, IpAddress, UserAgent, QuizJson, SigningTokenId, SignedUtc FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id })).ToList();
        Assert.Equal(3, rows.Count);
        Assert.Equal(3, rows.Select(r => Convert.ToHexString(r.DocumentHash)).Distinct().Count());
        Assert.Single(rows.Select(r => r.SigningTokenId).Distinct());
        Assert.All(rows, r => Assert.Equal(("Dana Côté", "fr", "203.0.113.9", "Phone"), (r.TypedName, r.Culture, r.IpAddress, r.UserAgent)));
        Assert.All(rows, r => Assert.NotNull(r.QuizJson));
        Assert.Equal(new SignatureSummary(3, 3), await _employees.SummaryAsync(_tenantId));

        // How the link reached her: emailed, to her address, recorded with each signature.
        var link = await connection.QuerySingleAsync<(string Channel, string SentTo)>(
            "SELECT Channel, SentTo FROM auth.SigningToken WHERE SigningTokenId = @Id", new { Id = rows[0].SigningTokenId });
        Assert.Equal(("email", Email("dana")), link);
        var signature = (await _employees.SignaturesForPolicyAsync(_tenantId, "ohs_policy")).Employees.Single();
        Assert.Equal(("email", Email("dana")), (signature.LinkChannel, signature.LinkSentTo));
        Assert.NotNull(signature.LinkCreatedUtc);
    }

    private static async Task<int> LinkDoneCountAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>(
            "SELECT ISNULL(SUM([Count]), 0) FROM ops.UsageDaily WHERE [Day] = rules.fn_Today() AND JurisdictionCode = 'ON' AND EventCode = 'sign.link_done' AND Detail = '3'");
    }

    [Fact]
    public async Task A_policy_signed_on_paper_meanwhile_leaves_the_rest_and_then_nothing_to_sign()
    {
        var (ohs, ohsQuiz) = await AdoptAsync("ohs_policy");
        var id = await AddAsync("Lou");
        var token = (await RequestAsync(id))[id];

        Assert.Equal(SignatureActionStatus.Done, await PaperAsync(id));   // the harassment policy, on paper
        Assert.Equal(ohs, Assert.Single((await _employees.GetSigningBundleAsync(token))!.Pending).AdoptedPolicyId);
        Assert.Equal(SignStatus.AlreadySigned, await SignAsync(token, "Lou", "fr", "t", Passed));   // nothing inserted

        await _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(ohs, id, Today, "fr", null));
        var bundle = (await _employees.GetSigningBundleAsync(token))!;
        Assert.Equal("ok", bundle.LinkStatus);   // "Nothing left to sign"
        Assert.Empty(bundle.Pending);
        Assert.Empty(bundle.SignedThroughLink);
        Assert.Equal(SignStatus.AlreadySigned, await SignAsync(token, "Lou", "fr", "t", ohsQuiz, ohs));

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id }));
    }

    [Fact]
    public async Task A_text_that_changed_while_reading_is_not_signed()
    {
        var id = await AddAsync("Max");
        var token = (await RequestAsync(id))[id];

        Assert.Equal(SignStatus.TextChanged, await SignAsync(token, "Max", "fr", "the text now", Passed, shownHash: EmployeeData.HashDocument("the text shown")));
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id }));
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Max", "fr", "the text now", Passed, shownHash: EmployeeData.HashDocument("the text now")));
    }

    [Fact]
    public async Task A_policy_adopted_after_sending_shows_up_in_the_same_link()
    {
        var id = await AddAsync("Noa");
        var token = (await RequestAsync(id))[id];
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Noa", "fr", "t", Passed));
        Assert.Equal("used", (await _employees.GetSigningBundleAsync(token))!.LinkStatus);

        var other = await AddAsync("Ola");
        var otherToken = (await RequestAsync(other))[other];
        var (ohs, ohsQuiz) = await AdoptAsync("ohs_policy");
        var bundle = (await _employees.GetSigningBundleAsync(otherToken))!;
        Assert.Equal([_adoptedPolicyId, ohs], bundle.Pending.Select(p => p.AdoptedPolicyId).Order());
        Assert.Equal(SignStatus.Signed, await SignAsync(otherToken, "Ola", "fr", "t", ohsQuiz, ohs));
        Assert.Equal("ok", (await _employees.GetSigningBundleAsync(otherToken))!.LinkStatus);
    }

    [Fact]
    public async Task The_same_policy_posted_twice_is_signed_once()
    {
        await AdoptAsync("ohs_policy");
        var id = await AddAsync("Pia");
        var token = (await RequestAsync(id))[id];

        var results = await Task.WhenAll(SignAsync(token, "Pia", "fr", "t", Passed), SignAsync(token, "Pia", "fr", "t", Passed));
        Assert.Contains(SignStatus.Signed, results);
        Assert.Contains(SignStatus.AlreadySigned, results);
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Acknowledgment WHERE EmployeeId = @Id", new { Id = id }));
    }

    [Fact]
    public async Task A_link_cannot_sign_another_persons_or_another_business_policy()
    {
        var (ohs, ohsQuiz) = await AdoptAsync("ohs_policy");
        var rae = await AddAsync("Rae");
        var sol = await AddAsync("Sol");
        var token = (await RequestAsync(rae))[rae];
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Rae", "fr", "t", ohsQuiz, ohs));

        // Sol has the harassment policy pending, but a changed form posting it through Rae's link signs Rae's, never Sol's.
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Sol", "fr", "t", Passed));
        Assert.Null((await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(e => e.EmployeeId == sol).SignedUtc);

        // A policy of another business, through a fresh link for Sol.
        var solToken = (await RequestAsync(sol))[sol];
        var otherPolicy = await AnotherBusinessPolicyAsync();
        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(solToken, "Sol", "fr", "t", Passed, otherPolicy));
        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(solToken, "Sol", "fr", "t", Passed, tenantId: 1));
        // A request with an employee of this business, made by another business, queues nothing.
        Assert.Equal(0, await _employees.RequestSignaturesAsync(1, _userId, null,
            [new SignatureRequest(sol, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link")]));

        // On another business's connection, the page's procedure and the pending list return nothing of this one.
        await using var other = await Connections.OpenForTenantAsync(1);
        using var results = await other.QueryMultipleAsync("tenant.SigningBundle_Get",
            new { TenantId = _tenantId, EmployeeId = sol, SigningTokenId = 0 }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Empty(await results.ReadAsync());
        Assert.Empty(await results.ReadAsync());
        Assert.Empty(await results.ReadAsync());   // roadmap #39: the imported trainings
        Assert.Empty(await other.QueryAsync("tenant.PendingSignature_List", new { TenantId = _tenantId }, commandType: System.Data.CommandType.StoredProcedure));
    }

    [Fact]
    public async Task Purging_a_closed_business_deletes_signatures_before_the_links_they_point_to()
    {
        var id = await AddAsync("Vic");
        var token = (await RequestAsync(id))[id];
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Vic", "fr", "t", Passed));

        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            await connection.ExecuteAsync("""
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
                EXEC tenant.Tenant_Purge @TenantId = @TenantId;
                """, new { TenantId = _tenantId });
        }
        await using var check = await Connections.OpenAsync();
        Assert.Equal(0, await check.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM auth.SigningToken WHERE TenantId = @TenantId", new { TenantId = _tenantId }));
        Assert.Null(await new BusinessData(Connections).GetAsync(_tenantId));
        await check.ExecuteAsync("DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId", new { TenantId = _tenantId });
    }

    /// <summary>The newest policy adopted by any other business: a valid id that is not this business's.</summary>
    private async Task<int> AnotherBusinessPolicyAsync()
    {
        await using var connection = await Connections.OpenForTenantAsync(1);
        var id = await connection.ExecuteScalarAsync<int?>("SELECT MAX(AdoptedPolicyId) FROM tenant.AdoptedPolicy WHERE TenantId = 1");
        return id ?? int.MaxValue;
    }

    [Fact]
    public async Task An_old_one_policy_link_still_signs_then_continues_with_the_rest()
    {
        var (ohs, ohsQuiz) = await AdoptAsync("ohs_policy");
        var id = await AddAsync("Tia");
        var old = await OldLinkAsync(id);

        var page = (await _employees.GetSigningBundleAsync(old))!;
        Assert.Equal((false, _adoptedPolicyId), (page.IsPerPerson, page.LinkPolicy!.AdoptedPolicyId));
        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(old, "Tia", "en", "t", ohsQuiz, ohs));   // only its own policy
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, old, "Tia", "en", "t", null, null, Passed));
        page = (await _employees.GetSigningBundleAsync(old))!;
        Assert.Equal("used", page.LinkStatus);
        Assert.NotNull(page.LinkPolicy!.SignedUtc);
        Assert.Equal(ohs, Assert.Single(page.Pending).AdoptedPolicyId);

        // "Continue": a per-person link for the rest, recorded as such.
        var next = LoginCodes.GenerateLinkToken();
        Assert.True(await _employees.ContinueAsync(_tenantId, old, next));
        Assert.False(await _employees.ContinueAsync(1, old, LoginCodes.GenerateLinkToken()), "another business cannot continue it");
        var rest = (await _employees.GetSigningBundleAsync(next))!;
        Assert.Equal((true, ohs), (rest.IsPerPerson, Assert.Single(rest.Pending).AdoptedPolicyId));
        Assert.Equal(SignStatus.Signed, await SignAsync(next, "Tia", "en", "t", ohsQuiz, ohs));
        Assert.False(await _employees.ContinueAsync(_tenantId, old, LoginCodes.GenerateLinkToken()), "nothing left to sign");

        var signature = (await _employees.SignaturesForPolicyAsync(_tenantId, "ohs_policy")).Employees.Single();
        Assert.Equal("continue", signature.LinkChannel);
        Assert.Null((await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single().LinkChannel);   // old link: no channel

        // A one-policy link past its date cannot lead on.
        var late = await OldLinkAsync(await AddAsync("Uma"), days: -1);
        Assert.False(await _employees.ContinueAsync(_tenantId, late, LoginCodes.GenerateLinkToken()));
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
        Assert.Equal(SignStatus.Signed, await SignAsync(tokens[anna], "Anna", "en", "english v1", Passed));
        Assert.Equal(SignStatus.Signed, await SignAsync(tokens[bo], "Bo", "fr", "french v1", Passed));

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

        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(token, "Fay", "en", "t", Passed, tenantId: 1));

        await _employees.SetArchivedAsync(_tenantId, id, true);
        Assert.Equal("expired", (await _employees.GetSigningBundleAsync(token))!.LinkStatus);
        Assert.Equal(SignStatus.LinkInvalid, await SignAsync(token, "Fay", "en", "t", Passed));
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

        var page = (await _employees.GetSigningBundleAsync(first))!;
        Assert.Equal(("ok", "Marc", true), (page.LinkStatus, page.FullName, page.IsPerPerson));
        Assert.Equal(SignStatus.Signed, await SignAsync(second, "Marc", "fr", "the text", Passed));
        Assert.Equal("shown", (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single().LinkChannel);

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

        // Her emailed per-person link has nothing left to sign (roadmap #87): no second signature is added.
        Assert.Equal(SignStatus.AlreadySigned, await SignAsync(leaToken, "Lea", "fr", "the text", Passed));
        var lea2 = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(s => s.EmployeeId == lea);
        Assert.True(lea2.IsOnPaper);
        Assert.NotNull(lea2.LastRequestedUtc);   // she was emailed a link: "request sent"
        Assert.Null(lea2.LastLinkUtc);

        // With a one-policy link made before #87 she can still sign it: the electronic signature shows from then on.
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, await OldLinkAsync(lea), "Lea", "fr", "the text", null, null, Passed));
        lea2 = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(s => s.EmployeeId == lea);
        Assert.False(lea2.IsOnPaper);
        Assert.Null(lea2.PaperRecordedBy);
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
