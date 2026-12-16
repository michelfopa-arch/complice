using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Roadmap #87, slices D and F: "Send all unsigned policies" to everyone from "Signatures by person", and for staff
/// without email one combined sign-off sheet per person, recorded in one action. A new test business each time.
/// </summary>
public class SendAllTests : IAsyncLifetime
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
    private readonly Dictionary<string, int> _policy = [];

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Send All Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        foreach (var code in new[] { "harassment_policy", "ohs_policy", "violence_policy" }) await AdoptAsync(code);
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

    private async Task<int> AdoptAsync(string code, string answer = "x")
    {
        var template = (await _policies.GetVersionAsync("ON", code))!;
        var id = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => answer), Today)).AdoptedPolicyId!.Value;
        _policy[code] = id;
        return id;
    }

    private async Task<int> AddAsync(string name, bool withEmail = true) =>
        (await _employees.SaveAsync(_tenantId, null, name, withEmail ? Email(name.ToLowerInvariant()) : null, "Clerk", "en")).EmployeeId!.Value;

    private static SignatureRequest Request(int employeeId) => new(employeeId, LoginCodes.GenerateLinkToken(), "Sign", "<p>link</p>", "link");

    /// <summary>"Send" on "Signatures by person", from a page shown at <paramref name="shownUtc"/>: no policy given, and
    /// people emailed since the page was shown are skipped (a double click sends nothing twice).</summary>
    private Task<int> SendAllAsync(int tenantId, DateTime shownUtc, params int[] people) =>
        _employees.RequestSignaturesAsync(tenantId, _userId, null, people.Select(Request), skipEmailedAfterUtc: shownUtc);

    /// <summary>Now in whole seconds, as the page gives it.</summary>
    private static DateTime PageShown() => new(DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond, DateTimeKind.Utc);

    private async Task<int> EmailsToAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email(name) });
    }

    private async Task<int> PaperRowsAsync(string where = "1 = 1")
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        return await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM tenant.PaperSignature WHERE TenantId = @TenantId AND {where}", new { TenantId = _tenantId });
    }

    [Fact]
    public async Task Signatures_by_person_lists_who_has_something_to_sign_with_their_policies_in_order()
    {
        var ana = await AddAsync("Ana");
        var marc = await AddAsync("Marc", withEmail: false);
        var gone = await AddAsync("Gone");
        await _employees.SetArchivedAsync(_tenantId, gone, true);
        var done = await AddAsync("Done", withEmail: false);
        foreach (var id in _policy.Values)
            Assert.Equal(SignatureActionStatus.Done, await _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(id, done, Today, "en", null)));

        var people = await _employees.PeopleToSignAsync(_tenantId);
        Assert.Equal(["Ana", "Marc"], people.Select(p => p.FullName));
        var first = people[0];
        Assert.Equal((ana, 3, (DateTime?)null, 0), (first.EmployeeId, first.Pending, first.LastEmailedUtc, first.Reminders));
        Assert.Equal(3, first.Policies.Count);
        var listOrder = (await _policies.InForceAsync(_tenantId)).Select(p => p.AdoptedPolicyId).OfType<int>().ToList();
        Assert.Equal(listOrder, first.Policies.Select(p => p.AdoptedPolicyId));   // the policies list's order
        Assert.All(first.Policies, p => Assert.False(string.IsNullOrEmpty(p.Title("fr"))));
        Assert.Null(people[1].Email);
        Assert.Equal(marc, people[1].EmployeeId);

        // Another business sees nobody.
        Assert.DoesNotContain(await _employees.PeopleToSignAsync(1), p => p.EmployeeId == ana || p.EmployeeId == marc);
    }

    [Fact]
    public async Task Send_all_emails_one_link_per_person_and_skips_who_cannot_or_need_not_be_asked()
    {
        var ana = await AddAsync("Ana");
        var ben = await AddAsync("Ben");
        var noEmail = await AddAsync("Cleo", withEmail: false);
        var archived = await AddAsync("Dora");
        await _employees.SetArchivedAsync(_tenantId, archived, true);
        var signedAll = await AddAsync("Eve");
        foreach (var id in _policy.Values)
            await _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(id, signedAll, Today, "en", null));

        // Ben was emailed yesterday: the page shows the date and leaves him unchecked; checked, he is sent again.
        await RequestAsync(ben);
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.SigningToken SET CreatedUtc = DATEADD(HOUR, -20, CreatedUtc) WHERE TenantId = @TenantId AND EmployeeId = @Ben",
                new { TenantId = _tenantId, Ben = ben });
        var benRow = (await _employees.PeopleToSignAsync(_tenantId)).Single(p => p.EmployeeId == ben);
        Assert.True(benRow.LastEmailedUtc < DateTime.UtcNow.AddHours(-19) && benRow.LastEmailedUtc > DateTime.UtcNow.AddHours(-24));

        var shown = PageShown().AddSeconds(-1);
        Assert.Equal(1, await SendAllAsync(_tenantId, shown, ana, noEmail, archived, signedAll));
        Assert.Equal(1, await EmailsToAsync("ana"));
        Assert.Equal(0, await EmailsToAsync("dora") + await EmailsToAsync("eve"));

        // One link for the three policies.
        await using (var connection = await Connections.OpenAsync())
        {
            var links = (await connection.QueryAsync<(int? AdoptedPolicyId, string Channel)>(
                "SELECT AdoptedPolicyId, Channel FROM auth.SigningToken WHERE TenantId = @TenantId AND EmployeeId = @Ana", new { TenantId = _tenantId, Ana = ana })).ToList();
            Assert.Equal((null, "email"), Assert.Single(links));
        }
        Assert.Equal(3, (await _employees.PeopleToSignAsync(_tenantId)).Single(p => p.EmployeeId == ana).Pending);

        // A second click on the same page sends nothing to Ana again; Ben, checked by hand, gets a new email.
        Assert.Equal(1, await SendAllAsync(_tenantId, shown, ana, ben));
        Assert.Equal(0, await SendAllAsync(_tenantId, shown, ana, ben));
        // On a page shown later, the owner can send Ana a new link on purpose.
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.SigningToken SET CreatedUtc = DATEADD(SECOND, -5, CreatedUtc) WHERE TenantId = @TenantId", new { TenantId = _tenantId });
        Assert.Equal(1, await SendAllAsync(_tenantId, PageShown().AddSeconds(-2), ana));
        Assert.Equal(2, await EmailsToAsync("ana"));
        Assert.Equal(2, await EmailsToAsync("ben"));
    }

    private async Task RequestAsync(int employeeId) =>
        await _employees.RequestSignaturesAsync(_tenantId, _userId, null, [Request(employeeId)]);

    [Fact]
    public async Task Send_all_ignores_people_of_another_business()
    {
        var ana = await AddAsync("Ana");
        Assert.Equal(0, await SendAllAsync(1, PageShown(), ana));
        Assert.Equal(0, await EmailsToAsync("ana"));
        await using var connection = await Connections.OpenAsync();
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM auth.SigningToken WHERE EmployeeId = @Ana", new { Ana = ana }));
    }

    [Fact]
    public async Task The_checklist_counts_the_people_reached_not_the_links()
    {
        var ana = await AddAsync("Ana");
        var marc = await AddAsync("Marc", withEmail: false);
        await RequestAsync(ana);
        await RequestAsync(ana);
        Assert.Equal(1, (await new ChecklistData(Connections).GetAsync(_tenantId))!.SignatureRequests);
        await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, marc, LoginCodes.GenerateLinkToken());
        Assert.Equal(2, (await new ChecklistData(Connections).GetAsync(_tenantId))!.SignatureRequests);
    }

    [Fact]
    public async Task A_combined_sheet_records_one_paper_signature_per_policy_with_one_sheet_and_one_scan()
    {
        var marc = await AddAsync("Marc", withEmail: false);
        var scan = new PaperSignatureFile("tenants/x/paper-signatures/sheet.pdf", "sheet.pdf", "application/pdf");
        var (status, recorded) = await _employees.RecordPaperSheetAsync(_tenantId, _userId,
            new NewPaperSheet(marc, [.. _policy.Values], Today, "fr", scan));
        Assert.Equal((SignatureActionStatus.Done, 3), (status, recorded));

        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            var rows = (await connection.QueryAsync<(Guid? SheetId, string FileKey, string Culture)>(
                "SELECT SheetId, FileKey, Culture FROM tenant.PaperSignature WHERE TenantId = @TenantId AND EmployeeId = @Marc", new { TenantId = _tenantId, Marc = marc })).ToList();
            Assert.Equal(3, rows.Count);
            Assert.NotNull(rows[0].SheetId);
            Assert.Single(rows.Select(r => r.SheetId).Distinct());
            Assert.All(rows, r => Assert.Equal((scan.FileKey, "fr"), (r.FileKey, r.Culture)));
        }
        // All three count: nothing left to sign, and each policy shows the paper signature from a sheet of 3.
        Assert.DoesNotContain(await _employees.PeopleToSignAsync(_tenantId), p => p.EmployeeId == marc);
        var onPolicy = (await _employees.SignaturesForPolicyAsync(_tenantId, "ohs_policy")).Employees.Single(s => s.EmployeeId == marc);
        Assert.True(onPolicy.IsOnPaper);
        Assert.Equal(3, onPolicy.PaperSheetCount);
        Assert.True(onPolicy.IsOnSheet);

        // Removing one line leaves the other two; removing the whole sheet removes the rest.
        Assert.True(await _employees.RemovePaperSignatureAsync(_tenantId, _userId, onPolicy.PaperSignatureId!.Value));
        var harassment = (await _employees.SignaturesForPolicyAsync(_tenantId, "harassment_policy")).Employees.Single(s => s.EmployeeId == marc);
        Assert.Equal(2, harassment.PaperSheetCount);
        Assert.False(await new EmployeeData(Connections).RemovePaperSignatureAsync(1, _userId, harassment.PaperSignatureId!.Value, wholeSheet: true));
        Assert.True(await _employees.RemovePaperSignatureAsync(_tenantId, _userId, harassment.PaperSignatureId!.Value, wholeSheet: true));
        Assert.Equal(0, await PaperRowsAsync("RemovedUtc IS NULL"));
        Assert.Equal(3, (await _employees.PeopleToSignAsync(_tenantId)).Single(p => p.EmployeeId == marc).Pending);
    }

    [Fact]
    public async Task A_sheet_is_refused_whole_when_a_policy_was_adopted_again_or_one_is_already_signed()
    {
        var marc = await AddAsync("Marc", withEmail: false);
        var printed = _policy.Values.ToList();

        // The violence policy is adopted again with a new wording after the sheet was printed.
        await AdoptAsync("violence_policy", "changed");
        var (status, _) = await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, printed, Today, "en", null));
        Assert.Equal(SignatureActionStatus.PolicyNotInForce, status);
        Assert.Equal(0, await PaperRowsAsync());

        // One of them was signed meanwhile: nothing is recorded (50056).
        var current = _policy.Values.ToList();
        Assert.Equal(SignatureActionStatus.Done, await _employees.RecordPaperSignatureAsync(_tenantId, _userId, new NewPaperSignature(current[0], marc, Today, "en", null)));
        (status, _) = await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, current, Today, "en", null));
        Assert.Equal(SignatureActionStatus.AlreadySigned, status);
        Assert.Equal(1, await PaperRowsAsync());

        // Without it, the other two are recorded.
        var (done, recorded) = await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, current[1..], Today, "en", null));
        Assert.Equal((SignatureActionStatus.Done, 2), (done, recorded));

        // Nothing ticked is refused.
        Assert.Equal(SignatureActionStatus.PolicyNotInForce,
            (await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, [], Today, "en", null))).Status);
    }

    [Fact]
    public async Task A_sheet_needs_a_date_from_the_adoption_to_today_and_an_active_employee_of_this_business()
    {
        var marc = await AddAsync("Marc", withEmail: false);
        var ids = _policy.Values.ToList();
        Assert.Equal(SignatureActionStatus.InvalidDate, (await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, ids, Today.AddDays(1), "en", null))).Status);
        Assert.Equal(SignatureActionStatus.InvalidDate, (await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, ids, Today.AddDays(-1), "en", null))).Status);

        // Another business: its policies are not these, and this employee is not its own.
        Assert.Equal(SignatureActionStatus.PolicyNotInForce, (await _employees.RecordPaperSheetAsync(1, _userId, new NewPaperSheet(marc, ids, Today, "en", null))).Status);
        Assert.Equal(0, await PaperRowsAsync());

        await _employees.SetArchivedAsync(_tenantId, marc, true);
        Assert.Equal(SignatureActionStatus.EmployeeInvalid, (await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(marc, ids, Today, "en", null))).Status);
        Assert.Equal(0, await PaperRowsAsync());
    }

    [Fact]
    public async Task A_sheet_cannot_record_an_employee_of_another_business()
    {
        int? otherEmployee;
        await using (var connection = await Connections.OpenForTenantAsync(1))
            otherEmployee = await connection.ExecuteScalarAsync<int?>("SELECT TOP (1) EmployeeId FROM tenant.Employee WHERE TenantId = 1");
        if (otherEmployee is not { } id) return;   // the seed has none
        Assert.Equal(SignatureActionStatus.EmployeeInvalid,
            (await _employees.RecordPaperSheetAsync(_tenantId, _userId, new NewPaperSheet(id, [.. _policy.Values], Today, "en", null))).Status);
        Assert.Equal(0, await PaperRowsAsync());
    }
}
