using System.Security.Claims;
using Microsoft.Extensions.Configuration;

namespace Complice.Core.Auth;

/// <summary>
/// "Continue with Google" and "Continue with Microsoft" (docs/design/sign-in-providers.md). Each provider is off
/// unless both its client id and secret are configured (Authentication:Google:ClientId and :ClientSecret, likewise
/// for Microsoft): user secrets on a laptop, Key Vault references on Azure (scripts/azure-signin-apps.ps1).
/// </summary>
public sealed class SignInProviders
{
    public const string Google = "Google";
    public const string Microsoft = "Microsoft";

    /// <summary>Every provider the app knows, in the order the buttons appear.</summary>
    public static readonly IReadOnlyList<string> Known = [Google, Microsoft];

    private readonly Dictionary<string, (string ClientId, string ClientSecret)> _enabled;

    private SignInProviders(Dictionary<string, (string, string)> enabled) => _enabled = enabled;

    public static SignInProviders FromConfiguration(IConfiguration configuration)
    {
        var enabled = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        foreach (var name in Known)
        {
            var id = configuration[$"Authentication:{name}:ClientId"]?.Trim();
            var secret = configuration[$"Authentication:{name}:ClientSecret"]?.Trim();
            // A Key Vault reference to a missing secret reaches the app as its literal text: treat it as not configured.
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(secret) || secret.StartsWith("@Microsoft.KeyVault(", StringComparison.Ordinal)) continue;
            enabled[name] = (id, secret);
        }
        return new SignInProviders(enabled);
    }

    /// <summary>The configured providers, in button order. Empty: no buttons, only the email code.</summary>
    public IReadOnlyList<string> Enabled => Known.Where(_enabled.ContainsKey).ToList();

    public bool IsEnabled(string? name) => name is not null && _enabled.ContainsKey(name);

    public (string ClientId, string ClientSecret) Credentials(string name) => _enabled[name];

    /// <summary>Where the provider sends the person back, on the same domain they started from (so the province is kept).</summary>
    public static string CallbackPath(string name) => name switch
    {
        Google => "/signin-google",
        Microsoft => "/signin-microsoft",
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown sign-in provider."),
    };

    /// <summary>
    /// QA2-019: the provider's page in the site's language, not the browser's: ui_locales (OpenID Connect, read by
    /// Microsoft) and, for Google, hl. Canadian English or French.
    /// </summary>
    public static IReadOnlyList<(string Name, string Value)> LocaleParameters(string name, string culture)
    {
        var locale = culture == "fr" ? "fr-CA" : "en-CA";
        return name == Google ? [("ui_locales", locale), ("hl", locale)] : [("ui_locales", locale)];
    }

    /// <summary>The OpenID Connect authority. Microsoft: the "common" endpoint, personal and work or school accounts.</summary>
    public static string Authority(string name) => name switch
    {
        Google => "https://accounts.google.com",
        Microsoft => "https://login.microsoftonline.com/common/v2.0",
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown sign-in provider."),
    };
}

/// <summary>The only thing taken from a provider: a verified email address.</summary>
public static class ExternalEmail
{
    /// <summary>The Microsoft tenant of personal accounts (Outlook.com, Hotmail).</summary>
    public const string PersonalAccountsTenant = "9188040d-6c67-4c5b-b112-36a304b66dad";

    /// <summary>
    /// The normalized email, when the provider vouches for it. Google: the id token's email_verified must be true.
    /// Microsoft: a personal account (Outlook.com, Hotmail: its own tenant) owns its address; a work account counts only
    /// when the token says the email domain is verified (xms_edov true), so a tenant admin cannot claim someone else's
    /// address (Director decision 2026-12-13, the stricter choice of the design note).
    /// </summary>
    public static bool TryGetVerified(string provider, ClaimsPrincipal? principal, out string email)
    {
        email = "";
        if (principal is null) return false;
        var raw = principal.FindFirst("email")?.Value ?? principal.FindFirst(ClaimTypes.Email)?.Value;
        if (!LoginCodes.TryNormalizeEmail(raw, out var normalized)) return false;

        var tenant = principal.FindFirst("tid")?.Value ?? principal.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value;
        var verified = provider switch
        {
            SignInProviders.Google => IsTrue(principal.FindFirst("email_verified")?.Value),
            SignInProviders.Microsoft => string.Equals(tenant, PersonalAccountsTenant, StringComparison.OrdinalIgnoreCase)
                                         || IsTrue(principal.FindFirst("xms_edov")?.Value),
            _ => false,
        };
        if (!verified) return false;
        email = normalized;
        return true;
    }

    private static bool IsTrue(string? value) => value is not null && (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1");
}

/// <summary>
/// Microsoft's "common" endpoint: each token's issuer names the account's own tenant, so the usual fixed-issuer check
/// cannot apply. The issuer must be exactly Microsoft's v2.0 issuer for the tenant id the token carries.
/// </summary>
public static class MicrosoftIssuer
{
    public static bool IsValid(string? issuer, string? tenantId) =>
        issuer is not null && Guid.TryParse(tenantId, out var tid)
        && string.Equals(issuer, $"https://login.microsoftonline.com/{tid:D}/v2.0", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// What travels through the provider round trip, inside the protected state (signed and encrypted by ASP.NET Core):
/// the language, the province of the domain the person started on, and where to go after signing in.
/// </summary>
public static class ExternalSignInState
{
    public const string CultureKey = "complice:culture";
    public const string JurisdictionKey = "complice:jurisdiction";
    public const string ReturnUrlKey = "complice:returnUrl";

    public static void Write(IDictionary<string, string?> items, string culture, string jurisdiction, string? returnUrl)
    {
        items[CultureKey] = culture;
        items[JurisdictionKey] = jurisdiction;
        items[ReturnUrlKey] = IsLocalUrl(returnUrl) ? returnUrl : null;
    }

    /// <summary>
    /// Where to send the person once signed in, or null when the round trip did not come back to the province it
    /// started from (it cannot, normally: the callback address is on the same domain).
    /// </summary>
    public static ExternalSignInTarget? Read(IDictionary<string, string?>? items, string currentJurisdiction, IReadOnlyCollection<string> cultures)
    {
        if (items is null || !items.TryGetValue(JurisdictionKey, out var jurisdiction)
            || !string.Equals(jurisdiction, currentJurisdiction, StringComparison.OrdinalIgnoreCase))
            return null;
        var culture = items.TryGetValue(CultureKey, out var c) && c is not null && cultures.Contains(c) ? c : cultures.First();
        items.TryGetValue(ReturnUrlKey, out var returnUrl);
        return new ExternalSignInTarget(culture, jurisdiction!, IsLocalUrl(returnUrl) ? returnUrl! : $"/{culture}/app");
    }

    /// <summary>A path on this site ("/en/app/..."), never another site ("//evil.example", "/\evil.example", "https://...").</summary>
    public static bool IsLocalUrl(string? url) =>
        !string.IsNullOrEmpty(url) && url[0] == '/'
        && (url.Length == 1 || url[1] is not ('/' or '\\'))
        && !url.Any(c => char.IsControl(c) || c == '\\');
}

public sealed record ExternalSignInTarget(string Culture, string Jurisdiction, string RedirectTo);
