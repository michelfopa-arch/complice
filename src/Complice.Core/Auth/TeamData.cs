using System.Data;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Auth;

/// <summary>Someone who signs in for a business, or a pending invitation (<see cref="InvitationId"/> set).</summary>
public sealed record TeamMember
{
    public int? UserId { get; init; }
    public int? InvitationId { get; init; }
    public string Email { get; init; } = "";
    public string Role { get; init; } = UserRoles.Manager;
    public DateTime? LastSignInUtc { get; init; }
    public DateTime? ExpiresUtc { get; init; }
    public bool IsPending => InvitationId is not null;
    public bool IsOwner => !IsPending && Role == UserRoles.Owner;
    public bool IsManager => Role == UserRoles.Manager;
    public bool IsAccountant => Role == UserRoles.Accountant;
}

/// <summary>An invitation the invitee is about to accept.</summary>
public sealed record InvitationPreview(string Email, string LegalName, string Culture, string Kind);

public enum InviteStatus { Sent, OwnerRequired, PlanRequired, UserHasBusiness, AlreadyMember, UserLimit, Invalid, HasAccountant, HasOwner }

public enum AcceptStatus { Accepted, Invalid, UserHasBusiness, ClientLimit, HasAccountant }

public sealed record AcceptResult(AcceptStatus Status, SignedInUser? User = null);

/// <summary>The people of a business: the owner invites managers and can remove them (AD-11).</summary>
public sealed class TeamData(SqlConnectionFactory connections)
{
    /// <summary>Managers a business may have, besides its owner, counting pending invitations.</summary>
    public const int MaxManagers = 2;

    /// <summary>Days an invitation link works.</summary>
    public const int ValidDays = 7;

    private const int PlanRequiredError = 50060;
    private const int OwnerRequiredError = 50080;
    private const int UserHasBusinessError = 50081;
    private const int AlreadyMemberError = 50082;
    private const int UserLimitError = 50083;
    private const int InvalidError = 50084;
    private const int ClientLimitError = 50094;
    private const int HasAccountantError = 50095;
    private const int HasOwnerError = 50098;

    public async Task<IReadOnlyList<TeamMember>> ListAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<TeamMember>(new CommandDefinition("auth.TenantMember_List",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>
    /// Records the invitation and queues its email. Only the token's hash is stored. <paramref name="kind"/>: a manager,
    /// the owner of a business an accountant set up, or the business's accountant (<see cref="InvitationKinds"/>).
    /// </summary>
    public async Task<InviteStatus> InviteAsync(int tenantId, int actorUserId, string email, string culture, string token,
        EmailMessage message, CancellationToken cancellationToken = default, string kind = InvitationKinds.Manager)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);  // the plan check reads the business
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("auth.Invitation_Create", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, Email = email, Culture = culture,
                TokenHash = LoginCodes.HashLinkToken(token), message.Subject, message.HtmlBody, message.TextBody,
                ValidDays, MaxManagers, Kind = kind,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return InviteStatus.Sent;
        }
        catch (SqlException ex) when (ex.Number is >= OwnerRequiredError and <= InvalidError or PlanRequiredError or HasAccountantError or HasOwnerError)
        {
            return ex.Number switch
            {
                HasAccountantError => InviteStatus.HasAccountant,
                HasOwnerError => InviteStatus.HasOwner,
                PlanRequiredError => InviteStatus.PlanRequired,
                OwnerRequiredError => InviteStatus.OwnerRequired,
                UserHasBusinessError => InviteStatus.UserHasBusiness,
                AlreadyMemberError => InviteStatus.AlreadyMember,
                UserLimitError => InviteStatus.UserLimit,
                _ => InviteStatus.Invalid,
            };
        }
    }

    /// <summary>Null when the link is unknown, used, cancelled or expired.</summary>
    public async Task<InvitationPreview?> FindAsync(string token, CancellationToken cancellationToken = default)
    {
        var hash = LoginCodes.HashLinkToken(token);
        if (await TenantOfAsync(hash, cancellationToken) is not { } tenantId) return null;
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<InvitationPreview>(new CommandDefinition("auth.Invitation_Find",
            new { TenantId = tenantId, TokenHash = hash }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Joins the invitee to the business (as a manager, its owner or its accountant). The link proves the email, so the result signs them in.</summary>
    public async Task<AcceptResult> AcceptAsync(string token, CancellationToken cancellationToken = default)
    {
        var hash = LoginCodes.HashLinkToken(token);
        if (await TenantOfAsync(hash, cancellationToken) is not { } tenantId) return new AcceptResult(AcceptStatus.Invalid);
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var user = await connection.QuerySingleAsync<SignedInUser>(new CommandDefinition("auth.Invitation_Accept",
                new { TenantId = tenantId, TokenHash = hash, Practices.MaxClients }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new AcceptResult(AcceptStatus.Accepted, user);
        }
        catch (SqlException ex) when (ex.Number is InvalidError or UserHasBusinessError or ClientLimitError or HasAccountantError)
        {
            return new AcceptResult(ex.Number switch
            {
                UserHasBusinessError => AcceptStatus.UserHasBusiness,
                ClientLimitError => AcceptStatus.ClientLimit,
                HasAccountantError => AcceptStatus.HasAccountant,
                _ => AcceptStatus.Invalid,
            });
        }
    }

    /// <summary>False when there was no pending invitation to cancel, or the actor is not the owner.</summary>
    public Task<bool> RevokeAsync(int tenantId, int actorUserId, int invitationId, CancellationToken cancellationToken = default) =>
        OwnerActionAsync("auth.Invitation_Revoke", new { TenantId = tenantId, ActorUserId = actorUserId, InvitationId = invitationId }, cancellationToken);

    /// <summary>False when the user is neither a manager nor the accountant of this business, or the actor is not the owner.</summary>
    public Task<bool> RemoveAsync(int tenantId, int actorUserId, int userId, CancellationToken cancellationToken = default) =>
        OwnerActionAsync("auth.TenantMember_Remove", new { TenantId = tenantId, ActorUserId = actorUserId, UserId = userId }, cancellationToken);

    /// <summary>The business an invitation is for, read before anyone is signed in (no tenant context yet).</summary>
    private async Task<int?> TenantOfAsync(byte[] tokenHash, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<int?>(new CommandDefinition("auth.Invitation_TenantGet",
            new { TokenHash = tokenHash }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<bool> OwnerActionAsync(string procedure, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        try
        {
            return await connection.QuerySingleAsync<bool>(new CommandDefinition(procedure, parameters,
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (ex.Number == OwnerRequiredError)
        {
            return false;
        }
    }
}
