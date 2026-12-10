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

    public static Task SignInAsync(HttpContext context, SignedInUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.DisplayName ?? user.Email),
            new(PublicIdType, user.PublicId.ToString()),
        };
        if (user.TenantId is { } tenantId) claims.Add(new(TenantIdType, tenantId.ToString()));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        return context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = true });
    }

    public static int UserId(ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static int? TenantId(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(TenantIdType), out var id) ? id : null;
}
