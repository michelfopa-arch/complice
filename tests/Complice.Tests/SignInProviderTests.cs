using System.Security.Claims;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace Complice.Tests;

/// <summary>"Continue with Google / Microsoft" (docs/design/sign-in-providers.md), with fake claims: no real provider.</summary>
public class SignInProviderTests
{
    private static SignInProviders Providers(Dictionary<string, string?> values) =>
        SignInProviders.FromConfiguration(new ConfigurationBuilder().AddInMemoryCollection(values).Build());

    private static ClaimsPrincipal Principal(params (string Type, string Value)[] claims) =>
        new(new ClaimsIdentity(claims.Select(c => new Claim(c.Type, c.Value)), "fake"));

    [Fact]
    public void Nothing_configured_means_no_buttons()
    {
        var providers = Providers([]);
        Assert.Empty(providers.Enabled);
        Assert.False(providers.IsEnabled(SignInProviders.Google));
        Assert.False(providers.IsEnabled(SignInProviders.Microsoft));
    }

    /// <summary>QA2-019: on a French page, the provider's page opens in French whatever the browser's language.</summary>
    [Fact]
    public void The_provider_page_opens_in_the_site_language()
    {
        Assert.Equal([("ui_locales", "fr-CA")], SignInProviders.LocaleParameters(SignInProviders.Microsoft, "fr"));
        Assert.Equal([("ui_locales", "en-CA")], SignInProviders.LocaleParameters(SignInProviders.Microsoft, "en"));
        Assert.Equal([("ui_locales", "fr-CA"), ("hl", "fr-CA")], SignInProviders.LocaleParameters(SignInProviders.Google, "fr"));
        var web = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Web", "Auth", "ExternalSignIn.cs"));
        Assert.Contains("SignInProviders.LocaleParameters(name, Cultures.Current(context.HttpContext))", web);
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    [Fact]
    public void A_provider_needs_both_its_client_id_and_secret()
    {
        var providers = Providers(new()
        {
            ["Authentication:Google:ClientId"] = "google-id",
            ["Authentication:Microsoft:ClientId"] = "microsoft-id",
            ["Authentication:Microsoft:ClientSecret"] = "  ",
        });
        Assert.Empty(providers.Enabled);
    }

    [Fact]
    public void A_key_vault_reference_to_a_missing_secret_is_not_a_secret()
    {
        var providers = Providers(new()
        {
            ["Authentication:Microsoft:ClientId"] = "microsoft-id",
            ["Authentication:Microsoft:ClientSecret"] = "@Microsoft.KeyVault(VaultName=kv;SecretName=SignInMicrosoftClientSecret)",
        });
        Assert.Empty(providers.Enabled);
    }

    [Fact]
    public void Only_configured_providers_get_a_button_in_a_fixed_order()
    {
        var providers = Providers(new()
        {
            ["Authentication:Microsoft:ClientId"] = "microsoft-id",
            ["Authentication:Microsoft:ClientSecret"] = "microsoft-secret",
            ["Authentication:Google:ClientId"] = "google-id",
            ["Authentication:Google:ClientSecret"] = "google-secret",
        });
        Assert.Equal([SignInProviders.Google, SignInProviders.Microsoft], providers.Enabled);
        Assert.Equal(("google-id", "google-secret"), providers.Credentials(SignInProviders.Google));
        Assert.False(providers.IsEnabled("Facebook"));
        Assert.False(providers.IsEnabled(null));

        var googleOnly = Providers(new() { ["Authentication:Google:ClientId"] = "id", ["Authentication:Google:ClientSecret"] = "secret" });
        Assert.Equal([SignInProviders.Google], googleOnly.Enabled);
    }

    [Fact]
    public void Callback_paths_and_authorities()
    {
        Assert.Equal("/signin-google", SignInProviders.CallbackPath(SignInProviders.Google));
        Assert.Equal("/signin-microsoft", SignInProviders.CallbackPath(SignInProviders.Microsoft));
        Assert.Equal("https://login.microsoftonline.com/common/v2.0", SignInProviders.Authority(SignInProviders.Microsoft));
    }

    [Fact]
    public void Google_email_is_taken_only_when_verified()
    {
        Assert.True(ExternalEmail.TryGetVerified(SignInProviders.Google,
            Principal(("email", " Sophie@Example.com "), ("email_verified", "true"), ("name", "Sophie")), out var email));
        Assert.Equal("sophie@example.com", email);

        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Google, Principal(("email", "sophie@example.com"), ("email_verified", "false")), out email));
        Assert.Equal("", email);
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Google, Principal(("email", "sophie@example.com")), out _));
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Google, Principal(("email_verified", "true")), out _));
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Google, Principal(("email", "not an email"), ("email_verified", "true")), out _));
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Google, null, out _));
    }

    [Fact]
    public void Microsoft_email_is_taken_from_personal_accounts_and_from_work_accounts_with_a_verified_domain()
    {
        const string personal = ExternalEmail.PersonalAccountsTenant, work = "72f988bf-86f1-41af-91ab-2d7cd011db47";
        Assert.True(ExternalEmail.TryGetVerified(SignInProviders.Microsoft, Principal(("email", "Owner@Outlook.com"), ("tid", personal)), out var email));
        Assert.Equal("owner@outlook.com", email);
        Assert.True(ExternalEmail.TryGetVerified(SignInProviders.Microsoft, Principal(("email", "owner@contoso.ca"), ("tid", work), ("xms_edov", "true")), out _));
        // A work account without the verified-domain flag is refused: its admin could have set any address.
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Microsoft, Principal(("email", "owner@contoso.ca"), ("tid", work)), out _));
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Microsoft, Principal(("email", "owner@contoso.ca")), out _));
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Microsoft, Principal(("email", "owner@contoso.ca"), ("xms_edov", "false")), out _));
        Assert.False(ExternalEmail.TryGetVerified(SignInProviders.Microsoft, Principal(("preferred_username", "owner@contoso.ca")), out _));
    }

    [Fact]
    public void An_unknown_provider_gives_no_email() =>
        Assert.False(ExternalEmail.TryGetVerified("Facebook", Principal(("email", "a@example.com"), ("email_verified", "true")), out _));

    [Fact]
    public void Microsoft_issuer_must_match_the_token_tenant()
    {
        var tid = Guid.NewGuid().ToString();
        Assert.True(MicrosoftIssuer.IsValid($"https://login.microsoftonline.com/{tid}/v2.0", tid));
        Assert.False(MicrosoftIssuer.IsValid($"https://login.microsoftonline.com/{Guid.NewGuid()}/v2.0", tid));
        Assert.False(MicrosoftIssuer.IsValid($"https://evil.example/{tid}/v2.0", tid));
        Assert.False(MicrosoftIssuer.IsValid("https://login.microsoftonline.com/{tenantid}/v2.0", "{tenantid}"));
        Assert.False(MicrosoftIssuer.IsValid(null, tid));
    }

    [Fact]
    public void The_province_language_and_return_address_are_kept()
    {
        var items = new Dictionary<string, string?>();
        ExternalSignInState.Write(items, "fr", "QC", "/fr/app/policies");

        var target = ExternalSignInState.Read(items, "QC", ["en", "fr"]);

        Assert.NotNull(target);
        Assert.Equal("QC", target.Jurisdiction);
        Assert.Equal("fr", target.Culture);
        Assert.Equal("/fr/app/policies", target.RedirectTo);
    }

    [Fact]
    public void Coming_back_on_another_province_domain_is_refused()
    {
        var items = new Dictionary<string, string?>();
        ExternalSignInState.Write(items, "fr", "QC", null);
        Assert.Null(ExternalSignInState.Read(items, "ON", ["en", "fr"]));
        Assert.Null(ExternalSignInState.Read(new Dictionary<string, string?>(), "ON", ["en", "fr"]));
        Assert.Null(ExternalSignInState.Read(null, "ON", ["en", "fr"]));
    }

    [Fact]
    public void The_callback_lands_on_the_domain_of_the_province()
    {
        // The provider sends the person back to the callback path on the host they started from.
        var resolver = new JurisdictionResolver(new JurisdictionOptions
        {
            Hosts = new(StringComparer.OrdinalIgnoreCase)
            {
                ["compliceontario.ca"] = "ON", ["www.compliceontario.ca"] = "ON",
                ["complicequebec.ca"] = "QC", ["www.complicequebec.ca"] = "QC",
            },
        });
        foreach (var provider in SignInProviders.Known)
        {
            var qc = new Uri($"https://www.complicequebec.ca{SignInProviders.CallbackPath(provider)}");
            var on = new Uri($"https://compliceontario.ca{SignInProviders.CallbackPath(provider)}");
            Assert.Equal("QC", resolver.Resolve(qc.Host));
            Assert.Equal("ON", resolver.Resolve(on.Host));
        }
    }

    [Theory]
    [InlineData("//evil.example/x")]
    [InlineData("/\\evil.example")]
    [InlineData("https://evil.example")]
    [InlineData("/en/app\\..\\x")]
    [InlineData("")]
    [InlineData(null)]
    public void Never_redirects_to_another_site(string? returnUrl)
    {
        var items = new Dictionary<string, string?>();
        ExternalSignInState.Write(items, "en", "ON", returnUrl);
        Assert.Equal("/en/app", ExternalSignInState.Read(items, "ON", ["en", "fr"])!.RedirectTo);

        // Even if the stored value were tampered with, it is checked again on the way back.
        items[ExternalSignInState.ReturnUrlKey] = returnUrl;
        Assert.Equal("/en/app", ExternalSignInState.Read(items, "ON", ["en", "fr"])!.RedirectTo);
    }

    [Fact]
    public void An_unknown_language_falls_back_to_the_first()
    {
        var items = new Dictionary<string, string?>();
        ExternalSignInState.Write(items, "de", "ON", null);
        Assert.Equal("en", ExternalSignInState.Read(items, "ON", ["en", "fr"])!.Culture);
    }
}

