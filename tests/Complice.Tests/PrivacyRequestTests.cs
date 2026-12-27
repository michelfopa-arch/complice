using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Complaints;
using Complice.Core.Data;
using Complice.Core.Privacy;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>When a request about personal information is due, and what the weekly reminder says (roadmap #92). No database.</summary>
public class PrivacyRequestStatusTests
{
    private static readonly DateOnly Received = new(2026, 11, 20);

    private static PrivacyRequest Request(DateOnly? answered = null) => new()
    {
        PrivacyRequestId = 1, Reference = "File request", RequesterKind = "staff", RequestKind = "see",
        ReceivedOn = Received.ToDateTime(TimeOnly.MinValue), AnsweredOn = answered?.ToDateTime(TimeOnly.MinValue), Answer = answered is null ? null : "granted",
    };

    [Theory]
    [InlineData(0, PrivacyRequestStatus.Open)]
    [InlineData(22, PrivacyRequestStatus.Open)]
    [InlineData(23, PrivacyRequestStatus.DueSoon)]
    [InlineData(29, PrivacyRequestStatus.DueSoon)]
    [InlineData(30, PrivacyRequestStatus.DueSoon)]
    [InlineData(31, PrivacyRequestStatus.Late)]
    public void A_request_is_due_on_the_30th_day_and_late_the_day_after(int day, PrivacyRequestStatus expected)
    {
        Assert.Equal(new DateOnly(2026, 12, 20), Request().DueOn);
        Assert.Equal(expected, Request().StatusOn(Received.AddDays(day)));
    }

    [Fact]
    public void An_answered_request_is_never_late() =>
        Assert.Equal(PrivacyRequestStatus.Answered, Request(Received.AddDays(40)).StatusOn(Received.AddDays(100)));

    [Fact]
    public void An_answer_after_the_30th_day_still_shows_it_was_late()
    {
        Assert.False(Request(Received.AddDays(30)).AnsweredLate);
        Assert.True(Request(Received.AddDays(31)).AnsweredLate);
        Assert.False(Request().AnsweredLate);
    }

    [Fact]
    public void The_weekly_reminder_counts_open_requests_for_the_owner_only()
    {
        var digest = ReminderDigest.Build([], [], Received) with { PrivacyRequests = [Request()], Complaints = [new ComplaintCase { Reference = "C" }] };
        Assert.Equal(2, digest.ItemCount);
        Assert.False(digest.ForRole(UserRoles.Owner).IsEmpty);
        Assert.True(digest.ForRole("manager").IsEmpty);   // neither a complaint nor a request
    }

    [Theory]
    [InlineData("SharedResource.resx", "en", "File request: answer by December 20", "File request: late, no answer recorded by December 20")]
    [InlineData("SharedResource.fr.resx", "fr", "File request\u00a0: répondre au plus tard le 20 décembre", "File request\u00a0: en retard, aucune réponse notée au 20 décembre")]
    public void The_reminder_says_the_date_in_both_languages(string file, string language, string open, string late)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        var web = Path.Combine(dir!.FullName, "src", "Complice.Web");
        var texts = XDocument.Load(Path.Combine(web, "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
        var culture = new CultureInfo(language);
        var date = language == "fr" ? "20 décembre" : "December 20";
        Assert.Equal(open, TextFormat.Format(texts["ReminderPrivacyRequestItem"], ["File request", date], culture, culture));
        Assert.Equal(late, TextFormat.Format(texts["ReminderPrivacyRequestLate"], ["File request", date], culture, culture));

        Assert.Contains("Add(\"ReminderPrivacyRequests\"", File.ReadAllText(Path.Combine(web, "Reminders", "ReminderEmailText.cs")));
        var service = File.ReadAllText(Path.Combine(web, "Reminders", "ReminderService.cs"));
        Assert.Contains("await privacyRequests.ListOpenAsync(", service);
        Assert.Contains("digest.ForRole(r.Role)", service);
    }
}

/// <summary>The list in the database, for new test businesses each time: Québec only, owner only, dates checked.</summary>
public class PrivacyRequestDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PrivacyRequestData _requests = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];
    private int _ownerId;
    private int _managerId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_ownerId, _tenantId) = await BusinessAsync("owner", "QC");
        await using var connection = await Connections.OpenAsync();
        _managerId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, TenantId, Role) OUTPUT inserted.UserId VALUES (@Email, @TenantId, 'manager')",
            new { Email = Email("manager"), TenantId = _tenantId });
        _users.Add(_managerId);
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name, string province)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        _users.Add(userId);
        var answers = new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["subcontractors"] = "no",
        };
        if (province == "QC") answers["payroll_2m"] = "no";
        else (answers["ai_hiring"], answers["vehicles_equipment"]) = ("no", "no");
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, province, $"Request Test {name}", "fr", answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.AppUser SET TenantId = NULL WHERE UserId IN @Users", new { Users = _users });
        foreach (var tenantId in _tenants)
        {
            await connection.ExecuteAsync("""
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.PrivacyRequest WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = _users });
    }

    private async Task<int> RecordAsync(DateOnly received, string reference = "Dossier") =>
        (await _requests.SaveAsync(_tenantId, _ownerId, null, reference, "staff", "see", received)).PrivacyRequestId!.Value;

    [Fact]
    public async Task The_owner_records_a_request_answers_it_opens_it_again_and_deletes_it()
    {
        var id = await RecordAsync(Today.AddDays(-10), "  Dossier, mars ");
        var listed = Assert.Single(await _requests.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("Dossier, mars", "staff", "see", true, Today.AddDays(20)), (listed.Reference, listed.RequesterKind, listed.RequestKind, listed.IsOpen, listed.DueOn));
        Assert.Equal(id, Assert.Single(await _requests.ListOpenAsync(_tenantId)).PrivacyRequestId);

        Assert.Equal(SavePrivacyRequestStatus.Saved, (await _requests.AnswerAsync(_tenantId, _ownerId, id, null, "", "Asked to make it clear")).Status);
        Assert.True(Assert.Single(await _requests.ListAsync(_tenantId, _ownerId)).IsOpen);   // a note alone keeps it open

        Assert.Equal(SavePrivacyRequestStatus.Saved, (await _requests.AnswerAsync(_tenantId, _ownerId, id, Today, "partly", " Another person's data removed ")).Status);
        listed = Assert.Single(await _requests.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("partly", "Another person's data removed", false), (listed.Answer, listed.Notes, listed.IsOpen));
        Assert.Empty(await _requests.ListOpenAsync(_tenantId));

        // Correcting the request keeps its answer.
        Assert.Equal(SavePrivacyRequestStatus.Saved, (await _requests.SaveAsync(_tenantId, _ownerId, id, "Dossier", "former_staff", "copy", Today.AddDays(-9))).Status);
        listed = Assert.Single(await _requests.ListAsync(_tenantId, _ownerId));
        Assert.Equal(("former_staff", "copy", "partly"), (listed.RequesterKind, listed.RequestKind, listed.Answer));

        Assert.Equal(SavePrivacyRequestStatus.Saved, (await _requests.AnswerAsync(_tenantId, _ownerId, id, null, null, null)).Status);
        Assert.True(Assert.Single(await _requests.ListAsync(_tenantId, _ownerId)).IsOpen);

        Assert.True(await _requests.DeleteAsync(_tenantId, _ownerId, id));
        Assert.False(await _requests.DeleteAsync(_tenantId, _ownerId, id));
        Assert.Empty(await _requests.ListAsync(_tenantId, _ownerId));
    }

    [Fact]
    public async Task Open_requests_come_first_the_soonest_to_answer_at_the_top()
    {
        var answered = await RecordAsync(Today.AddDays(-40), "Answered");
        await _requests.AnswerAsync(_tenantId, _ownerId, answered, Today.AddDays(-20), "granted", null);
        await RecordAsync(Today, "New");
        await RecordAsync(Today.AddDays(-31), "Late");
        Assert.Equal(["Late", "New", "Answered"], (await _requests.ListAsync(_tenantId, _ownerId)).Select(r => r.Reference));
    }

    [Fact]
    public async Task Incomplete_or_impossible_entries_are_refused()
    {
        async Task<SavePrivacyRequestStatus> Save(string? reference, string? who, string? kind, DateOnly? received) =>
            (await _requests.SaveAsync(_tenantId, _ownerId, null, reference, who, kind, received)).Status;
        Assert.Equal(SavePrivacyRequestStatus.ReferenceRequired, await Save(" ", "staff", "see", Today));
        Assert.Equal(SavePrivacyRequestStatus.KindRequired, await Save("A", null, "see", Today));
        Assert.Equal(SavePrivacyRequestStatus.KindRequired, await Save("A", "staff", "erase", Today));
        Assert.Equal(SavePrivacyRequestStatus.DatesInvalid, await Save("A", "staff", "see", Today.AddDays(1)));
        Assert.Equal(SavePrivacyRequestStatus.DatesInvalid, await Save("A", "staff", "see", null));
        Assert.Empty(await _requests.ListAsync(_tenantId, _ownerId));

        var id = await RecordAsync(Today.AddDays(-5));
        async Task<SavePrivacyRequestStatus> Answer(DateOnly? on, string? answer) =>
            (await _requests.AnswerAsync(_tenantId, _ownerId, id, on, answer, null)).Status;
        Assert.Equal(SavePrivacyRequestStatus.AnswerIncomplete, await Answer(Today, null));
        Assert.Equal(SavePrivacyRequestStatus.AnswerIncomplete, await Answer(null, "refused"));
        Assert.Equal(SavePrivacyRequestStatus.DatesInvalid, await Answer(Today.AddDays(-6), "refused"));
        Assert.Equal(SavePrivacyRequestStatus.DatesInvalid, await Answer(Today.AddDays(1), "refused"));
        Assert.Equal(SavePrivacyRequestStatus.Saved, await Answer(Today.AddDays(-3), "refused"));
        // The date received cannot move after the answer.
        Assert.Equal(SavePrivacyRequestStatus.DatesInvalid, (await _requests.SaveAsync(_tenantId, _ownerId, id, "A", "staff", "see", Today)).Status);
    }

    [Fact]
    public async Task A_manager_neither_sees_nor_changes_the_list()
    {
        var id = await RecordAsync(Today);
        Assert.Empty(await _requests.ListAsync(_tenantId, _managerId));
        Assert.Equal(SavePrivacyRequestStatus.OwnerRequired, (await _requests.SaveAsync(_tenantId, _managerId, null, "B", "staff", "see", Today)).Status);
        Assert.Equal(SavePrivacyRequestStatus.OwnerRequired, (await _requests.SaveAsync(_tenantId, _managerId, id, "B", "staff", "see", Today)).Status);
        Assert.Equal(SavePrivacyRequestStatus.OwnerRequired, (await _requests.AnswerAsync(_tenantId, _managerId, id, Today, "granted", null)).Status);
        Assert.False(await _requests.DeleteAsync(_tenantId, _managerId, id));
        Assert.True(Assert.Single(await _requests.ListAsync(_tenantId, _ownerId)).IsOpen);
    }

    [Fact]
    public async Task One_business_never_sees_or_changes_another_business_requests()
    {
        var (otherOwner, otherTenant) = await BusinessAsync("other", "QC");
        var id = await RecordAsync(Today, "Mine");

        Assert.Empty(await _requests.ListAsync(otherTenant, otherOwner));
        Assert.Empty(await _requests.ListOpenAsync(otherTenant));
        Assert.Equal(SavePrivacyRequestStatus.NotFound, (await _requests.SaveAsync(otherTenant, otherOwner, id, "Theirs", "staff", "see", Today)).Status);
        Assert.Equal(SavePrivacyRequestStatus.NotFound, (await _requests.AnswerAsync(otherTenant, otherOwner, id, Today, "refused", null)).Status);
        Assert.False(await _requests.DeleteAsync(otherTenant, otherOwner, id));
        // This business's id with another business's owner.
        Assert.Equal(SavePrivacyRequestStatus.OwnerRequired, (await _requests.SaveAsync(_tenantId, otherOwner, id, "Theirs", "staff", "see", Today)).Status);

        // Row-Level Security under the procedures: the other business's connection sees no row, whatever the query.
        await using var connection = await Connections.OpenForTenantAsync(otherTenant);
        Assert.Equal(0, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.PrivacyRequest WHERE PrivacyRequestId = @id", new { id }));
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => connection.ExecuteAsync(
            "INSERT tenant.PrivacyRequest (TenantId, Reference, RequesterKind, RequestKind, ReceivedOn, CreatedByUserId) VALUES (@TenantId, N'x', 'staff', 'see', '2026-01-01', @User)",
            new { TenantId = _tenantId, User = otherOwner }));
        Assert.Equal("Mine", Assert.Single(await _requests.ListAsync(_tenantId, _ownerId)).Reference);
    }

    [Fact]
    public async Task An_Ontario_business_is_refused()
    {
        var (owner, tenant) = await BusinessAsync("ontario", "ON");
        Assert.Equal(SavePrivacyRequestStatus.QuebecOnly, (await _requests.SaveAsync(tenant, owner, null, "A", "staff", "see", Today)).Status);
        Assert.Empty(await _requests.ListAsync(tenant, owner));
    }

    [Fact]
    public async Task The_list_is_in_the_export_and_goes_with_a_closed_business()
    {
        var id = await RecordAsync(Today.AddDays(-2), "Exported");
        await _requests.AnswerAsync(_tenantId, _ownerId, id, Today, "refused", "Reason");
        var account = new AccountData(Connections);
        var table = (await account.ExportBusinessAsync(_tenantId)).Single(t => t.Name == "privacy-requests");
        var row = Assert.Single(table.Rows);
        object? Cell(string column) => row[table.Columns.ToList().IndexOf(column)];
        Assert.Equal(("Exported", "refused", "Reason"), ((string)Cell("Reference")!, (string)Cell("Answer")!, (string)Cell("Notes")!));

        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@Id, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()))", new { Id = _tenantId });
        await account.PurgeBusinessAsync(_tenantId);
        await using var after = await Connections.OpenForTenantAsync(_tenantId);
        Assert.Equal(0, await after.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.PrivacyRequest WHERE TenantId = @Id", new { Id = _tenantId }));
        Assert.Equal(0, await after.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.Tenant WHERE TenantId = @Id", new { Id = _tenantId }));
    }
}
