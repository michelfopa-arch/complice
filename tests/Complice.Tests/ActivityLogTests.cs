using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Tenants;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>
/// The journal (roadmaps #45 and #93, slice 4): the signing procedures write it in their own transaction, each entry is
/// chained to the one before, and <see cref="ProofChain.Verify"/> finds a changed, deleted or reordered entry and a
/// changed proof row. A new test business each time.
/// </summary>
public class ActivityLogTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    /// <summary>The right answers to the harassment policy's quiz.</summary>
    private static readonly Dictionary<string, string> Passed = new() { ["alternate"] = "b", ["online"] = "a", ["reprisal"] = "c" };

    private readonly EmployeeData _employees = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly ProofData _proof = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<(int UserId, int TenantId)> _businesses = [];
    private int _userId, _tenantId, _adoptedPolicyId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_userId, _tenantId) = await BusinessAsync("owner");
        _adoptedPolicyId = await AdoptAsync(_tenantId, _userId);
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Journal {name}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        _businesses.Add((userId, tenantId));
        return (userId, tenantId);
    }

    private async Task<int> AdoptAsync(int tenantId, int userId)
    {
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        return (await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
    }

    public async Task DisposeAsync()
    {
        foreach (var (userId, tenantId) in _businesses)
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
                DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { UserId = userId, TenantId = tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
        }
    }

    private async Task<int> AddAsync(string name, bool withEmail = true) =>
        (await _employees.SaveAsync(_tenantId, null, name, withEmail ? Email(name.ToLowerInvariant()) : null, "Clerk", "fr")).EmployeeId!.Value;

    /// <summary>Makes a per-person link shown to the owner (link.shown) and returns its token.</summary>
    private async Task<string> ShownLinkAsync(int employeeId)
    {
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, employeeId, token)).Status);
        return token;
    }

    private Task<SignStatus> SignAsync(string token, string name, IReadOnlyDictionary<string, string>? quiz = null, bool? employerSignedIn = null,
        string? nameEntry = null) =>
        _employees.SignAsync(_tenantId, token, name, "fr", "the text", "203.0.113.9", "Phone", quiz ?? Passed, _adoptedPolicyId,
            employerSignedIn: employerSignedIn, nameEntry: nameEntry);

    private async Task<List<ActivityEntry>> EntriesAsync(int? tenantId = null) =>
        (await _proof.LoadAsync(tenantId ?? _tenantId)).Entries.ToList();

    private async Task TamperAsync(string sql, object? parameters = null)
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        await connection.ExecuteAsync(sql, parameters);
    }

    [Fact]
    public async Task Mixed_events_are_chained_in_order_and_verify()
    {
        var ana = await AddAsync("Ana");
        var ben = await AddAsync("Ben", withEmail: false);
        var cleo = await AddAsync("Cleo", withEmail: false);

        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await _employees.RequestSignaturesAsync(_tenantId, _userId, null,
            [new SignatureRequest(ana, token, "Sign", "<p>link</p>", "link")]));
        Assert.Equal(SignStatus.Signed, await SignAsync(token, "Ana Silva", employerSignedIn: false));

        var benToken = await ShownLinkAsync(ben);
        Assert.Equal(SignStatus.Signed, await SignAsync(benToken, "Ben Roy", employerSignedIn: true));

        var scanHash = EmployeeData.HashDocument("the scanned sheet");
        Assert.Equal(SignatureActionStatus.Done, await _employees.RecordPaperSignatureAsync(_tenantId, _userId,
            new NewPaperSignature(_adoptedPolicyId, cleo, Today, "fr",
                new PaperSignatureFile("tenants/x/paper-signatures/c.pdf", "c.pdf", "application/pdf", scanHash))));
        var paperId = await QueryPaperIdAsync(cleo);
        Assert.True(await _employees.RemovePaperSignatureAsync(_tenantId, _userId, paperId));
        Assert.True(await _employees.SetArchivedAsync(_tenantId, cleo, true, actorUserId: _userId));
        Assert.True(await _employees.SetArchivedAsync(_tenantId, cleo, false, actorUserId: _userId));

        var entries = await EntriesAsync();
        Assert.Equal(Enumerable.Range(1, entries.Count), entries.Select(e => e.Seq));
        Assert.Equal(
            ["policy.adopted", "link.sent", "policy.signed", "link.shown", "policy.signed", "paper.recorded", "paper.removed",
             "employee.archived", "employee.restored"],
            entries.Select(e => e.Action));
        Assert.Equal(["owner", "owner", "employee", "owner", "employee", "owner", "owner", "owner", "owner"], entries.Select(e => e.ActorKind));
        Assert.Equal([null, null, false, null, true, null, null, null, null], entries.Select(e => e.EmployerSignedIn));
        Assert.Equal("email 1", entries[1].Detail);
        Assert.StartsWith("harassment_policy v", entries[2].Detail);
        Assert.EndsWith(" fr email", entries[2].Detail);
        Assert.EndsWith(" fr shown", entries[4].Detail);
        Assert.Equal((ana, ana), (entries[2].ActorEmployeeId, entries[2].EmployeeId));
        Assert.All(entries.Where(e => e.Action is "policy.adopted" or "policy.signed" or "paper.recorded" or "paper.removed"),
            e => Assert.NotNull(e.RecordHash));
        Assert.Equal(ProofChain.Genesis, entries[0].PrevHash);
        for (var i = 1; i < entries.Count; i++) Assert.Equal(entries[i - 1].EntryHash, entries[i].PrevHash);

        var (loaded, head, rows) = await _proof.LoadAsync(_tenantId);
        Assert.Equal((entries.Count, Convert.ToHexString(entries[^1].EntryHash)), (head!.LastSeq, Convert.ToHexString(head.LastHash)));
        Assert.Equal(scanHash, Assert.Single(rows.PaperSignatures).FileHash);
        Assert.Equal(new ProofCheck(true, entries.Count, null, null), ProofChain.Verify(loaded, head, rows));
    }

    private async Task<int> QueryPaperIdAsync(int employeeId)
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        return await connection.QuerySingleAsync<int>(
            "SELECT PaperSignatureId FROM tenant.PaperSignature WHERE TenantId = @TenantId AND EmployeeId = @EmployeeId",
            new { TenantId = _tenantId, EmployeeId = employeeId });
    }

    [Fact]
    public async Task The_database_writes_the_same_canonical_forms_as_the_verifier()
    {
        var ana = await AddAsync("Ana");
        Assert.Equal(SignStatus.Signed, await SignAsync(await ShownLinkAsync(ana), "Ana \"Zoé\" | Silva"));
        var cleo = await AddAsync("Cleo");   // NH-05: a signature with its name entry, which joins the canonical form
        Assert.Equal(SignStatus.Signed, await SignAsync(await ShownLinkAsync(cleo), "Cleo", nameEntry: "typed"));
        var ben = await AddAsync("Ben");
        Assert.Equal((SignatureActionStatus.Done, 1), await _employees.RecordPaperSheetAsync(_tenantId, _userId,
            new NewPaperSheet(ben, [_adoptedPolicyId], Today, "en",
                new PaperSignatureFile("tenants/x/paper-signatures/s.png", "s.png", "image/png", new byte[32]))));
        Assert.True(await _employees.RemovePaperSignatureAsync(_tenantId, _userId, await QueryPaperIdAsync(ben), wholeSheet: true));

        var (_, _, rows) = await _proof.LoadAsync(_tenantId);
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var sql = (await connection.QueryAsync<(string Kind, int Id, string Canonical)>(
            "SELECT RecordKind, RecordId, Canonical FROM tenant.fn_ProofRecord(@TenantId)", new { TenantId = _tenantId }))
            .ToDictionary(r => (r.Kind, r.Id), r => r.Canonical);

        var mine = rows.Acknowledgments.Select(a => (("acknowledgment", a.AcknowledgmentId), ProofChain.AcknowledgmentCanonical(a)))
            .Concat(rows.PaperSignatures.Select(p => (("paper", p.PaperSignatureId), ProofChain.PaperCanonical(p))))
            .Concat(rows.PaperSignatures.Select(p => (("paper_removal", p.PaperSignatureId), ProofChain.PaperRemovalCanonical(p))))
            .Concat(rows.AdoptedPolicies.Select(a => (("adopted_policy", a.AdoptedPolicyId), ProofChain.AdoptedPolicyCanonical(a))))
            .ToList();
        Assert.Equal(5, mine.Count);
        Assert.Equal(["typed"], rows.Acknowledgments.Where(a => a.NameEntry is not null).Select(a => a.NameEntry));
        foreach (var (key, canonical) in mine) Assert.Equal(sql[key], canonical);

        // The entry form too: the example's fields through tenant.fn_ProofField hash to the same payload.
        var example = await connection.QuerySingleAsync<string>("""
            SELECT LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', CONCAT_WS(N'|',
                tenant.fn_ProofField(N'v1'), tenant.fn_ProofField(N'activity'), tenant.fn_ProofField(N'7'),
                tenant.fn_ProofField(N'2026-12-15T14:03:09Z'), tenant.fn_ProofField(N'employee'), tenant.fn_ProofField(NULL),
                tenant.fn_ProofField(N'42'), tenant.fn_ProofField(N'policy.signed'), tenant.fn_ProofField(N'adopted_policy'),
                tenant.fn_ProofField(N'12'), tenant.fn_ProofField(N'42'), tenant.fn_ProofField(N'harassment_policy v2026.2 fr shown'),
                tenant.fn_ProofField(N'99'), tenant.fn_ProofField(N'1'), tenant.fn_ProofField(REPLICATE(N'11', 32)))), 2))
            """);
        Assert.Equal(ProofChainTests.ExamplePayloadHash, example);
        Assert.True((await _proof.VerifyAsync(_tenantId)).Intact);
    }

    /// <summary>Four entries: adopted, then Ana's link shown and her signature, then Ben's link shown.</summary>
    private async Task<List<ActivityEntry>> FourEntriesAsync()
    {
        var ana = await AddAsync("Ana");
        Assert.Equal(SignStatus.Signed, await SignAsync(await ShownLinkAsync(ana), "Ana Silva"));
        await ShownLinkAsync(await AddAsync("Ben"));
        var entries = await EntriesAsync();
        Assert.Equal(4, entries.Count);
        Assert.True((await _proof.VerifyAsync(_tenantId)).Intact);
        return entries;
    }

    [Fact]
    public async Task A_changed_entry_is_found_at_that_entry()
    {
        await FourEntriesAsync();
        await TamperAsync("UPDATE tenant.ActivityLog SET Detail = N'something else' WHERE TenantId = @T AND Seq = 2", new { T = _tenantId });
        Assert.Equal(new ProofCheck(false, 4, 2, ProofChain.Problems.Payload), await _proof.VerifyAsync(_tenantId));
    }

    [Fact]
    public async Task A_changed_signature_row_is_found_at_its_entry()
    {
        await FourEntriesAsync();
        await TamperAsync("UPDATE tenant.Acknowledgment SET TypedName = N'Someone Else' WHERE TenantId = @T", new { T = _tenantId });
        Assert.Equal(new ProofCheck(false, 4, 3, ProofChain.Problems.RecordChanged), await _proof.VerifyAsync(_tenantId));
    }

    [Fact]
    public async Task An_entry_changed_with_its_hashes_recomputed_breaks_the_link_to_the_next()
    {
        var entries = await FourEntriesAsync();
        // A careful forger recomputes entry 2's own hashes; entry 3 still points to the old entry 2.
        var forged = entries[1];
        var changed = new ActivityEntry
        {
            TenantId = forged.TenantId, OccurredUtc = forged.OccurredUtc, ActorKind = forged.ActorKind, ActorUserId = forged.ActorUserId,
            Action = forged.Action, SubjectKind = forged.SubjectKind, SubjectId = forged.SubjectId, EmployeeId = forged.EmployeeId,
            Detail = "forged", Seq = forged.Seq, PrevHash = forged.PrevHash,
        };
        var payload = ProofChain.Hash(ProofChain.EntryCanonical(changed));
        await TamperAsync("UPDATE tenant.ActivityLog SET Detail = N'forged', PayloadHash = @P, EntryHash = @E WHERE TenantId = @T AND Seq = 2",
            new { T = _tenantId, P = payload, E = ProofChain.EntryHash(forged.PrevHash, 2, payload) });
        Assert.Equal(new ProofCheck(false, 4, 3, ProofChain.Problems.Link), await _proof.VerifyAsync(_tenantId));
    }

    [Fact]
    public async Task A_deleted_entry_is_found_as_a_gap_and_a_deleted_last_entry_by_the_head()
    {
        await FourEntriesAsync();
        await TamperAsync("DELETE FROM tenant.ActivityLog WHERE TenantId = @T AND Seq = 4", new { T = _tenantId });
        Assert.Equal(new ProofCheck(false, 3, 4, ProofChain.Problems.Head), await _proof.VerifyAsync(_tenantId));

        await TamperAsync("DELETE FROM tenant.ActivityLog WHERE TenantId = @T AND Seq = 2", new { T = _tenantId });
        Assert.Equal(new ProofCheck(false, 2, 2, ProofChain.Problems.Gap), await _proof.VerifyAsync(_tenantId));
    }

    [Fact]
    public async Task Reordered_entries_are_found()
    {
        await FourEntriesAsync();
        await TamperAsync("""
            UPDATE tenant.ActivityLog SET Seq = 1000 WHERE TenantId = @T AND Seq = 2;
            UPDATE tenant.ActivityLog SET Seq = 2 WHERE TenantId = @T AND Seq = 3;
            UPDATE tenant.ActivityLog SET Seq = 3 WHERE TenantId = @T AND Seq = 1000;
            """, new { T = _tenantId });
        var check = await _proof.VerifyAsync(_tenantId);
        Assert.False(check.Intact);
        Assert.Equal(2, check.BrokenAtSeq);
    }

    [Fact]
    public async Task A_refused_signature_writes_no_entry_and_leaves_the_head()
    {
        var token = await ShownLinkAsync(await AddAsync("Ana"));
        var (before, headBefore, _) = await _proof.LoadAsync(_tenantId);

        Assert.Equal(SignStatus.QuizNotPassed, await SignAsync(token, "Ana", new Dictionary<string, string> { ["online"] = "b" }));

        var (after, headAfter, _) = await _proof.LoadAsync(_tenantId);
        Assert.Equal(before.Count, after.Count);
        Assert.Equal((headBefore!.LastSeq, Convert.ToHexString(headBefore.LastHash)), (headAfter!.LastSeq, Convert.ToHexString(headAfter.LastHash)));
    }

    [Fact]
    public async Task Signatures_at_the_same_time_get_consecutive_numbers()
    {
        var tokens = new List<string>();
        for (var i = 0; i < 6; i++) tokens.Add(await ShownLinkAsync(await AddAsync($"Person{i}")));
        var results = await Task.WhenAll(tokens.Select((t, i) => SignAsync(t, $"Person {i}")));
        Assert.All(results, r => Assert.Equal(SignStatus.Signed, r));

        var entries = await EntriesAsync();
        Assert.Equal(Enumerable.Range(1, 13), entries.Select(e => e.Seq));
        Assert.Equal(6, entries.Count(e => e.Action == "policy.signed"));
        Assert.True((await _proof.VerifyAsync(_tenantId)).Intact);
    }

    [Fact]
    public async Task A_business_neither_sees_nor_writes_another_business_journal()
    {
        var (otherUser, otherTenant) = await BusinessAsync("other");
        await AdoptAsync(otherTenant, otherUser);
        await ShownLinkAsync(await AddAsync("Ana"));

        // Each sees only its own entries, numbered from 1.
        Assert.Equal(["policy.adopted", "link.shown"], (await EntriesAsync()).Select(e => e.Action));
        Assert.Equal(["policy.adopted"], (await EntriesAsync(otherTenant)).Select(e => e.Action));
        Assert.All(await EntriesAsync(otherTenant), e => Assert.Equal(otherTenant, e.TenantId));

        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM tenant.ActivityLog WHERE TenantId = @Other", new { Other = otherTenant }));
        Assert.Equal(0, await connection.ExecuteAsync(
            "UPDATE tenant.ActivityLog SET Detail = N'x' WHERE TenantId = @Other", new { Other = otherTenant }));
        // Writing an entry for the other business from this connection is refused by the block predicate.
        var blocked = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync("tenant.Activity_Record",
            new { TenantId = otherTenant, Action = "link.shown", ActorKind = "system" }, commandType: System.Data.CommandType.StoredProcedure));
        Assert.Equal(33504, blocked.Number);
        Assert.True((await _proof.VerifyAsync(otherTenant)).Intact);
    }

    [Fact]
    public async Task The_export_holds_the_journal_and_the_purge_removes_it_with_its_head()
    {
        await ShownLinkAsync(await AddAsync("Ana"));
        var account = new AccountData(Connections);

        var export = await account.ExportBusinessAsync(_tenantId);
        var log = export.Single(t => t.Name == "activity-log");
        Assert.Equal(2, log.Rows.Count);
        var columns = log.Columns.ToList();
        Assert.Contains("EntryHashHex", columns);
        Assert.Equal("link.shown", log.Rows[1][columns.IndexOf("Action")]);
        var entries = await EntriesAsync();
        Assert.Equal(Convert.ToHexStringLower(entries[1].EntryHash), log.Rows[1][columns.IndexOf("EntryHashHex")]);

        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("""
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
                """, new { TenantId = _tenantId });
        await account.PurgeBusinessAsync(_tenantId);

        await using var check = await Connections.OpenAsync();
        Assert.Equal(0, await check.ExecuteScalarAsync<int>("""
            EXEC sp_set_session_context N'Operator', 1;
            SELECT (SELECT COUNT(*) FROM tenant.ActivityLog WHERE TenantId = @TenantId)
                 + (SELECT COUNT(*) FROM ops.ProofChainHead WHERE TenantId = @TenantId)
                 + (SELECT COUNT(*) FROM tenant.Tenant WHERE TenantId = @TenantId);
            """, new { TenantId = _tenantId }));
    }

    [Fact]
    public async Task Erasing_a_persons_details_keeps_the_journal_intact_and_is_itself_recorded()
    {
        var entries = await FourEntriesAsync();   // adopted; Ana's link shown and her signature; Ben's link shown
        var ana = entries[1].EmployeeId!.Value;

        Assert.Equal(2, await _proof.EraseDetailsAsync(_tenantId, ProofData.ErasureReasons.PersonRequest, employeeId: ana, actorUserId: _userId));

        var after = await EntriesAsync();
        Assert.Equal(5, after.Count);
        Assert.All(after.Where(e => e.EmployeeId == ana && e.Action != ProofChain.ErasedAction), e =>
        {
            Assert.Null(e.Detail);
            Assert.Equal(5, e.ErasedBySeq);
        });
        Assert.NotNull(after[3].Detail);   // Ben's entry is untouched
        var erasure = after[4];
        Assert.Equal((ProofChain.ErasedAction, "owner", "employee", ana, "person_request 2"),
            (erasure.Action, erasure.ActorKind, erasure.SubjectKind, erasure.SubjectId, erasure.Detail));
        // Checked in C# with the forms tenant.ActivityLog_EraseDetails wrote: intact, two entries erased.
        Assert.Equal(new ProofCheck(true, 5, null, null, Erased: 2), await _proof.VerifyAsync(_tenantId));

        // Nothing left to erase: no new entry. The erasure's own reason is never erased.
        Assert.Equal(0, await _proof.EraseDetailsAsync(_tenantId, ProofData.ErasureReasons.PersonRequest, employeeId: ana, actorUserId: _userId));
        Assert.Equal(5, (await EntriesAsync()).Count);

        // The export shows which entries were erased and by which entry.
        var log = (await new AccountData(Connections).ExportBusinessAsync(_tenantId)).Single(t => t.Name == "activity-log");
        var columns = log.Columns.ToList();
        var erasedBy = columns.IndexOf("ErasedBySeq");
        Assert.Equal(["5", "5"], log.Rows.Where(r => r[erasedBy] is not null and not DBNull).Select(r => Convert.ToString(r[erasedBy])));

        // A later entry chains after the erasure as usual.
        await ShownLinkAsync(await AddAsync("Cleo"));
        Assert.Equal(new ProofCheck(true, 6, null, null, Erased: 2), await _proof.VerifyAsync(_tenantId));
    }

    [Fact]
    public async Task A_change_made_after_an_erasure_is_still_found()
    {
        var entries = await FourEntriesAsync();
        var ana = entries[1].EmployeeId!.Value;
        await _proof.EraseDetailsAsync(_tenantId, ProofData.ErasureReasons.PersonRequest, employeeId: ana, actorUserId: _userId);

        // Another field of an erased entry is changed.
        await TamperAsync("UPDATE tenant.ActivityLog SET OccurredUtc = DATEADD(DAY, -1, OccurredUtc) WHERE TenantId = @T AND Seq = 3", new { T = _tenantId });
        Assert.Equal(new ProofCheck(false, 5, 2, ProofChain.Problems.Erasure), await _proof.VerifyAsync(_tenantId));
    }

    [Fact]
    public async Task An_erasure_refuses_to_cover_an_earlier_change()
    {
        var entries = await FourEntriesAsync();
        var ana = entries[1].EmployeeId!.Value;
        await TamperAsync("UPDATE tenant.ActivityLog SET Detail = N'something else' WHERE TenantId = @T AND Seq = 2", new { T = _tenantId });

        var refused = await Assert.ThrowsAsync<SqlException>(() =>
            _proof.EraseDetailsAsync(_tenantId, ProofData.ErasureReasons.PersonRequest, employeeId: ana, actorUserId: _userId));
        Assert.Equal(50180, refused.Number);
        // Nothing changed: the change is still found where it was made.
        Assert.Equal(new ProofCheck(false, 4, 2, ProofChain.Problems.Payload), await _proof.VerifyAsync(_tenantId));

        var invalid = await Assert.ThrowsAsync<SqlException>(() => _proof.EraseDetailsAsync(_tenantId, "because"));
        Assert.Equal(50181, invalid.Number);
    }

    [Fact]
    public async Task A_new_business_starts_with_an_empty_chain()
    {
        var (_, tenantId) = await BusinessAsync("fresh");
        var (entries, head, rows) = await _proof.LoadAsync(tenantId);
        Assert.Empty(entries);
        Assert.Equal((0, Convert.ToHexString(ProofChain.Genesis)), (head!.LastSeq, Convert.ToHexString(head.LastHash)));
        Assert.True(ProofChain.Verify(entries, head, rows).Intact);
    }
}
