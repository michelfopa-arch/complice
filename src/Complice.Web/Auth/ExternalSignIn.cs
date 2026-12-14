using Complice.Core.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Complice.Web.Auth;

/// <summary>
/// "Continue with Google / Microsoft" (docs/design/sign-in-providers.md): OpenID Connect, code flow with PKCE, state
/// and nonce checked by ASP.NET Core. Only a verified email is taken; it signs in exactly as an email code does, into
/// the same 30-day cookie. No provider token or profile is kept: the provider's ticket is never stored.
/// </summary>
public static class ExternalSignIn
{
    /// <summary>The value of ?external= on the sign-in page after a refused or failed round trip.</summary>
    public const string Unverified = "unverified";
    public const string Failed = "failed";

    /// <summary>Adds one OpenID Connect scheme per configured provider; none when nothing is configured.</summary>
    public static AuthenticationBuilder AddSignInProviders(this AuthenticationBuilder builder, SignInProviders providers)
    {
        foreach (var name in providers.Enabled)
        {
            var (clientId, clientSecret) = providers.Credentials(name);
            builder.AddOpenIdConnect(name, name, options =>
            {
                options.Authority = SignInProviders.Authority(name);
                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                options.CallbackPath = SignInProviders.CallbackPath(name);
                // Never used for signing in (OnTicketReceived handles the response), but each scheme needs its own paths.
                options.SignedOutCallbackPath = $"/signout-callback-{name.ToLowerInvariant()}";
                options.RemoteSignOutPath = $"/signout-{name.ToLowerInvariant()}";
                options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = OpenIdConnectResponseMode.Query;
                options.UsePkce = true;
                options.SaveTokens = false;
                options.GetClaimsFromUserInfoEndpoint = false;
                options.MapInboundClaims = false;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("email");
                options.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(10);
                if (name == SignInProviders.Microsoft)
                {
                    // The common endpoint: the issuer names each account's own tenant (MicrosoftIssuer).
                    options.TokenValidationParameters.IssuerValidator = (issuer, token, _) =>
                        MicrosoftIssuer.IsValid(issuer, (token as JsonWebToken)?.TryGetPayloadValue<string>("tid", out var tid) == true ? tid : null)
                            ? issuer
                            : throw new SecurityTokenInvalidIssuerException("The token's issuer does not match its Microsoft tenant.");
                }
                options.Events.OnRedirectToIdentityProvider = context =>
                {
                    // Shared office computers: always let the person pick the account.
                    context.ProtocolMessage.Prompt = "select_account";
                    foreach (var (parameter, value) in SignInProviders.LocaleParameters(name, Cultures.Current(context.HttpContext)))
                        context.ProtocolMessage.SetParameter(parameter, value);
                    return Task.CompletedTask;
                };
                options.Events.OnTicketReceived = OnTicketReceivedAsync;
                options.Events.OnRemoteFailure = OnRemoteFailureAsync;
            });
        }
        return builder;
    }

    /// <summary>The properties of the challenge: language, province and return address travel in the protected state.</summary>
    public static AuthenticationProperties ChallengeProperties(HttpContext context, string? returnUrl)
    {
        var culture = Cultures.Current(context);
        var properties = new AuthenticationProperties { RedirectUri = $"/{culture}/app" };
        ExternalSignInState.Write(properties.Items, culture, RequestJurisdiction.Get(context), returnUrl);
        return properties;
    }

    private static async Task OnTicketReceivedAsync(TicketReceivedContext context)
    {
        context.HandleResponse();   // the provider's ticket is never signed in or stored
        var http = context.HttpContext;
        var target = ExternalSignInState.Read(context.Properties?.Items, RequestJurisdiction.Get(http), Cultures.Supported);
        var culture = target?.Culture ?? Cultures.Current(http);
        var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ExternalSignIn));

        if (target is null)
        {
            logger.LogWarning("{Provider} sign-in refused: it came back to another province's domain.", context.Scheme.Name);
            context.Response.Redirect(SignInPage(culture, Failed));
            return;
        }
        if (!ExternalEmail.TryGetVerified(context.Scheme.Name, context.Principal, out var email))
        {
            logger.LogWarning("{Provider} sign-in refused: no verified email.", context.Scheme.Name);
            context.Response.Redirect(SignInPage(culture, Unverified));
            return;
        }

        var user = await http.RequestServices.GetRequiredService<AuthData>().SignInVerifiedEmailAsync(email, culture, http.RequestAborted);
        await UserClaims.SignInAsync(http, user, context.Scheme.Name);   // "Google" or "Microsoft" (SignInMethods)
        context.Response.Redirect(target.RedirectTo);
    }

    private static Task OnRemoteFailureAsync(RemoteFailureContext context)
    {
        // Cancelled at the provider, expired state, bad token: back to the sign-in page, where the email code still works.
        context.HandleResponse();
        var http = context.HttpContext;
        http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ExternalSignIn))
            .LogWarning("{Provider} sign-in failed: {Reason}", context.Scheme.Name, context.Failure?.Message);
        var culture = context.Properties?.Items.TryGetValue(ExternalSignInState.CultureKey, out var c) == true && Cultures.IsSupported(c)
            ? c! : Cultures.Current(http);
        context.Response.Redirect(SignInPage(culture, Failed));
        return Task.CompletedTask;
    }

    private static string SignInPage(string culture, string external) => $"/{culture}/account/signin?external={external}";
}
