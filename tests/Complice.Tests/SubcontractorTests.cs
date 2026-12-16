using System.Text;
using System.Text.RegularExpressions;
using Complice.Core.Binder;
using Complice.Core.Data;
using Complice.Core.Reminders;
using Complice.Core.Subcontractors;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Subcontractor documents (roadmap #101): the kinds per province, the WSIB expiry, the status. No database.</summary>
public class SubcontractorRuleTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);

    private static SubcontractorDocument Doc(int id, int sub, string code, DateOnly obtained, DateOnly? expires = null, string? label = null) => new()
    {
        ContractorDocumentId = id, ContractorId = sub, DocTypeCode = code, Label = label,
        ObtainedOn = obtained.ToDateTime(TimeOnly.MinValue), ExpiresOn = expires?.ToDateTime(TimeOnly.MinValue),
    };

    [Fact]
    public void Each_province_gets_only_its_own_documents_and_official_links()
    {
        // The official kind first, then the kinds the owner chooses to keep (roadmap #104); Revenu Québec's in Québec only.
        Assert.Equal(["cnesst_attestation", "rq_attestation", "liability_insurance", "licence", "other"], SubcontractorDocuments.For("QC").Select(k => k.Code));
        Assert.Equal(["wsib_clearance", "liability_insurance", "licence", "other"], SubcontractorDocuments.For("ON").Select(k => k.Code));
        Assert.Equal(["liability_insurance", "licence", "other"], SubcontractorDocuments.Optional("ON").Select(k => k.Code));
        Assert.Equal(["rq_attestation", "liability_insurance", "licence", "other"], SubcontractorDocuments.Optional("QC").Select(k => k.Code));
        foreach (var kind in SubcontractorDocuments.For("QC"))
            foreach (var url in new[] { kind.LinkEn, kind.LinkFr, kind.SourceEn, kind.SourceFr }.OfType<string>())
                Assert.Matches(@"^https://www\.(cnesst\.gouv\.qc\.ca|revenuquebec\.ca/fr/)", url);   // never an Ontario source
        foreach (var url in SubcontractorDocuments.For("ON").SelectMany(k => new[] { k.LinkEn, k.LinkFr, k.SourceEn, k.SourceFr }).OfType<string>())
            Assert.Matches(@"^https://(www|clearances)\.wsib\.ca/", url);
        Assert.Contains("lang=fr", SubcontractorDocuments.Find("wsib_clearance")!.LinkFr);
        // Only Revenu Québec's page backs a statement among the optional kinds; the others make none and link nowhere.
        Assert.Equal(SubcontractorDocuments.RqAttestationPage, SubcontractorDocuments.Find("rq_attestation")!.Source("en"));
        Assert.All(new[] { "liability_insurance", "licence", "other" }.Select(c => SubcontractorDocuments.Find(c)!),
            k => Assert.Equal((null, null, null, null), (k.LinkEn, k.LinkFr, k.SourceEn, k.SourceFr)));
        Assert.True(SubcontractorDocuments.Find("other")!.NeedsLabel);
        Assert.All(SubcontractorDocuments.Kinds.Where(k => k.IsOptional), k => Assert.Null(SubcontractorDocuments.DefaultExpiry(k.Code, Today)));
    }

    [Fact]
    public void Only_an_other_document_keeps_a_name_trimmed_to_100_characters()
    {
        Assert.Equal("Bond", SubcontractorDocuments.CleanLabel("other", "  Bond "));
        Assert.Null(SubcontractorDocuments.CleanLabel("other", "   "));
        Assert.Null(SubcontractorDocuments.CleanLabel("licence", "RBQ"));
        Assert.Equal(100, SubcontractorDocuments.CleanLabel("other", new string('x', 150))!.Length);
    }

    [Fact]
    public void An_optional_kind_shows_and_counts_only_once_a_document_is_on_file_and_other_documents_go_by_name()
    {
        var subs = new[] { new Subcontractor { ContractorId = 1, Name = "Ann Cleaning" }, new Subcontractor { ContractorId = 2, Name = "Bo Snow" } };
        var docs = new[]
        {
            Doc(1, 1, "liability_insurance", Today.AddDays(-300), Today.AddDays(-1)),
            Doc(2, 1, "other", Today.AddDays(-10), label: "Bond"),
            Doc(3, 1, "other", Today.AddDays(-5), Today.AddDays(10), label: "Site safety card"),
            Doc(4, 1, "other", Today.AddDays(-2), label: "bond"),
            Doc(5, 1, "rq_attestation", Today),   // a Québec kind in an Ontario list: never shown there
        };
        var snapshot = new SubcontractorSnapshot(SubcontractorDocuments.Status("ON", subs, docs, Today));

        var ann = snapshot.Rows[0].Kinds;
        Assert.Equal(["wsib_clearance", "liability_insurance", "other", "other"], ann.Select(k => k.Kind.Code));
        Assert.Equal([SubcontractorDocState.Missing, SubcontractorDocState.Expired, SubcontractorDocState.Valid, SubcontractorDocState.ExpiringSoon], ann.Select(k => k.State));
        Assert.Equal([null, null, "bond", "Site safety card"], ann.Select(k => k.Label));
        Assert.Equal((4, 2), (ann[2].Latest!.ContractorDocumentId, ann[2].Documents.Count));   // same name, any case: one entry
        Assert.Equal(["wsib_clearance"], snapshot.Rows[1].Kinds.Select(k => k.Kind.Code));   // nothing on file: the official kind only
        Assert.Equal((1, 1), (snapshot.Expired, snapshot.ExpiringSoon));

        var quebec = SubcontractorDocuments.Status("QC", subs, docs, Today)[0].Kinds;
        Assert.Equal(["cnesst_attestation", "rq_attestation", "liability_insurance", "other", "other"], quebec.Select(k => k.Kind.Code));
        Assert.Equal(SubcontractorDocState.Valid, quebec[1].State);   // no expiry typed: on file
    }

    [Fact]
    public void Only_the_wsib_clearance_gets_an_expiry_the_earlier_of_90_days_and_the_next_quarterly_20th()
    {
        Assert.Null(SubcontractorDocuments.DefaultExpiry("cnesst_attestation", Today));
        Assert.Equal(new DateOnly(2027, 2, 20), SubcontractorDocuments.DefaultExpiry("wsib_clearance", Today));
        Assert.Equal(new DateOnly(2026, 5, 20), SubcontractorDocuments.DefaultExpiry("wsib_clearance", new DateOnly(2026, 2, 20)));   // on the 20th: the next one
        Assert.Equal(new DateOnly(2026, 2, 20), SubcontractorDocuments.DefaultExpiry("wsib_clearance", new DateOnly(2026, 1, 1)));
        Assert.Equal(new DateOnly(2026, 11, 19), SubcontractorDocuments.DefaultExpiry("wsib_clearance", new DateOnly(2026, 8, 21)));   // 90 days come first
        // Never more than 90 days, every day of two years.
        for (var day = new DateOnly(2026, 1, 1); day < new DateOnly(2028, 1, 1); day = day.AddDays(1))
        {
            var end = SubcontractorDocuments.DefaultExpiry("wsib_clearance", day)!.Value;
            Assert.InRange(end.DayNumber - day.DayNumber, 1, 90);
        }
    }

    [Fact]
    public void A_document_is_valid_expiring_expired_or_missing_by_its_dates()
    {
        Assert.Equal(SubcontractorDocState.Missing, SubcontractorDocuments.State(null, Today));
        Assert.Equal(SubcontractorDocState.Valid, SubcontractorDocuments.State(Doc(1, 1, "cnesst_attestation", Today.AddYears(-2)), Today));
        Assert.Equal(SubcontractorDocState.Valid, SubcontractorDocuments.State(Doc(1, 1, "wsib_clearance", Today, Today.AddDays(31)), Today));
        Assert.Equal(SubcontractorDocState.ExpiringSoon, SubcontractorDocuments.State(Doc(1, 1, "wsib_clearance", Today, Today.AddDays(30)), Today));
        Assert.Equal(SubcontractorDocState.Expired, SubcontractorDocuments.State(Doc(1, 1, "wsib_clearance", Today.AddDays(-90), Today), Today));
    }

    [Fact]
    public void The_latest_document_of_a_kind_counts_and_the_dashboard_ignores_missing_ones()
    {
        var subs = new[] { new Subcontractor { ContractorId = 1, Name = "Ann Cleaning" }, new Subcontractor { ContractorId = 2, Name = "Bo Snow" } };
        var docs = new[]
        {
            Doc(1, 1, "wsib_clearance", Today.AddDays(-100), Today.AddDays(-10)),
            Doc(2, 1, "wsib_clearance", Today.AddDays(-5), Today.AddDays(20)),
        };
        var snapshot = new SubcontractorSnapshot(SubcontractorDocuments.Status("ON", subs, docs, Today));

        var ann = Assert.Single(snapshot.Rows[0].Kinds);
        Assert.Equal((2, SubcontractorDocState.ExpiringSoon, 2), (ann.Latest!.ContractorDocumentId, ann.State, ann.Documents.Count));
        Assert.Equal(SubcontractorDocState.Missing, Assert.Single(snapshot.Rows[1].Kinds).State);
        Assert.Equal((0, 1, true), (snapshot.Expired, snapshot.ExpiringSoon, snapshot.NeedsAttention));
        Assert.False(new SubcontractorSnapshot(SubcontractorDocuments.Status("ON", subs, [], Today)).NeedsAttention);
    }
}

