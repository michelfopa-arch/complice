using System.Security.Cryptography;
using Complice.Core.Account;
using Complice.Core.Contracts;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Proof;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Contracts signed like policies (roadmap #102), on the database: upload, tenant isolation, the signing order with
/// initials on every page, the signed copy kept with its fingerprint, the journal, the copy emailed to the two parties,
/// reminders, archiving, the binder, the export and the purge. A new pair of test businesses each time.
/// </summary>
public class ContractTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly ProofWords Words = (key, arguments) =>
        arguments.Length == 0 ? key : key + "(" + string.Join(",", arguments) + ")";

    private readonly ContractData _contracts = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly string _storeRoot = Path.Combine(Path.GetTempPath(), "complice-contract-tests-" + Guid.NewGuid().ToString("N"));
    private LocalFileStore _store = null!;
    private ContractFiles _files = null!;

    private int _userId, _tenantId, _otherUserId, _otherTenantId;
    private Guid _publicId;
    private int _lea, _marc, _otherEmployee;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        _store = new LocalFileStore(_storeRoot);
        _files = new ContractFiles(_store, _contracts);
        (_userId, _tenantId) = await CreateBusinessAsync("owner", "Café Contrat");
        (_otherUserId, _otherTenantId) = await CreateBusinessAsync("other", "Other Business");
        _publicId = (await new BusinessData(Connections).GetAsync(_tenantId))!.PublicId;
        _lea = (await _employees.SaveAsync(_tenantId, null, "Léa Martin", Email("lea"), "Clerk", "fr")).EmployeeId!.Value;
        _marc = (await _employees.SaveAsync(_tenantId, null, "Marc Roy", null, "Cook", "en")).EmployeeId!.Value;
        _otherEmployee = (await _employees.SaveAsync(_otherTenantId, null, "Not Ours", Email("notours"), "Clerk", "en")).EmployeeId!.Value;
    }

    private async Task<(int UserId, int TenantId)> CreateBusinessAsync(string name, string legalName)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, DisplayName) OUTPUT inserted.UserId VALUES (@Email, @Name)", new { Email = Email(name), Name = "Jean Tremblay" });
        var answers = new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", legalName, "en", answers)).User!.TenantId!.Value;
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        foreach (var (tenantId, userId) in new[] { (_tenantId, _userId), (_otherTenantId, _otherUserId) })
        {
            // The account-closing purge removes every contract row, which this also checks on each run.
            await connection.ExecuteAsync("""
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
                EXEC sp_set_session_context N'TenantId', @TenantId;
                EXEC tenant.Tenant_Purge @TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { TenantId = tenantId, UserId = userId });
        }
        await connection.ExecuteAsync("DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox)", new { Pattern = $"%-{_suffix}@test.complice.local" });
        try { Directory.Delete(_storeRoot, true); } catch (IOException) { }
    }

    private async Task<(int ContractId, byte[] Original)> UploadAsync(int pages = 2, params int[] employees)
    {
        var original = ContractPdfTests.SamplePdf(pages);
        var check = ContractPdf.Inspect(original, "contract.pdf");
        var key = await _files.SaveOriginalAsync(_publicId, original);
        var (result, id) = await _contracts.CreateAsync(_tenantId, _userId,
            new NewContract("Employment contract", "Kitchen staff", key, "contract.pdf", original.Length, check.PageCount, check.Sha256!,
                employees.Length == 0 ? [_lea] : employees));
        Assert.Equal(ContractResult.Ok, result);
        return (id!.Value, original);
    }

    private static CheckedMark Drawn(bool initials = false) =>
        SignatureMark.CheckDrawn("data:image/png;base64," + Convert.ToBase64String(ContractPdfTests.SamplePng()),
            ContractPdfTests.Strokes(30, 100), initials).Mark!;

    private static CheckedMark Typed(string initials) => SignatureMark.CheckTypedInitials(initials).Mark!;

    private async Task<ContractCopyRow> CopyOfAsync(int contractId, int employeeId) =>
        (await _contracts.CopiesAsync(_tenantId, contractId)).Single(c => c.EmployeeId == employeeId);

    private async Task InitialAllAsync(int signerId, string party, int pages, CheckedMark mark, string originalKey)
    {
        var saved = await _files.SaveMarkAsync(originalKey, mark);
        for (var page = 1; page <= pages; page++)
        {
            var (result, _) = await _contracts.InitialAsync(_tenantId, signerId, party,
                party == Party.Employee ? _lea : null, party == Party.Employer ? _userId : null, page, saved, null);
            Assert.Equal(ContractResult.Ok, result);
        }
    }

    private async Task<string> KeyOfAsync(int contractId) => (await _contracts.GetAsync(_tenantId, contractId))!.FileKey;

    [Fact]
    public async Task Uploading_lists_the_contract_with_a_copy_per_person_and_writes_the_journal()
    {
        var (id, original) = await UploadAsync(2, _lea, _marc, _otherEmployee);   // another business's person is ignored

        var summary = Assert.Single(await _contracts.ListAsync(_tenantId));
        Assert.Equal((id, 2, 0, 2), (summary.ContractId, summary.Signers, summary.Completed, summary.PageCount));
        Assert.Equal(SHA256.HashData(original), summary.FileHash);
        var copies = await _contracts.CopiesAsync(_tenantId, id);
        Assert.Equal(["Léa Martin", "Marc Roy"], copies.Select(c => c.FullName));
        Assert.All(copies, c => Assert.Equal(CopyStatus.WaitingForPerson, c.Status));

        Assert.True((await new ProofData(Connections).VerifyAsync(_tenantId)).Intact);
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal("pages 2 signers 2", await connection.QuerySingleAsync<string>(
            "SELECT Detail FROM tenant.ActivityLog WHERE TenantId = @TenantId AND Action = 'contract.uploaded'", new { TenantId = _tenantId }));
    }

    [Fact]
    public async Task A_contract_needs_at_least_one_active_person_of_this_business()
    {
        var original = ContractPdfTests.SamplePdf(1);
        var key = await _files.SaveOriginalAsync(_publicId, original);
        var (result, _) = await _contracts.CreateAsync(_tenantId, _userId,
            new NewContract("Offer letter", null, key, "offer.pdf", original.Length, 1, SHA256.HashData(original), [_otherEmployee]));
        Assert.Equal(ContractResult.SignersInvalid, result);
        Assert.Empty(await _contracts.ListAsync(_tenantId));
    }

    [Fact]
    public async Task Another_business_sees_nothing_and_cannot_sign()
    {
        var (id, original) = await UploadAsync(1);
        var copy = await CopyOfAsync(id, _lea);

        Assert.Empty(await _contracts.ListAsync(_otherTenantId));
        Assert.Null(await _contracts.GetAsync(_otherTenantId, id));
        Assert.Empty(await _contracts.CopiesAsync(_otherTenantId, id));
        Assert.Null(await _contracts.GetCopyAsync(_otherTenantId, copy.ContractSignerId));
        Assert.False(await _contracts.ArchiveAsync(_otherTenantId, _otherUserId, id));
        var mark = new SavedMark(MarkMethod.Typed, null, "N.O.", new byte[32]);
        Assert.Equal(ContractResult.NotFound, (await _contracts.InitialAsync(_otherTenantId, copy.ContractSignerId, Party.Employee, _lea, null, 1, mark, null)).Result);
        Assert.Equal(ContractResult.NotFound, (await _contracts.SignAsync(_otherTenantId, copy.ContractSignerId, Party.Employee, _lea, null, "Léa",
            "fr", SHA256.HashData(original), mark, null, null, null, null)).Result);
        Assert.Equal(ContractResult.NotFound, (await _contracts.CreateLinkAsync(_otherTenantId, _otherUserId, copy.ContractSignerId, "token-" + _suffix)).Result);
    }

    [Fact]
    public async Task Each_party_initials_every_page_then_signs_in_order_and_the_copy_is_kept()
    {
        var (id, original) = await UploadAsync(3);
        var key = await KeyOfAsync(id);
        var signer = (await CopyOfAsync(id, _lea)).ContractSignerId;
        var token = "contract-" + _suffix;
        Assert.Equal(ContractResult.Ok, (await _contracts.CreateLinkAsync(_tenantId, _userId, signer, token)).Result);
        var link = (await _contracts.FindLinkAsync(token))!;
        Assert.Equal(("ok", "shown", signer), (link.Status, link.Channel, link.ContractSignerId));

        var signature = await _files.SaveMarkAsync(key, Drawn());
        var hash = SHA256.HashData(original);
        // The employer cannot start before the person signed.
        Assert.Equal(ContractResult.NotYourTurn, (await _contracts.InitialAsync(_tenantId, signer, Party.Employer, null, _userId, 1, signature, null)).Result);
        Assert.Equal(ContractResult.PageInvalid, (await _contracts.InitialAsync(_tenantId, signer, Party.Employee, _lea, null, 4, signature, link.ContractTokenId)).Result);

        // Not every page initialled yet: refused.
        var initials = await _files.SaveMarkAsync(key, Drawn(initials: true));
        Assert.Equal(ContractResult.Ok, (await _contracts.InitialAsync(_tenantId, signer, Party.Employee, _lea, null, 1, initials, link.ContractTokenId)).Result);
        Assert.Equal(ContractResult.PagesNotInitialled, (await _contracts.SignAsync(_tenantId, signer, Party.Employee, _lea, null, "Léa Martin", "fr",
            hash, signature, "10.0.0.1", "Test", link.ContractTokenId, false)).Result);
        // Initialling a page twice keeps the first time.
        var first = (await _contracts.GetCopyAsync(_tenantId, signer))!.MarksOf(Party.Employee).Single().InitialledUtc;
        Assert.Equal(first, (await _contracts.InitialAsync(_tenantId, signer, Party.Employee, _lea, null, 1, initials, link.ContractTokenId)).InitialledUtc);
        foreach (var page in new[] { 2, 3 })
            await _contracts.InitialAsync(_tenantId, signer, Party.Employee, _lea, null, page, initials, link.ContractTokenId);

        Assert.Equal(ContractResult.FileChanged, (await _contracts.SignAsync(_tenantId, signer, Party.Employee, _lea, null, "Léa Martin", "fr",
            new byte[32], signature, null, null, link.ContractTokenId, false)).Result);
        Assert.Equal(ContractResult.NameRequired, (await _contracts.SignAsync(_tenantId, signer, Party.Employee, _lea, null, "  ", "fr",
            hash, signature, null, null, link.ContractTokenId, false)).Result);
        Assert.Equal(ContractResult.Ok, (await _contracts.SignAsync(_tenantId, signer, Party.Employee, _lea, null, "Léa Martin", "fr",
            hash, signature, "10.0.0.1", "Test", link.ContractTokenId, false)).Result);
        Assert.Equal(ContractResult.AlreadySigned, (await _contracts.SignAsync(_tenantId, signer, Party.Employee, _lea, null, "Léa Martin", "fr",
            hash, signature, null, null, link.ContractTokenId, false)).Result);
        Assert.Equal("used", (await _contracts.FindLinkAsync(token))!.Status);
        Assert.Equal(CopyStatus.WaitingForEmployer, (await CopyOfAsync(id, _lea)).Status);
        Assert.Equal(1, Assert.Single(await _contracts.ListAsync(_tenantId)).WaitingEmployer);

        // Waiting copy: the person's marks are stamped, the signature page says the employer has not signed.
        var waiting = (await _files.CopyAsync((await _contracts.GetCopyAsync(_tenantId, signer))!, Words, "fr"))!;
        Assert.Contains("ContractCertWaiting_employer", ContractPdf.PageTexts(waiting)[^1]);

        // The employer countersigns the same way, with typed initials and a typed signature.
        await InitialAllAsync(signer, Party.Employer, 3, Typed("J.T."), key);
        var typed = new SavedMark(MarkMethod.Typed, null, null, SHA256.HashData("Jean Tremblay"u8.ToArray()));
        Assert.Equal(ContractResult.Ok, (await _contracts.SignAsync(_tenantId, signer, Party.Employer, null, _userId, "Jean Tremblay", "en",
            hash, typed, null, null, null, null)).Result);

        var copy = (await _contracts.GetCopyAsync(_tenantId, signer))!;
        Assert.Equal(CopyStatus.Signed, copy.Status);
        var bytes = await _files.CompleteAsync(_tenantId, copy, Words, "fr", _userId);
        Assert.NotNull(bytes);
        Assert.Null(await _files.CompleteAsync(_tenantId, (await _contracts.GetCopyAsync(_tenantId, signer))!, Words, "fr", _userId));  // once

        var done = (await _contracts.GetCopyAsync(_tenantId, signer))!;
        Assert.Equal(SHA256.HashData(bytes!), done.Head.SignedFileHash);
        Assert.Equal(4, ContractPdf.PageTexts(bytes!).Count);                       // 3 pages + the signature page
        var texts = ContractPdf.PageTexts(bytes!);
        var originalTexts = ContractPdf.PageTexts(original);
        for (var i = 0; i < 3; i++) Assert.StartsWith(originalTexts[i], texts[i]);
        Assert.Contains("J.T.", texts[2]);
        Assert.Contains(ProofText.Hex(hash), texts[3]);
        Assert.Contains("ContractCertMethod_drawn", texts[3]);
        using (var document = UglyToad.PdfPig.PdfDocument.Open(bytes!))
            Assert.NotEmpty(document.GetPage(4).GetImages());                     // the drawn signature
        // The original in storage is the same file, with the same fingerprint.
        Assert.Equal(hash, SHA256.HashData((await _files.ReadAsync(key))!));
        Assert.Equal(bytes, await _files.CopyAsync(done, Words, "en"));             // the kept copy, not rebuilt

        Assert.True((await new ProofData(Connections).VerifyAsync(_tenantId)).Intact);
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        var actions = (await connection.QueryAsync<(string Action, string? Detail)>(
            "SELECT Action, Detail FROM tenant.ActivityLog WHERE TenantId = @TenantId AND Action LIKE 'contract.%' ORDER BY Seq", new { TenantId = _tenantId })).ToList();
        Assert.Equal(6, actions.Count(a => a.Action == "contract.initialled"));
        Assert.Contains(("contract.initialled", "page 2/3 employee drawn"), actions);
        Assert.Contains(("contract.initialled", "page 3/3 employer typed"), actions);
        Assert.Contains(("contract.signed", "drawn fr"), actions);
        Assert.Contains(("contract.countersigned", "typed en"), actions);
        Assert.Contains(("contract.completed", ProofText.Hex(SHA256.HashData(bytes!))), actions);
    }

    [Fact]
    public async Task The_signed_copy_is_emailed_to_the_two_parties_only()
    {
        var (id, original) = await UploadAsync(1);
        var key = await KeyOfAsync(id);
        var signer = (await CopyOfAsync(id, _lea)).ContractSignerId;
        await InitialAllAsync(signer, Party.Employee, 1, Typed("L.M."), key);
        var typed = new SavedMark(MarkMethod.Typed, null, null, new byte[32]);
        await _contracts.SignAsync(_tenantId, signer, Party.Employee, _lea, null, "Léa Martin", "fr", SHA256.HashData(original), typed, null, null, null, false);
        await InitialAllAsync(signer, Party.Employer, 1, Typed("J.T."), key);
        await _contracts.SignAsync(_tenantId, signer, Party.Employer, null, _userId, "Jean Tremblay", "en", SHA256.HashData(original), typed, null, null, null, null);
        var bytes = (await _files.CompleteAsync(_tenantId, (await _contracts.GetCopyAsync(_tenantId, signer))!, Words, "fr", _userId))!;

        Assert.True(bytes.Length <= EmailMessage.MaxAttachmentBytes);
        Assert.Equal(2, await _contracts.EmailCopyAsync(_tenantId, signer,
        [
            new CopyEmail(Party.Employee, "Copy", "<p>Keep</p>", "Keep", Attach: true),
            new CopyEmail(Party.Employer, "Copy", "<p>Keep</p>", "Keep", Attach: true),
            new CopyEmail("operator", "Copy", "x", "x", Attach: true),   // not a party: ignored
        ], "contract-signed.pdf", null));
        await using var connection = await Connections.OpenAsync();
        var queued = (await connection.QueryAsync<(string To, string? FileKey, string? Name)>(
            "SELECT ToAddress, AttachmentFileKey, AttachmentName FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern AND Subject = 'Copy'",
            new { Pattern = $"%-{_suffix}@test.complice.local" })).ToList();
        Assert.Equal([Email("lea"), Email("owner")], queued.Select(q => q.To).Order());
        var signedKey = (await _contracts.GetCopyAsync(_tenantId, signer))!.Head.SignedFileKey;
        Assert.All(queued, q => Assert.Equal((signedKey, "contract-signed.pdf"), (q.FileKey, q.Name)));

        // Too large to attach: a download link for the person instead (Channel 'copy'), no file attached.
        var token = "copy-" + _suffix;
        Assert.Equal(1, await _contracts.EmailCopyAsync(_tenantId, signer,
            [new CopyEmail(Party.Employee, "Link", "<p>Link</p>", "Link", Attach: false)], "contract-signed.pdf", token));
        Assert.Equal("copy", (await _contracts.FindLinkAsync(token))!.Channel);
        Assert.Null(await connection.QuerySingleAsync<string?>(
            "SELECT AttachmentFileKey FROM ops.EmailOutbox WHERE ToAddress = @To AND Subject = 'Link'", new { To = Email("lea") }));
    }

    [Fact]
    public async Task Emailed_links_get_reminders_until_the_person_signs()
    {
        var (id, original) = await UploadAsync(1, _lea, _marc);
        var lea = (await CopyOfAsync(id, _lea)).ContractSignerId;
        var marc = (await CopyOfAsync(id, _marc)).ContractSignerId;
        var (result, queued) = await _contracts.SendLinksAsync(_tenantId, _userId, id,
        [
            new ContractLinkRequest(lea, "send-lea-" + _suffix, "Sign", "<p>Sign</p>", "Sign"),
            new ContractLinkRequest(marc, "send-marc-" + _suffix, "Sign", "<p>Sign</p>", "Sign"),   // no email: skipped
        ]);
        Assert.Equal((ContractResult.Ok, 1), (result, queued));
        Assert.Equal("email", (await _contracts.FindLinkAsync("send-lea-" + _suffix))!.Channel);
        Assert.Null(await _contracts.FindLinkAsync("send-marc-" + _suffix));

        var due = (await _contracts.ListDueRemindersAsync(DateTime.UtcNow.AddDays(4))).Where(d => d.TenantId == _tenantId).ToList();
        var reminder = Assert.Single(due);
        Assert.Equal((lea, 1), (reminder.ContractSignerId, reminder.ReminderNumber));
        Assert.DoesNotContain(await _contracts.ListDueRemindersAsync(DateTime.UtcNow.AddDays(1)), d => d.TenantId == _tenantId);
        Assert.Equal(1, await _contracts.SendRemindersAsync(_tenantId,
            [(reminder, new ContractLinkRequest(lea, "remind-lea-" + _suffix, "Reminder", "<p>R</p>", "R"))]));
        Assert.Equal(0, await _contracts.SendRemindersAsync(_tenantId,                              // never the same reminder twice
            [(reminder, new ContractLinkRequest(lea, "remind-again-" + _suffix, "Reminder", "<p>R</p>", "R"))]));

        // Once the person signed, nothing more is sent.
        var link = (await _contracts.FindLinkAsync("remind-lea-" + _suffix))!;
        await InitialAllAsync(lea, Party.Employee, 1, Typed("L.M."), await KeyOfAsync(id));
        await _contracts.SignAsync(_tenantId, lea, Party.Employee, _lea, null, "Léa Martin", "fr", SHA256.HashData(original),
            new SavedMark(MarkMethod.Typed, null, null, new byte[32]), null, null, link.ContractTokenId, false);
        var second = new DueContractReminder(_tenantId, lea, _lea, reminder.ContractTokenId, 2);
        Assert.Equal(0, await _contracts.SendRemindersAsync(_tenantId,
            [(second, new ContractLinkRequest(lea, "remind-late-" + _suffix, "Reminder", "<p>R</p>", "R"))]));
    }

    [Fact]
    public async Task An_archived_contract_leaves_the_list_and_its_links_stop()
    {
        var (id, _) = await UploadAsync(1);
        var signer = (await CopyOfAsync(id, _lea)).ContractSignerId;
        Assert.True(await _contracts.ArchiveAsync(_tenantId, _userId, id));
        Assert.False(await _contracts.ArchiveAsync(_tenantId, _userId, id));
        Assert.Empty(await _contracts.ListAsync(_tenantId));
        Assert.Single(await _contracts.ListAsync(_tenantId, includeArchived: true));
        Assert.Equal(ContractResult.NotFound, (await _contracts.CreateLinkAsync(_tenantId, _userId, signer, "late-" + _suffix)).Result);
        Assert.Equal(ContractResult.NotFound, (await _contracts.InitialAsync(_tenantId, signer, Party.Employee, _lea, null, 1,
            new SavedMark(MarkMethod.Typed, null, "L.M.", new byte[32]), null)).Result);
        Assert.Empty(ContractBinder.Sections(await _contracts.CopiesAsync(_tenantId), Words, "en"));
    }

    [Fact]
    public async Task The_binder_lists_each_contract_with_its_fingerprint_and_who_signed()
    {
        var (id, original) = await UploadAsync(1, _lea, _marc);
        var lea = (await CopyOfAsync(id, _lea)).ContractSignerId;
        await InitialAllAsync(lea, Party.Employee, 1, Typed("L.M."), await KeyOfAsync(id));
        await _contracts.SignAsync(_tenantId, lea, Party.Employee, _lea, null, "Léa Martin", "fr", SHA256.HashData(original),
            new SavedMark(MarkMethod.Typed, null, null, new byte[32]), null, null, null, false);

        var section = Assert.Single(ContractBinder.Sections(await _contracts.CopiesAsync(_tenantId), Words, "en"));
        Assert.Equal("Employment contract", section.Title);
        Assert.Equal($"BinderContractFingerprint({ProofText.Hex(SHA256.HashData(original))})", section.Fingerprint);
        Assert.Equal(["Léa Martin", "Marc Roy"], section.Rows.Select(r => r.Person));
        Assert.Equal("ContractStatus_WaitingForEmployer", section.Rows[0].EmployerSigned);
        Assert.Equal("ContractStatus_WaitingForPerson", section.Rows[1].PersonSigned);

        var pdf = Complice.Core.Binder.BinderDocument.Generate(new Complice.Core.Binder.BinderContent("Café Contrat", "Ontario",
            new Complice.Core.Binder.BinderLabels { Title = "Binder", Contracts = "Contracts section" }, [], [], Contracts: [section]));
        Assert.Contains(ContractPdf.PageTexts(pdf), p => p.Contains("Contracts section") && p.Contains("Employment contract") && p.Contains("Marc Roy"));
    }

    [Fact]
    public async Task The_export_has_the_contract_tables()
    {
        await UploadAsync(1);
        var tables = await new AccountData(Connections).ExportBusinessAsync(_tenantId);
        Assert.Equal(AccountData.Tables.Length, tables.Count);
        var contracts = tables.Single(t => t.Name == "contracts");
        Assert.Single(contracts.Rows);
        Assert.Contains("FileHashHex", contracts.Columns);
        Assert.Single(tables.Single(t => t.Name == "contract-copies").Rows);
    }
}