/// <summary>A verified provider email against the local database: the same account as the email code.</summary>
public class SignInVerifiedEmailDatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly AuthData _auth = new(Connections);
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            DELETE FROM auth.LoginCode WHERE Email = @Email;
            DELETE FROM auth.AppUser WHERE Email = @Email;
            """, new { Email = _email });
    }

    [Fact]
    public async Task A_verified_email_maps_to_the_existing_account()
    {
        // The account was made with an email code first.
        var code = LoginCodes.GenerateCode();
        await _auth.CreateLoginCodeAsync(_email, code, LoginCodes.GenerateLinkToken(), "fr", new EmailMessage(_email, "Test code", "<p>test</p>", "test"));
        var byCode = (await _auth.VerifyCodeAsync(_email, code)).User!;

        var byProvider = await _auth.SignInVerifiedEmailAsync(_email, "en");

        Assert.Equal(byCode.UserId, byProvider.UserId);
        Assert.Equal(byCode.PublicId, byProvider.PublicId);
        Assert.Equal("fr", byProvider.PreferredCulture);   // the account's language is not changed by the provider
    }

    [Fact]
    public async Task A_new_verified_email_starts_the_same_sign_up_once()
    {
        var first = await _auth.SignInVerifiedEmailAsync(_email, "fr");
        Assert.Equal(_email, first.Email);
        Assert.Equal("fr", first.PreferredCulture);
        Assert.Null(first.TenantId);   // no business yet: the app sends the person to set it up, as after an email code
        Assert.Equal(UserRoles.Owner, first.Role);

        var again = await _auth.SignInVerifiedEmailAsync(_email, "en");
        Assert.Equal(first.UserId, again.UserId);

        await using var connection = await Connections.OpenAsync();
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM auth.AppUser WHERE Email = @Email", new { Email = _email }));
        Assert.NotNull(await connection.ExecuteScalarAsync<DateTime?>("SELECT LastSignInUtc FROM auth.AppUser WHERE Email = @Email", new { Email = _email }));
    }
}