/// <summary>The binder's subcontractor section (roadmap #101).</summary>
public class SubcontractorBinderTests
{
    private static readonly BinderLabels Labels = new()
    {
        Title = "Binder", Obligations = "Obligations", ColStatus = "Status", ColExpires = "Expires", Subcontractors = "Subcontractors",
        SubcontractorsIntro = "Documents recorded.", ColDocument = "Document", ColObtained = "Obtained", Page = "Page", Of = "of",
    };

    private static int PageCount(byte[] pdf) => Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page(?![s\w])").Count;

    [Fact]
    public void Prints_each_subcontractor_with_its_documents_on_their_own_page()
    {
        var subs = new[]
        {
            new BinderSubcontractor("Ann Cleaning",
            [
                new BinderSubcontractorRow("WSIB clearance certificate", true, "Not expired", "1 December 2026", "20 February 2027"),
                new BinderSubcontractorRow("WSIB clearance certificate", true, "Earlier document", "1 September 2026", "20 November 2026", IsEarlier: true),
            ]),
            new BinderSubcontractor("Bo Snow", [new BinderSubcontractorRow("WSIB clearance certificate", false, "No document", null, null)]),
        };

        var without = BinderDocument.Generate(new BinderContent("Café", "Ontario", Labels, [], []));
        var with = BinderDocument.Generate(new BinderContent("Café", "Ontario", Labels, [], [], Subcontractors: subs));

        Assert.Equal(PageCount(without) + 1, PageCount(with));
        Assert.Equal(PageCount(without), PageCount(BinderDocument.Generate(new BinderContent("Café", "Ontario", Labels, [], [], Subcontractors: []))));
    }
}

