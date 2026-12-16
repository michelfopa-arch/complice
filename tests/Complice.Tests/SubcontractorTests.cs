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

    private static SubcontractorDocument Doc(int id, int sub, string code, DateOnly obtained, DateOnly? expires = null) => new()
    {
        ContractorDocumentId = id, ContractorId = sub, DocTypeCode = code,
        ObtainedOn = obtained.ToDateTime(TimeOnly.MinValue), ExpiresOn = expires?.ToDateTime(TimeOnly.MinValue),
    };

    [Fact]
    public void Each_province_gets_only_its_own_documents_and_official_links()
    {
        Assert.Equal(["cnesst_attestation"], SubcontractorDocuments.For("QC").Select(k => k.Code));
        Assert.Equal(["wsib_clearance"], SubcontractorDocuments.For("ON").Select(k => k.Code));
        foreach (var kind in SubcontractorDocuments.For("QC"))
            foreach (var url in new[] { kind.LinkEn, kind.LinkFr, kind.SourceEn, kind.SourceFr })
                Assert.Matches(@"^https://www\.(cnesst\.gouv\.qc\.ca)/", url);   // never an Ontario source
        foreach (var url in SubcontractorDocuments.For("ON").SelectMany(k => new[] { k.LinkEn, k.LinkFr, k.SourceEn, k.SourceFr }))
            Assert.Matches(@"^https://(www|clearances)\.wsib\.ca/", url);
        Assert.Contains("lang=fr", SubcontractorDocuments.Find("wsib_clearance")!.LinkFr);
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
        Assert.Equal(SubcontractorResultStatus.InvalidKind, (await DocAsync(user, tenant, sub, "rq_attestation", Today)).Status);   // left out until its page is read
        Assert.Equal(SubcontractorResultStatus.Saved, (await DocAsync(user, tenant, sub, "cnesst_attestation", Today)).Status);
        Assert.Equal(SubcontractorResultStatus.NameRequired, (await _data.AddAsync(tenant, user, "  ", null, null)).Status);

        var row = Assert.Single((await _data.SnapshotAsync(tenant, "QC", Today)).Rows);
        Assert.Equal([SubcontractorDocState.Valid], row.Kinds.Select(k => k.State));
        Assert.Equal(("ann@example.com", "123456"), (row.Subcontractor.ContactEmail, row.Subcontractor.AccountNumber));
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

        // Expired documents and removed subcontractors are not reminded.
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today.AddDays(40)));
        var other = await SubcontractorAsync(user, tenant, "Bo Snow");
        await DocAsync(user, tenant, other, "wsib_clearance", Today, Today.AddDays(10));
        Assert.Contains(tenant, await _data.ListRemindersDueAsync(Today));
        Assert.True(await _data.RemoveAsync(tenant, user, other));
        Assert.DoesNotContain(tenant, await _data.ListRemindersDueAsync(Today));
        Assert.DoesNotContain((await _data.SnapshotAsync(tenant, "ON", Today)).Rows, r => r.Subcontractor.Name == "Bo Snow");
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
