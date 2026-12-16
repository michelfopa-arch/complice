using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Owners invite managers, managers join by link, owners remove them (AD-11). A new test business each time.</summary>
public class TeamTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly Dictionary<string, string> Answers = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    private readonly TeamData _team = new(Connections);
    private readonly AuthData _auth = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _tenants = [];
    private int _ownerId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync() => (_ownerId, _tenantId) = await BusinessAsync("owner");

    private async Task<(int UserId, int TenantId)> BusinessAsync(string owner)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(owner) });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", "Team Test", "en", Answers)).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        foreach (var tenantId in _tenants)
        {
            await connection.ExecuteAsync("""
                DELETE FROM auth.Invitation WHERE TenantId = @TenantId;
                UPDATE auth.AppUser SET TenantId = NULL WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DECLARE @users TABLE (Id INT); INSERT @users SELECT UserId FROM auth.AppUser WHERE Email LIKE @Pattern; DELETE FROM auth.AppUser WHERE UserId IN (SELECT Id FROM @users);
            """, new { Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private Task<InviteStatus> InviteAsync(string name, string token, int? actor = null, int? tenantId = null) =>
        _team.InviteAsync(tenantId ?? _tenantId, actor ?? _ownerId, Email(name), "fr", token,
            new EmailMessage(Email(name), "Join", "<p>Join</p>", "Join"));

    [Fact]
    public async Task An_invitation_queues_a_sensitive_email_and_joins_the_invitee_as_a_manager()
    {
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(InviteStatus.Sent, await InviteAsync("ann", token));

        await using (var connection = await Connections.OpenAsync())
            Assert.True(Assert.Single(await connection.QueryAsync<bool>("SELECT IsSensitive FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("ann") })));
        Assert.Equal((Email("ann"), "Team Test", "fr"), await _team.FindAsync(token) is { } p ? (p.Email, p.LegalName, p.Culture) : default);
        var pending = (await _team.ListAsync(_tenantId)).Single(m => m.IsPending);
        Assert.Equal(Email("ann"), pending.Email);

        var accepted = await _team.AcceptAsync(token);
        Assert.Equal(AcceptStatus.Accepted, accepted.Status);
        Assert.Equal((_tenantId, UserRoles.Manager, "fr", false), (accepted.User!.TenantId, accepted.User.Role, accepted.User.PreferredCulture, accepted.User.IsOwner));

        Assert.Null(await _team.FindAsync(token));
        Assert.Equal(AcceptStatus.Invalid, (await _team.AcceptAsync(token)).Status);
        var members = await _team.ListAsync(_tenantId);
        Assert.Equal<(string, string, bool)>([(Email("owner"), UserRoles.Owner, false), (Email("ann"), UserRoles.Manager, false)],
            members.Select(m => (m.Email, m.Role, m.IsPending)).ToList());
    }

    [Fact]
    public async Task A_business_has_at_most_two_managers_counting_pending_invitations()
    {
        Assert.Equal(InviteStatus.Sent, await InviteAsync("ann", LoginCodes.GenerateLinkToken()));
        Assert.Equal(InviteStatus.Sent, await InviteAsync("ben", LoginCodes.GenerateLinkToken()));
        Assert.Equal(InviteStatus.UserLimit, await InviteAsync("cleo", LoginCodes.GenerateLinkToken()));

        // Inviting the same person again replaces their invitation instead of using a seat.
        var again = LoginCodes.GenerateLinkToken();
        Assert.Equal(InviteStatus.Sent, await InviteAsync("ben", again));
        Assert.Equal(2, (await _team.ListAsync(_tenantId)).Count(m => m.IsPending));

        var ben = (await _team.ListAsync(_tenantId)).Single(m => m.Email == Email("ben"));
        Assert.True(await _team.RevokeAsync(_tenantId, _ownerId, ben.InvitationId!.Value));
        Assert.False(await _team.RevokeAsync(_tenantId, _ownerId, ben.InvitationId!.Value));
        Assert.Equal(AcceptStatus.Invalid, (await _team.AcceptAsync(again)).Status);
        Assert.Equal(InviteStatus.Sent, await InviteAsync("cleo", LoginCodes.GenerateLinkToken()));
    }

    [Fact]
    public async Task Only_the_owner_invites_and_removes_and_the_owner_cannot_be_removed()
    {
        var token = LoginCodes.GenerateLinkToken();
        await InviteAsync("ann", token);
        var ann = (await _team.AcceptAsync(token)).User!;

        Assert.Equal(InviteStatus.OwnerRequired, await InviteAsync("ben", LoginCodes.GenerateLinkToken(), actor: ann.UserId));
        Assert.False(await _team.RemoveAsync(_tenantId, ann.UserId, _ownerId));
        Assert.False(await _team.RemoveAsync(_tenantId, _ownerId, _ownerId));

        Assert.True(await _team.RemoveAsync(_tenantId, _ownerId, ann.UserId));
        var removed = (await _auth.GetUserAsync(ann.UserId))!;
        Assert.Equal((null, UserRoles.Owner), (removed.TenantId, removed.Role));   // free to set up their own business
        Assert.DoesNotContain(await _team.ListAsync(_tenantId), m => m.Email == Email("ann"));
    }

    [Fact]
    public async Task People_who_already_belong_to_a_business_and_bad_emails_are_refused()
    {
        await BusinessAsync("other");
        Assert.Equal(InviteStatus.UserHasBusiness, await InviteAsync("other", LoginCodes.GenerateLinkToken()));
        Assert.Equal(InviteStatus.AlreadyMember, await InviteAsync("owner", LoginCodes.GenerateLinkToken()));
        Assert.Equal(InviteStatus.Invalid, await _team.InviteAsync(_tenantId, _ownerId, "not-an-email", "en", LoginCodes.GenerateLinkToken(),
            new EmailMessage("x", "x", "x", "x")));

        // Invited while free, then set up their own business before accepting.
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(InviteStatus.Sent, await InviteAsync("dana", token));
        await BusinessAsync("dana");
        Assert.Equal(AcceptStatus.UserHasBusiness, (await _team.AcceptAsync(token)).Status);
    }

    [Fact]
    public async Task After_the_trial_inviting_needs_a_paid_plan()
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
                new { TenantId = _tenantId });

        Assert.Equal(InviteStatus.PlanRequired, await InviteAsync("ann", LoginCodes.GenerateLinkToken()));
    }

    [Fact]
    public async Task Signing_in_returns_the_role()
    {
        var owner = (await _auth.GetUserAsync(_ownerId))!;
        Assert.True(owner.IsOwner);
    }
}
