using System.Data;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Tenants;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>
/// The accountant plan (roadmap #24): a practice sets clients up or is invited by them, hands them over, switches between
/// them, and its subscription pays for every client. New users and businesses each time.
/// </summary>
public class PracticeTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly Dictionary<string, string> Answers = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    private readonly PracticeData _practices = new(Connections);
    private readonly BusinessData _business = new(Connections);
    private readonly TeamData _team = new(Connections);
    private readonly AuthData _auth = new(Connections);
    private readonly BillingData _billing = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _accountantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        _accountantId = await UserAsync("cpa");
        await _practices.SaveAsync(_accountantId, "Tremblay CPA");
    }

    private async Task<int> UserAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
    }

    private async Task<SignedInUser> ClientAsync(string name)
    {
        var created = await _business.CreateAsync(_accountantId, "ON", name, "en", Answers, asClient: true);
        Assert.Equal(CreateBusinessStatus.Created, created.Status);
        return created.User!;
    }

    private Task<InviteStatus> InviteAsync(int tenantId, int actor, string name, string token, string kind) =>
        _team.InviteAsync(tenantId, actor, Email(name), "en", token, new EmailMessage(Email(name), "Join", "<p>Join</p>", "Join"), default, kind);

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        var pattern = $"%-{_suffix}@test.complice.local";
        // By id, not by a LIKE on every statement: scans of auth.AppUser deadlock with tests running alongside.
        var users = (await connection.QueryAsync<int>("SELECT UserId FROM auth.AppUser WHERE Email LIKE @Pattern", new { Pattern = pattern }))
            .Append(_accountantId).Distinct().ToList();
        var tenants = (await connection.QueryAsync<int>("""
            SELECT pc.TenantId FROM auth.PracticeClient pc JOIN auth.Practice p ON p.PracticeId = pc.PracticeId
            JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.UserId IN @Users
            UNION SELECT TenantId FROM auth.AppUser WHERE UserId IN @Users AND TenantId IS NOT NULL
            """, new { Users = users })).ToList();
        await connection.ExecuteAsync("UPDATE auth.AppUser SET CurrentClientTenantId = NULL WHERE UserId IN @Users", new { Users = users });
        foreach (var tenantId in tenants)
        {
            await connection.ExecuteAsync("""
                EXEC sp_set_session_context N'TenantId', NULL;
                DELETE FROM auth.PracticeClient WHERE TenantId = @TenantId;
                DELETE FROM auth.Invitation WHERE TenantId = @TenantId;
                DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
                UPDATE auth.AppUser SET TenantId = NULL WHERE TenantId = @TenantId;
                UPDATE auth.AppUser SET CurrentClientTenantId = NULL WHERE CurrentClientTenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("""
            DELETE s FROM billing.PracticeSubscription s JOIN auth.Practice p ON p.PracticeId = s.PracticeId
            JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.UserId IN @Users;
            DELETE pc FROM auth.PracticeClient pc JOIN auth.Practice p ON p.PracticeId = pc.PracticeId
            JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.UserId IN @Users;
            DELETE p FROM auth.Practice p JOIN auth.AppUser u ON u.UserId = p.OwnerUserId WHERE u.UserId IN @Users;
            DELETE FROM billing.StripeEvent WHERE EventId LIKE @Events;
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM auth.AppUser WHERE UserId IN @Users;
            """, new { Pattern = pattern, Events = $"evt_{_suffix}%", Users = users });
    }

    [Fact]
    public async Task An_accountant_sets_a_client_up_owns_it_until_handover_and_switches_back()
    {
        var me = await ClientAsync("Café Client");
        Assert.NotNull(me.TenantId);
        Assert.Equal((UserRoles.Owner, "Café Client", true), (me.Role, me.ClientName, me.HasPractice));

        var practice = (await _practices.GetAsync(_accountantId))!;
        Assert.Equal(("Tremblay CPA", 1, false, false), (practice.Name, practice.ClientCount, practice.IsSubscribed, practice.HasOwnBusiness));
        var client = Assert.Single(await _practices.ListClientsAsync(_accountantId));
        Assert.Equal((me.TenantId!.Value, "Café Client", "created", false, true), (client.TenantId, client.ClientName, client.AddedHow, client.HasOwner, client.IsOpen));

        // The cookie refresh sees the same thing, and closing the client leaves the accountant with no business open.
        Assert.Equal(me, await _auth.GetUserAsync(_accountantId));
        var closed = (await _practices.OpenAsync(_accountantId, null))!;
        Assert.Equal((null, UserRoles.Owner, null), (closed.TenantId, closed.Role, closed.ClientName));
        Assert.Equal(me.TenantId, (await _practices.OpenAsync(_accountantId, me.TenantId))!.TenantId);

        // Not someone else's business.
        var other = await UserAsync("stranger");
        Assert.Null(await _practices.OpenAsync(other, me.TenantId));
    }

    [Fact]
    public async Task The_owner_takes_a_business_over_by_email_and_the_accountant_stays_as_accountant()
    {
        var tenantId = (await ClientAsync("Handover Inc")).TenantId!.Value;
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(InviteStatus.Sent, await InviteAsync(tenantId, _accountantId, "boss", token, InvitationKinds.Owner));
        Assert.Equal(InvitationKinds.Owner, (await _team.FindAsync(token))!.Kind);
        Assert.Equal("boss", (await _practices.ListClientsAsync(_accountantId)).Single().InvitedOwnerEmail?.Split('-')[0]);

        var accepted = await _team.AcceptAsync(token);
        Assert.Equal(AcceptStatus.Accepted, accepted.Status);
        Assert.Equal((tenantId, UserRoles.Owner, null), (accepted.User!.TenantId, accepted.User.Role, accepted.User.ClientName));

        var accountant = (await _auth.GetUserAsync(_accountantId))!;
        Assert.Equal((tenantId, UserRoles.Accountant, "Handover Inc"), (accountant.TenantId, accountant.Role, accountant.ClientName));
        Assert.Equal<(string, string)>([(Email("boss"), UserRoles.Owner), (Email("cpa"), UserRoles.Accountant)],
            (await _team.ListAsync(tenantId)).Select(m => (m.Email, m.Role)).ToList());

        // Now that it has an owner, the accountant can no longer hand it over or invite, and a second owner cannot come in.
        Assert.Equal(InviteStatus.OwnerRequired, await InviteAsync(tenantId, _accountantId, "boss2", LoginCodes.GenerateLinkToken(), InvitationKinds.Owner));
        Assert.Equal(InviteStatus.HasOwner, await InviteAsync(tenantId, accepted.User.UserId, "boss2", LoginCodes.GenerateLinkToken(), InvitationKinds.Owner));

        // The owner removes the accountant: the business stops opening for them.
        Assert.True(await _team.RemoveAsync(tenantId, accepted.User.UserId, _accountantId));
        accountant = (await _auth.GetUserAsync(_accountantId))!;
        Assert.Equal((null, null), (accountant.TenantId, accountant.ClientName));
        Assert.Empty(await _practices.ListClientsAsync(_accountantId));
    }

    [Fact]
    public async Task A_business_invites_its_accountant_whose_practice_is_created_on_acceptance()
    {
        var ownerId = await UserAsync("owner");
        var tenantId = (await _business.CreateAsync(ownerId, "ON", "Invites Ltd", "en", Answers)).User!.TenantId!.Value;
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(InviteStatus.Sent, await InviteAsync(tenantId, ownerId, "newcpa", token, InvitationKinds.Accountant));

        var accepted = await _team.AcceptAsync(token);
        Assert.Equal(AcceptStatus.Accepted, accepted.Status);
        Assert.Equal((tenantId, UserRoles.Accountant, "Invites Ltd", true),
            (accepted.User!.TenantId, accepted.User.Role, accepted.User.ClientName, accepted.User.HasPractice));
        var practice = (await _practices.GetAsync(accepted.User.UserId))!;
        Assert.Equal((Email("newcpa"), 1), (practice.Name, practice.ClientCount));
        Assert.Equal("invited", Assert.Single(await _practices.ListClientsAsync(accepted.User.UserId)).AddedHow);

        // One accountant at a time; and the accountant cannot hand over a business that has an owner.
        Assert.Equal(InviteStatus.HasAccountant, await InviteAsync(tenantId, ownerId, "cpa", LoginCodes.GenerateLinkToken(), InvitationKinds.Accountant));
        Assert.Equal(InviteStatus.OwnerRequired, await InviteAsync(tenantId, accepted.User.UserId, "x", LoginCodes.GenerateLinkToken(), InvitationKinds.Manager));

        // The accountant removes the client: the owner keeps the business.
        Assert.Equal(RemoveClientStatus.Removed, await _practices.RemoveClientAsync(accepted.User.UserId, tenantId, null, 30));
        Assert.Equal(tenantId, (await _auth.GetUserAsync(ownerId))!.TenantId);
        Assert.Null((await _auth.GetUserAsync(accepted.User.UserId))!.TenantId);
    }

    [Fact]
    public async Task The_practice_subscription_pays_for_every_client_while_it_is_active()
    {
        var tenantId = (await ClientAsync("Covered Co")).TenantId!.Value;
        var practice = (await _practices.GetAsync(_accountantId))!;
        await _practices.SetCustomerAsync(practice.PracticeId, $"cus_{_suffix}");

        Assert.True(await _practices.ApplyEventAsync(Event("1", "active", DateTime.UtcNow.AddMinutes(-2), practice.PracticeId)));
        Assert.False(await _practices.ApplyEventAsync(Event("1", "active", DateTime.UtcNow.AddMinutes(-2), practice.PracticeId)));  // once
        var plan = (await _billing.GetPlanAsync(tenantId))!;
        Assert.Equal((Access.Paid, "Tremblay CPA"), (plan.Access, plan.CoveredBy));
        Assert.Null((await _practices.GetAsync(_accountantId))!.BillingInterval);
        Assert.True((await _practices.GetAsync(_accountantId))!.IsSubscribed);

        // Switched to yearly in the portal (roadmap #26); an event that does not name the interval keeps it.
        Assert.True(await _practices.ApplyEventAsync(Event("1y", "active", DateTime.UtcNow.AddMinutes(-1), practice.PracticeId) with { BillingInterval = BillingIntervals.Year }));
        Assert.True(await _practices.ApplyEventAsync(Event("1z", "active", DateTime.UtcNow.AddSeconds(-30), practice.PracticeId)));
        Assert.Equal(BillingIntervals.Year, (await _practices.GetAsync(_accountantId))!.BillingInterval);

        // Another customer's event changes nothing; an older one neither.
        Assert.False(await _practices.ApplyEventAsync(Event("2", "canceled", DateTime.UtcNow, practice.PracticeId) with { CustomerId = "cus_other" }));
        Assert.False(await _practices.ApplyEventAsync(Event("3", "canceled", DateTime.UtcNow.AddHours(-1), practice.PracticeId)));

        Assert.True(await _practices.ApplyEventAsync(Event("4", "canceled", DateTime.UtcNow, practice.PracticeId)));
        plan = (await _billing.GetPlanAsync(tenantId))!;
        Assert.Equal((Access.Trial, null), (plan.Access, plan.CoveredBy));
    }

    private PracticeSubscriptionEvent Event(string id, string status, DateTime created, int practiceId) =>
        new($"evt_{_suffix}_{id}", "customer.subscription.updated", created, practiceId, $"cus_{_suffix}", $"sub_{_suffix}", status,
            DateTime.UtcNow.AddDays(30), false);

    [Fact]
    public async Task A_practice_has_a_hard_limit_of_clients()
    {
        Assert.Equal(25, Practices.MaxClients);
        await using var connection = await Connections.OpenAsync();
        async Task CreateAsync(string name) => await connection.ExecuteAsync(new CommandDefinition("tenant.Tenant_Create", new
        {
            UserId = _accountantId, JurisdictionCode = "ON", LegalName = name, PreferredCulture = "en",
            AnswersJson = System.Text.Json.JsonSerializer.Serialize(Answers.Select(a => new { q = a.Key, o = a.Value })),
            AsClient = true, MaxClients = 2,
        }, commandType: CommandType.StoredProcedure));

        await CreateAsync("Limit One");
        await CreateAsync("Limit Two");
        var ex = await Assert.ThrowsAsync<SqlException>(() => CreateAsync("Limit Three"));
        Assert.Equal(50094, ex.Number);
        Assert.Equal(2, (await _practices.GetAsync(_accountantId))!.ClientCount);

        // Accepting an invitation counts too.
        var ownerId = await UserAsync("full");
        var tenantId = (await _business.CreateAsync(ownerId, "ON", "Over Limit", "en", Answers)).User!.TenantId!.Value;
        await connection.ExecuteAsync("""
            INSERT INTO auth.Invitation (TenantId, Email, Culture, TokenHash, ExpiresUtc, InvitedByUserId, Kind)
            VALUES (@TenantId, @Email, 'en', @Hash, DATEADD(DAY, 7, SYSUTCDATETIME()), @OwnerId, 'accountant')
            """, new { TenantId = tenantId, Email = Email("cpa"), Hash = LoginCodes.HashLinkToken("limit-" + _suffix), OwnerId = ownerId });
        await using var tenantConnection = await Connections.OpenForTenantAsync(tenantId);
        var accept = await Assert.ThrowsAsync<SqlException>(() => tenantConnection.ExecuteAsync(new CommandDefinition("auth.Invitation_Accept",
            new { TenantId = tenantId, TokenHash = LoginCodes.HashLinkToken("limit-" + _suffix), MaxClients = 2 }, commandType: CommandType.StoredProcedure)));
        Assert.Equal(50094, accept.Number);
    }

    [Fact]
    public async Task Removing_a_client_with_no_owner_closes_it_after_the_name_is_typed()
    {
        var tenantId = (await ClientAsync("Orphan Shop")).TenantId!.Value;
        Assert.Equal(RemoveClientStatus.NameMismatch, await _practices.RemoveClientAsync(_accountantId, tenantId, "Wrong", 30));
        Assert.Equal(RemoveClientStatus.Closed, await _practices.RemoveClientAsync(_accountantId, tenantId, " Orphan Shop ", 30));

        Assert.Null((await _auth.GetUserAsync(_accountantId))!.TenantId);
        Assert.Empty(await _practices.ListClientsAsync(_accountantId));
        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        Assert.True(await connection.QuerySingleAsync<bool>("SELECT IsArchived FROM tenant.Tenant WHERE TenantId = @TenantId", new { TenantId = tenantId }));
        Assert.Equal(1, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM ops.TenantClosure WHERE TenantId = @TenantId", new { TenantId = tenantId }));
        Assert.Equal(RemoveClientStatus.NotAClient, await _practices.RemoveClientAsync(_accountantId, tenantId, "Orphan Shop", 30));
    }

    [Fact]
    public async Task An_accountant_with_clients_cannot_delete_their_account()
    {
        var tenantId = (await ClientAsync("Keeps Me")).TenantId!.Value;
        var account = new AccountData(Connections);
        Assert.Equal(DeleteUserStatus.RemoveClientsFirst, await account.DeleteUserAsync(_accountantId));

        Assert.Equal(RemoveClientStatus.Closed, await _practices.RemoveClientAsync(_accountantId, tenantId, "Keeps Me", 30));
        Assert.Equal(DeleteUserStatus.Deleted, await account.DeleteUserAsync(_accountantId));
        Assert.Null(await _auth.GetUserAsync(_accountantId));
    }
}
