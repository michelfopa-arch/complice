using System.Globalization;
using System.Security.Claims;
using Complice.Core.Admin;
using Complice.Core.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Complice.Web.Auth;

/// <summary>Turns a verified user into the sign-in cookie (AD-11).</summary>
public static class UserClaims
{
    public const string TenantIdType = "complice:tenant";
    public const string PublicIdType = "complice:user";
    public const string RoleType = "complice:role";
    public const string ClientNameType = "complice:client";
    public const string PracticeType = "complice:practice";
    /// <summary>The user's session version when the cookie was made (auth.AppUser.SessionVersion).</summary>
    public const string SessionType = "complice:session";

    /// <summary>How long the cookie is trusted before the user's business and role are read again.</summary>
    public static readonly TimeSpan RecheckAfter = TimeSpan.FromMinutes(1);

    /// <summary>How the session was opened (<see cref="SignInMethods"/>): the admin page may require one.</summary>
    public const string MethodType = "complice:method";

    private const string CheckedKey = "complice:checked";

    /// <summary>
    /// Writes the cookie. <paramref name="method"/>: how the person just proved who they are (<see cref="SignInMethods"/>);
    /// null when the cookie is only rewritten for a session already open (a new business, a client opened, an email
    /// changed), which keeps the method the session was opened with. An operator's new sign-in is emailed to the operators.
    /// </summary>
    public static async Task SignInAsync(HttpContext context, SignedInUser user, string? method = null)
    {
        var properties = new AuthenticationProperties { IsPersistent = true };
        properties.Items[CheckedKey] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var sessionMethod = method ?? Method(context.User);
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, Principal(user, sessionMethod), properties);
        if (method is not null) await AlertOperatorSignInAsync(context, user.Email, method);
    }

    /// <summary>The method the session was opened with; null for a cookie written before it was recorded.</summary>
    public static string? Method(ClaimsPrincipal user) => user.FindFirstValue(MethodType);

    private static async Task AlertOperatorSignInAsync(HttpContext context, string email, string method)
    {
        var services = context.RequestServices;
        if (!services.GetRequiredService<OperatorOptions>().IsOperator(email)) return;
        try
        {
            var alert = OperatorSignInAlert.Build(email, method, DateTime.UtcNow, context.Connection.RemoteIpAddress?.ToString(),
                context.Request.Headers.UserAgent.ToString(), context.Request.Host.Host);
            if (await services.GetRequiredService<OperatorEmails>().QueueAsync(alert, context.RequestAborted) > 0)
                services.GetRequiredService<Complice.Core.Email.OutboxSignal>().Notify();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The sign-in itself stands; the failure is logged as an error, which is emailed to the operator too.
            services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(UserClaims))
                .LogError(ex, "Could not queue the operator sign-in email.");
        }
    }

    public static ClaimsPrincipal Principal(SignedInUser user, string? method = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.DisplayName ?? user.Email),
            new(PublicIdType, user.PublicId.ToString()),
            new(RoleType, user.Role),
            new(SessionType, user.SessionVersion.ToString(CultureInfo.InvariantCulture)),
        };
        if (user.TenantId is { } tenantId) claims.Add(new(TenantIdType, tenantId.ToString(CultureInfo.InvariantCulture)));
        if (user.ClientName is { } clientName) claims.Add(new(ClientNameType, clientName));
        if (user.HasPractice) claims.Add(new(PracticeType, "1"));
        if (method is not null) claims.Add(new(MethodType, method));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>
    /// Reads the user again at most every <see cref="RecheckAfter"/>: a manager the owner removed loses the business
    /// within a minute, and a role change shows without signing out. A cookie made before the user's sessions were
    /// ended (sign out, "sign out everywhere", an email change) is signed out; one from before session versions
    /// existed counts as the first version and is given it.
    /// </summary>
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal is not { } principal || !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return;
        if (principal.HasClaim(c => c.Type == RoleType)
            && context.Properties.Items.TryGetValue(CheckedKey, out var value)
            && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var checkedAt)
            && DateTimeOffset.UtcNow - checkedAt < RecheckAfter)
        {
            return;
        }

        var user = await context.HttpContext.RequestServices.GetRequiredService<AuthData>()
            .GetUserAsync(userId, context.HttpContext.RequestAborted);
        if (user is null || !user.AcceptsSession(SessionVersion(principal)))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        if (TenantId(principal) != user.TenantId || principal.FindFirstValue(RoleType) != user.Role
            || principal.FindFirstValue(ClaimTypes.Email) != user.Email || ClientName(principal) != user.ClientName
            || HasPractice(principal) != user.HasPractice || SessionVersion(principal) != user.SessionVersion)
            context.ReplacePrincipal(Principal(user, Method(principal)));
        context.Properties.Items[CheckedKey] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        context.ShouldRenew = true;
    }

    /// <summary>The session version in the cookie, or null for a cookie made before session versions existed.</summary>
    public static int? SessionVersion(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(SessionType), NumberStyles.None, CultureInfo.InvariantCulture, out var version) ? version : null;

    public static int UserId(ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    public static int? TenantId(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(TenantIdType), out var id) ? id : null;

    /// <summary>The owner manages billing and the team; managers do everything else.</summary>
    public static bool IsOwner(ClaimsPrincipal user) => user.FindFirstValue(RoleType) == UserRoles.Owner;

    /// <summary>The client business an accountant is working on (roadmap #24), else null.</summary>
    public static string? ClientName(ClaimsPrincipal user) => user.FindFirstValue(ClientNameType);

    /// <summary>The business open is an accountant's client, not one the user belongs to.</summary>
    public static bool IsClient(ClaimsPrincipal user) => user.HasClaim(c => c.Type == ClientNameType);

    /// <summary>The user has an accountant practice: the menu shows its clients.</summary>
    public static bool HasPractice(ClaimsPrincipal user) => user.HasClaim(c => c.Type == PracticeType);
}
