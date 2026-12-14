using System.Globalization;
using System.Security.Claims;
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

    private const string CheckedKey = "complice:checked";

    public static Task SignInAsync(HttpContext context, SignedInUser user)
    {
        var properties = new AuthenticationProperties { IsPersistent = true };
        properties.Items[CheckedKey] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        return context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, Principal(user), properties);
    }

    public static ClaimsPrincipal Principal(SignedInUser user)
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
            context.ReplacePrincipal(Principal(user));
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
