using System.Collections.Concurrent;
using Complice.Core.Jurisdictions;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Complice.Web;

/// <summary>
/// Each province has its own site, and a business is served only from its own (AD-5): Québec content never comes from
/// the Ontario domain, and the reverse. The app pages read the business's province, so an owner signed in on the other
/// province's site would see their own rules under the wrong site's name. One guard for all of /app: the page is not
/// shown; a short page names the business's province and links to the same address on its site.
/// </summary>
public static class ProvinceSite
{
    /// <summary>The business's province, read again at most every few minutes (a business never changes province).</summary>
    private static readonly ConcurrentDictionary<int, (string Code, DateTime ReadUtc)> Known = new();
    private static readonly TimeSpan KeepFor = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The same address on <paramref name="jurisdictionCode"/>'s own site, or null when this request is already on it
    /// or that site's address is not configured (Jurisdictions:BaseUrls): never a redirect to the same host.
    /// </summary>
    public static string? OtherSiteUrl(HttpContext context, string jurisdictionCode)
    {
        if (string.Equals(RequestJurisdiction.Get(context), jurisdictionCode, StringComparison.OrdinalIgnoreCase)) return null;
        var options = context.RequestServices.GetRequiredService<JurisdictionOptions>();
        if (!options.BaseUrls.TryGetValue(jurisdictionCode, out var baseUrl) || string.IsNullOrWhiteSpace(baseUrl)) return null;
        return $"{baseUrl.TrimEnd('/')}{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";
    }

    /// <summary>"/en/app", "/fr/app/policies"...: the signed-in pages of a business. An accountant's client list
    /// (/app/clients) belongs to the practice, not to a business, and stays open.</summary>
    public static bool IsBusinessPage(PathString path)
    {
        var parts = (path.Value ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && Cultures.IsSupported(parts[0]) && parts[1].Equals("app", StringComparison.OrdinalIgnoreCase)
            && !(parts.Length >= 3 && parts[2].Equals("clients", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The middleware: after sign-in is read, before any /app page runs.</summary>
    public static async Task GuardAsync(HttpContext context, Func<Task> next)
    {
        if (context.User.Identity?.IsAuthenticated == true && IsBusinessPage(context.Request.Path)
            && UserClaims.TenantId(context.User) is { } tenantId
            && await JurisdictionOfAsync(context, tenantId) is { } code
            && OtherSiteUrl(context, code) is not null)
        {
            // Signed in on the wrong province's site: the cookie belongs to this host only, so it is of no use here.
            // An accountant with a client of the other province keeps their session (their client list stays open).
            if (!UserClaims.IsClient(context.User))
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var language = (context.Request.Path.Value ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries)[0];
            context.Response.Redirect($"/{language}/other-province?to={code}&path={Uri.EscapeDataString($"{context.Request.Path}{context.Request.QueryString}")}");
            return;
        }
        await next();
    }

    private static async Task<string?> JurisdictionOfAsync(HttpContext context, int tenantId)
    {
        if (Known.TryGetValue(tenantId, out var known) && DateTime.UtcNow - known.ReadUtc < KeepFor) return known.Code;
        var profile = await context.RequestServices.GetRequiredService<BusinessData>().GetAsync(tenantId, context.RequestAborted);
        if (profile is null) return null;
        Known[tenantId] = (profile.JurisdictionCode, DateTime.UtcNow);
        return profile.JurisdictionCode;
    }

    /// <summary>The province's site address for the "continue on" link: the configured one, else null.</summary>
    public static string? BaseUrl(HttpContext context, string jurisdictionCode) =>
        context.RequestServices.GetRequiredService<JurisdictionOptions>().BaseUrls.TryGetValue(jurisdictionCode, out var baseUrl)
            && !string.IsNullOrWhiteSpace(baseUrl) ? baseUrl.TrimEnd('/') : null;
}