/// <summary>Subcontractors and their documents in the database, for a new test business each time.</summary>
public class SubcontractorDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly SubcontractorData _data = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<(int UserId, int TenantId)> _businesses = [];

    private async Task<(int UserId, int TenantId)> BusinessAsync(string province)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"sub-{_businesses.Count}-{_suffix}@test.complice.local" });
        var answers = province == "QC"
            ? new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "yes" }
            : new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "yes" };
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, province, "Subcontractor Test", "en", answers)).User!.TenantId!.Value;
        _businesses.Add((userId, tenantId));
        return (userId, tenantId);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var (userId, tenantId) in _businesses)
        {
            await using var connection = await Connections.OpenAsync();
            await connection.ExecuteAsync("""
                DELETE FROM ops.EmailOutbox WHERE ToAddress IN (SELECT Email FROM auth.AppUser WHERE UserId = @UserId);
                UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
                DELETE FROM ops.ContractorReminder WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.ContractorDocument WHERE TenantId = @TenantId;
                DELETE FROM tenant.Contractor WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { UserId = userId, TenantId = tenantId });
        }
    }

    private async Task<int> SubcontractorAsync(int userId, int tenantId, string name = "Ann Cleaning") =>
        (await _data.AddAsync(tenantId, userId, name, "ann@example.com", "123456")).Id!.Value;

    private async Task<SubcontractorResult> DocAsync(int userId, int tenantId, int sub, string code, DateOnly obtained, DateOnly? expires = null, SubcontractorFile? file = null) =>
        await _data.AddDocumentAsync(tenantId, userId, new NewSubcontractorDocument(sub, code, obtained, expires, file));

    private static async Task<List<string>> JournalAsync(int tenantId)
    {
        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        return (await connection.QueryAsync<string>(
            "SELECT Action + ' ' + ISNULL(Detail, '') FROM tenant.ActivityLog WHERE TenantId = @TenantId AND Action LIKE 'contractor.%' ORDER BY Seq",
            new { TenantId = tenantId })).AsList();
    }

    [Fact]
    public async Task A_document_is_added_replaced_and_removed_with_a_journal_entry_each()
    {
        var (user, tenant) = await BusinessAsync("ON");
        var sub = await SubcontractorAsync(user, tenant);
        var file = new SubcontractorFile($"tenants/{Guid.NewGuid():N}/subcontractors/a.pdf", "clearance.pdf", "application/pdf");

        var first = await DocAsync(user, tenant, sub, "wsib_clearance", Today.AddDays(-80), Today.AddDays(5), file);
        Assert.Equal((SubcontractorResultStatus.Saved, false), (first.Status, first.Replaced));
        var second = await DocAsync(user, tenant, sub, "wsib_clearance", Today, Today.AddDays(60));
        Assert.Equal((SubcontractorResultStatus.Saved, true), (second.Status, second.Replaced));

        var snapshot = await _data.SnapshotAsync(tenant, "ON", Today);
        var kind = Assert.Single(Assert.Single(snapshot.Rows).Kinds);
        Assert.Equal((second.Id, SubcontractorDocState.Valid, 2), (kind.Latest!.ContractorDocumentId, kind.State, kind.Documents.Count));
        Assert.Equal(file, await _data.GetFileAsync(tenant, first.Id!.Value));

        Assert.True(await _data.RemoveDocumentAsync(tenant, user, second.Id!.Value));
        Assert.False(await _data.RemoveDocumentAsync(tenant, user, second.Id!.Value));
        kind = Assert.Single(Assert.Single((await _data.SnapshotAsync(tenant, "ON", Today)).Rows).Kinds);
        Assert.Equal((first.Id, SubcontractorDocState.ExpiringSoon), (kind.Latest!.ContractorDocumentId, kind.State));

        Assert.Equal(
            [$"contractor.document_added wsib_clearance {Today.AddDays(-80):yyyy-MM-dd} {Today.AddDays(5):yyyy-MM-dd}",
             $"contractor.document_replaced wsib_clearance {Today:yyyy-MM-dd} {Today.AddDays(60):yyyy-MM-dd}",
             "contractor.document_removed wsib_clearance"],
            await JournalAsync(tenant));
    }

    [Fact]
    public async Task Documents_of_another_province_and_bad_dates_are_refused()
    {
        var (user, tenant) = await BusinessAsync("QC");
        var sub = await SubcontractorAsync(user, tenant);
        Assert.Equal(SubcontractorResultStatus.InvalidKind, (await DocAsync(user, tenant, sub, "wsib_clearance", Today)).Status);
        Assert.Equal(SubcontractorResultStatus.InvalidDate, (await DocAsync(user, tenant, sub, "cnesst_attestation", Today.AddDays(1))).Status);
        Assert.Equal(SubcontractorResultStatus.InvalidExpiry, (await DocAsync(user, tenant, sub, "cnesst_attestation", Today, Today)).Status);
        Assert.Equal(SubcontractorResultStatus.Saved, (await DocAsync(user, tenant, sub, "cnesst_attestation", Today)).Status);
        Assert.Equal(SubcontractorResultStatus.NameRequired, (await _data.AddAsync(tenant, user, "  ", null, null)).Status);

        var row = Assert.Single((await _data.SnapshotAsync(tenant, "QC", Today)).Rows);
        Assert.Equal([SubcontractorDocState.Valid], row.Kinds.Select(k => k.State));
        Assert.Equal(("ann@example.com", "123456"), (row.Subcontractor.ContactEmail, row.Subcontractor.AccountNumber));
    }

    [Fact]
    public async Task Optional_documents_are_kept_in_their_province_and_other_ones_need_a_name()
    {
        var (qcUser, qc) = await BusinessAsync("QC");
        var (onUser, on) = await BusinessAsync("ON");
        var qcSub = await SubcontractorAsync(qcUser, qc);
        var onSub = await SubcontractorAsync(onUser, on);

        Assert.Equal(SubcontractorResultStatus.Saved, (await DocAsync(qcUser, qc, qcSub, "rq_attestation", Today)).Status);
        Assert.Equal(SubcontractorResultStatus.InvalidKind, (await DocAsync(onUser, on, onSub, "rq_attestation", Today)).Status);   // Québec only
        foreach (var code in new[] { "liability_insurance", "licence" })
        {
            Assert.Equal(SubcontractorResultStatus.Saved, (await DocAsync(qcUser, qc, qcSub, code, Today, Today.AddDays(200))).Status);
            Assert.Equal(SubcontractorResultStatus.Saved, (await DocAsync(onUser, on, onSub, code, Today)).Status);
        }
        Assert.Equal(SubcontractorResultStatus.InvalidKind, (await _data.AddDocumentAsync(on, onUser, new NewSubcontractorDocument(onSub, "other", Today, null, null, "  "))).Status);
        Assert.Equal(SubcontractorResultStatus.InvalidKind, (await DocAsync(onUser, on, onSub, "bond", Today)).Status);

        // An "other" document replaces only an earlier one of the same name; another kind never keeps a name.
        var bond = await _data.AddDocumentAsync(on, onUser, new NewSubcontractorDocument(onSub, "other", Today.AddDays(-30), null, null, "Bond"));
        var card = await _data.AddDocumentAsync(on, onUser, new NewSubcontractorDocument(onSub, "other", Today, Today.AddDays(5), null, "Site safety card"));
        var bond2 = await _data.AddDocumentAsync(on, onUser, new NewSubcontractorDocument(onSub, "other", Today, null, null, " Bond "));
        var licence = await _data.AddDocumentAsync(on, onUser, new NewSubcontractorDocument(onSub, "licence", Today, null, null, "ignored"));
        Assert.Equal((false, false, true, true), (bond.Replaced, card.Replaced, bond2.Replaced, licence.Replaced));

        var (_, documents) = await _data.ListAsync(on);
        Assert.Equal(["Bond", "Bond", "Site safety card"], documents.Where(d => d.DocTypeCode == "other").Select(d => d.Label!).Order());
        Assert.All(documents.Where(d => d.DocTypeCode != "other"), d => Assert.Null(d.Label));
        var kinds = Assert.Single((await _data.SnapshotAsync(on, "ON", Today)).Rows).Kinds;
        Assert.Equal(["wsib_clearance", "liability_insurance", "licence", "other", "other"], kinds.Select(k => k.Kind.Code));
        Assert.Contains($"contractor.document_replaced other Bond {Today:yyyy-MM-dd}", await JournalAsync(on));

        // The reminder goes for an optional document with an expiry date, with its name.
        var item = Assert.Single((await _data.NextReminderAsync(on, Today)).Items);
        Assert.Equal((card.Id!.Value, "other", "Site safety card"), (item.ContractorDocumentId, item.DocTypeCode, item.Label));

        // The table refuses an "other" document with no name, and a name on another kind.
        await using var connection = await Connections.OpenForTenantAsync(on);
        foreach (var (code, label) in new[] { ("other", (string?)null), ("licence", "x") })
            await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => connection.ExecuteAsync(
                "INSERT INTO tenant.ContractorDocument (TenantId, ContractorId, DocTypeCode, Label, ObtainedOn, RecordedByUserId) VALUES (@On, @Sub, @Code, @Label, @Today, @User)",
                new { On = on, Sub = onSub, Code = code, Label = label, Today = Today.ToDateTime(TimeOnly.MinValue), User = onUser }));
    }

    [Fact]
    public async Task A_business_never_sees_or_changes_another_business_subcontractors()
    {
        var (userA, tenantA) = await BusinessAsync("ON");
        var (userB, tenantB) = await BusinessAsync("ON");
        var subB = await SubcontractorAsync(userB, tenantB);
        var docB = (await DocAsync(userB, tenantB, subB, "wsib_clearance", Today, Today.AddDays(60),
            new SubcontractorFile($"tenants/{Guid.NewGuid():N}/subcontractors/b.pdf", "b.pdf", "application/pdf"))).Id!.Value;

        Assert.Empty((await _data.ListAsync(tenantA)).Subcontractors);
        Assert.Null(await _data.GetFileAsync(tenantA, docB));
        Assert.False(await _data.RemoveDocumentAsync(tenantA, userA, docB));
        Assert.False(await _data.RemoveAsync(tenantA, userA, subB));
        Assert.Equal(SubcontractorResultStatus.NotFound, (await DocAsync(userA, tenantA, subB, "wsib_clearance", Today)).Status);

        // Row-Level Security: A's connection sees none of B's rows, even naming them.
        await using (var connection = await Connections.OpenForTenantAsync(tenantA))
        {
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.ContractorDocument WHERE TenantId = @B", new { B = tenantB }));
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Contractor WHERE TenantId = @B", new { B = tenantB }));
        }
        Assert.Single((await _data.ListAsync(tenantB)).Documents);
    }

    [Fact]
    public async Task The_reminder_is_due_14_days_before_expiry_for_the_latest_document_only_and_goes_once()
    {
        var (user, tenant) = await BusinessAsync("ON");
        var sub = await SubcontractorAsync(user, tenant);
        var old = (await DocAsync(user, tenant, sub, "wsib_clearance", Today.AddDays(-80), Today.AddDays(3))).Id!.Value;
        Assert.Contains(tenant, await _data.ListRemindersDueAsync(Today));
        Assert.Equal([old], (await _data.NextReminderAsync(tenant, Today)).Items.Select(i => i.ContractorDocumentId));

        // A newer clearance replaces it: nothing is due until 14 days before the new one ends.
        var current = (await DocAsync(user, tenant, sub, "wsib_clearance", Today, Today.AddDays(40))).Id!.Value;
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today));
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(25)));
        var notice = await _data.NextReminderAsync(tenant, Today.AddDays(26));
        var item = Assert.Single(notice.Items);
        Assert.Equal((current, "Ann Cleaning", "wsib_clearance"), (item.ContractorDocumentId, item.ContractorName, item.DocTypeCode));
        Assert.Equal(("ON", true), (notice.Business!.JurisdictionCode, notice.Business.RemindersEnabled));

        // Recorded once with the owner's email; a second run finds it already done.
        string owner;
        await using (var connection = await Connections.OpenAsync())
            owner = await connection.QuerySingleAsync<string>("SELECT Email FROM auth.AppUser WHERE UserId = @UserId", new { UserId = user });
        var email = new ReminderEmail(owner, "Subject", "<p>Html</p>", "Text");
        Assert.Equal(1, await _data.RecordReminderAsync(tenant, "ON", [current], [email, email with { To = "someone-else@example.com" }]));
        Assert.Null(await _data.RecordReminderAsync(tenant, "ON", [current], [email]));
        Assert.Empty((await _data.NextReminderAsync(tenant, Today.AddDays(26))).Items);
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(26)));

        // Expired documents (past the final notice's days) and removed subcontractors are not reminded.
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(43)));
        var other = await SubcontractorAsync(user, tenant, "Bo Snow");
        await DocAsync(user, tenant, other, "wsib_clearance", Today, Today.AddDays(10));
        Assert.Contains(tenant, await _data.ListRemindersDueAsync(Today));
        Assert.True(await _data.RemoveAsync(tenant, user, other));
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today));
        Assert.DoesNotContain((await _data.SnapshotAsync(tenant, "ON", Today)).Rows, r => r.Subcontractor.Name == "Bo Snow");
    }

    private static async Task<ReminderEmail> OwnerEmailAsync(int userId)
    {
        await using var connection = await Connections.OpenAsync();
        var owner = await connection.QuerySingleAsync<string>("SELECT Email FROM auth.AppUser WHERE UserId = @UserId", new { UserId = userId });
        return new ReminderEmail(owner, "Subject", "<p>Html</p>", "Text");
    }

    [Fact]
    public async Task The_final_notice_goes_once_on_the_expiry_day_recorded_apart_from_the_14_day_reminder()
    {
        var (user, tenant) = await BusinessAsync("ON");
        var sub = await SubcontractorAsync(user, tenant);
        var licence = (await DocAsync(user, tenant, sub, "licence", Today, Today.AddDays(20))).Id!.Value;   // a new kind too
        var email = await OwnerEmailAsync(user);

        var soon = Assert.Single((await _data.NextReminderAsync(tenant, Today.AddDays(6))).Items);
        Assert.Equal((licence, SubcontractorDocuments.NoticeExpiring), (soon.ContractorDocumentId, soon.Notice));
        Assert.Equal(1, await _data.RecordReminderAsync(tenant, "ON", [licence], [email]));
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(19)));

        // The day it expires: the final notice, recorded on its own, once.
        Assert.Contains(tenant, await _data.ListRemindersDueAsync(Today.AddDays(20)));
        var final = Assert.Single((await _data.NextReminderAsync(tenant, Today.AddDays(20))).Items);
        Assert.Equal((licence, SubcontractorDocuments.NoticeExpired), (final.ContractorDocumentId, final.Notice));
        Assert.Null(await _data.RecordReminderAsync(tenant, "ON", [licence], [email]));   // the 14-day one is done
        Assert.Equal(1, await _data.RecordReminderAsync(tenant, "ON", [licence], [email], notice: SubcontractorDocuments.NoticeExpired));
        Assert.Null(await _data.RecordReminderAsync(tenant, "ON", [licence], [email], notice: SubcontractorDocuments.NoticeExpired));
        Assert.Empty((await _data.NextReminderAsync(tenant, Today.AddDays(20))).Items);
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(21)));
        await using (var connection = await Connections.OpenAsync())
            Assert.Equal(2, await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To AND Subject = 'Subject'", new { email.To }));
    }

    [Fact]
    public async Task A_missed_run_still_sends_the_final_notice_for_two_days_and_an_already_expired_document_gets_none()
    {
        var (user, tenant) = await BusinessAsync("ON");
        var sub = await SubcontractorAsync(user, tenant);
        var clearance = (await DocAsync(user, tenant, sub, "wsib_clearance", Today, Today.AddDays(30))).Id!.Value;
        Assert.Equal([clearance], (await _data.NextReminderAsync(tenant, Today.AddDays(32))).Items.Select(i => i.ContractorDocumentId));
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(33)));

        var (user2, tenant2) = await BusinessAsync("QC");
        var sub2 = await SubcontractorAsync(user2, tenant2);
        await DocAsync(user2, tenant2, sub2, "rq_attestation", Today.AddDays(-100), Today);   // entered on its end date
        await DocAsync(user2, tenant2, sub2, "other", Today.AddDays(-100), Today.AddDays(-1));
        Assert.DoesNotContain(tenant2, await _data.ListRemindersDueAsync(Today));
        Assert.Empty((await _data.NextReminderAsync(tenant2, Today)).Items);
    }

    [Fact]
    public async Task A_newer_document_of_the_same_kind_cancels_both_notices_of_the_earlier_one()
    {
        var (user, tenant) = await BusinessAsync("ON");
        var sub = await SubcontractorAsync(user, tenant);
        await _data.AddDocumentAsync(tenant, user, new NewSubcontractorDocument(sub, "other", Today.AddDays(-300), Today.AddDays(10), null, "Bond"));
        var card = (await _data.AddDocumentAsync(tenant, user, new NewSubcontractorDocument(sub, "other", Today, Today.AddDays(10), null, "Site card"))).Id!.Value;
        Assert.Equal(2, (await _data.NextReminderAsync(tenant, Today)).Items.Count);

        // A newer bond: the earlier one gets neither the 14-day reminder nor the final notice; the card, another name, still does.
        await _data.AddDocumentAsync(tenant, user, new NewSubcontractorDocument(sub, "other", Today, Today.AddDays(200), null, "bond"));
        Assert.Equal([card], (await _data.NextReminderAsync(tenant, Today)).Items.Select(i => i.ContractorDocumentId));
        Assert.Equal([(card, SubcontractorDocuments.NoticeExpired)],
            (await _data.NextReminderAsync(tenant, Today.AddDays(10))).Items.Select(i => (i.ContractorDocumentId, i.Notice)));
    }

    [Fact]
    public async Task After_the_trial_recording_needs_a_paid_plan()
    {
        var (user, tenant) = await BusinessAsync("QC");
        var sub = await SubcontractorAsync(user, tenant);
        await using (var connection = await Connections.OpenForTenantAsync(tenant))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId", new { TenantId = tenant });

        Assert.Equal(SubcontractorResultStatus.PlanRequired, (await DocAsync(user, tenant, sub, "cnesst_attestation", Today)).Status);
        Assert.Equal(SubcontractorResultStatus.PlanRequired, (await _data.AddAsync(tenant, user, "Bo Snow", null, null)).Status);
    }
}
