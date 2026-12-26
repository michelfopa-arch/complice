using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Complice.Core;
using Complice.Core.Jurisdictions;
using Complice.Web;
using Complice.Web.Auth;
using Complice.Web.Background;
using Complice.Web.Billing;
using Complice.Web.Localization;
using Complice.Web.Monitoring;
using Complice.Web.Seo;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

// No "Server: Kestrel" header: it tells an attacker what to try (roadmap #21).
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// The visitor's real address (rate limits, signature evidence): on Azure every request comes through Microsoft's front
// end, and scripts/azure-provision.ps1 sets ASPNETCORE_FORWARDEDHEADERS_ENABLED=true so .NET reads it from
// X-Forwarded-For. Locally that header is ignored, so nobody can fake an address.
builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));

builder.Services.AddCompliceCore(builder.Configuration);

// On Azure: sign-in keys kept in Blob storage so sessions survive restarts and deployments,
// and Application Insights when its connection string is set (scripts/azure-provision.ps1).
// With DataProtection:KeyVaultKeyUri (an RSA key in the app's Key Vault) each new key is stored wrapped by that key.
// Keys saved before stay readable as they are, so nobody is signed out by the switch.
if (builder.Configuration["DataProtection:BlobUri"] is { Length: > 0 } keysBlob)
{
    var credential = new Azure.Identity.DefaultAzureCredential();
    var dataProtection = builder.Services.AddDataProtection()
        .SetApplicationName("Complice")
        .PersistKeysToAzureBlobStorage(new Uri(keysBlob), credential);
    if (builder.Configuration["DataProtection:KeyVaultKeyUri"] is { Length: > 0 } wrappingKey)
        dataProtection.ProtectKeysWithAzureKeyVault(new Uri(wrappingKey), credential);
}
if (builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"] is { Length: > 0 })
{
    // First, so link tokens in addresses are masked before the exporter reads them.
    builder.Services.AddTokenMaskingTelemetry();
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}
builder.Services.AddSingleton<Complice.Web.Signing.SignatureReceiptAttachments>();
builder.Services.AddHostedService<EmailOutboxWorker>();
builder.Services.AddSingleton<Complice.Web.Reminders.ReminderService>();
builder.Services.AddSingleton<Complice.Web.Reminders.TrialEmailService>();
builder.Services.AddSingleton<Complice.Web.Reminders.PolicyUpdateEmailService>();
builder.Services.AddSingleton<Complice.Web.Reminders.SubcontractorReminderService>();
builder.Services.AddSingleton<Complice.Web.Reminders.StaffReminderService>();
builder.Services.AddSingleton<Complice.Web.Signing.ContractCompletion>();
builder.Services.AddSingleton<Complice.Web.Signing.ContractSigningFlow>();
builder.Services.AddHostedService<ReminderWorker>();
builder.Services.AddSingleton<Complice.Web.News.NewsletterService>();
builder.Services.AddSingleton(builder.Configuration.GetSection(Complice.Web.Legal.LegalOptions.SectionName).Get<Complice.Web.Legal.LegalOptions>() ?? new());
builder.Services.AddSingleton<Complice.Web.Legal.LegalInfo>();
builder.Services.AddScoped<Complice.Web.Account.BusinessExport>();
builder.Services.AddSingleton<Complice.Web.News.NewsletterSignup>();
builder.Services.AddSingleton<Complice.Web.Tools.ToolResultEmailer>();
builder.Services.AddSingleton<Complice.Web.Signing.SigningRequests>();
builder.Services.AddSingleton<Complice.Web.Admin.TestBusinessBuilder>();
builder.Services.AddHostedService<NewsletterWorker>();
builder.Services.AddHostedService<RetentionWorker>();
// The "update in progress" banner during a deploy, ended by the newly started app (roadmap item 115).
builder.Services.AddHostedService<DeployNoticeWorker>();
// The support agent (roadmap #80): off unless Support:Mailbox is set.
builder.Services.AddHostedService<SupportWorker>();

// Usage counts and the error log, with an email to the operator when a new error appears (roadmap #19).
builder.Services.AddSingleton<ILoggerProvider, Complice.Core.Monitoring.ErrorLogProvider>();
builder.Services.AddHostedService<MonitoringWorker>();

// Payments (AD-10). Without a secret key the billing page says payments are not set up, and the trial and free plan still work.
var stripe = builder.Configuration.GetSection(StripeOptions.SectionName).Get<StripeOptions>() ?? new();
builder.Services.AddSingleton(stripe);
builder.Services.AddSingleton<StripeBilling>();
builder.Services.AddSingleton<Complice.Web.Legal.TermsGate>();
builder.Services.AddSingleton<Complice.Web.Calendar.CalendarFile>();

// French and English (AD-15). Accented letters are written as-is in the HTML, not as &#xE9; codes.
builder.Services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddHttpContextAccessor();
// Québec texts where the wording differs (roadmap #28): "Key__QC" first on a Québec request.
builder.Services.AddTransient<Microsoft.Extensions.Localization.IStringLocalizer<SharedResource>, ProvinceLocalizer>();
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.Add(new CulturePrefixConvention());
    options.Conventions.AuthorizeFolder("/App");
    options.Conventions.AuthorizeFolder("/Admin");
    options.Conventions.AuthorizePage("/Account/AcceptTerms");
})
// Director decision 2026-12-16: the terms of use are accepted before any app page (Legal/TermsGate).
// Quality round 5: a form sent to a handler that does not exist answers 404, never a crash (MissingHandler).
.AddMvcOptions(options =>
{
    options.Filters.Add(new Complice.Web.MissingHandler());
    options.Filters.AddService<Complice.Web.Legal.TermsGate>();
});

// Sign-in with an email code, then a 30-day cookie (AD-11). "Continue with Google / Microsoft" only for the providers
// whose client id and secret are configured (docs/design/sign-in-providers.md); they end in the same cookie.
var signInProviders = Complice.Core.Auth.SignInProviders.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(signInProviders);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "complice-auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = Complice.Web.Auth.UserClaims.ValidateAsync;
        options.Events.OnRedirectToLogin = context =>
        {
            var language = Cultures.Current(context.HttpContext);
            var returnUrl = Uri.EscapeDataString(context.Request.PathBase + context.Request.Path + context.Request.QueryString);
            context.Response.Redirect($"/{language}/account/signin?returnUrl={returnUrl}");
            return Task.CompletedTask;
        };
    })
    .AddSignInProviders(signInProviders);
builder.Services.AddAuthorization();

// Limit sign-in requests per IP address, on top of the per-email limit in the database.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Every request, per IP address: far above what people do (a page is about five requests, and a whole office
    // shares one address at a staff meeting), but a brake on floods and scrapers. The health check is not counted.
    // RateLimits:RequestsPerMinute changes it; the local test app raises it, since every browser path comes from one address.
    var requestsPerMinute = builder.Configuration.GetValue("RateLimits:RequestsPerMinute", 600);
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        context.Request.Path.StartsWithSegments("/health")
            ? RateLimitPartition.GetNoLimiter("health")
            : RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = requestsPerMinute, Window = TimeSpan.FromMinutes(1) }));
    // Sign-in, codes and invitations: 10 a minute per address (RateLimits:SignInPerMinute). The local test app raises it:
    // its browser paths sign in many test people from one address, and crossed the limit depending on timing.
    var signInPerMinute = builder.Configuration.GetValue("RateLimits:SignInPerMinute", 10);
    options.AddPolicy("signin", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = signInPerMinute, Window = TimeSpan.FromMinutes(1) }));
    // Employee signing links: a whole team may sign from one workplace network at a staff meeting.
    // The token is 256 random bits, so this is only a brake, not a guard against guessing.
    options.AddPolicy("signing", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
    // Newsletter sign-up: each request can email someone, so few per IP address (the database also limits each email address).
    options.AddPolicy("newsletter", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // Suggested questions: a few per IP address; the database also caps the whole site per hour.
    options.AddPolicy("suggest", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // Help page: reading is never limited (people and search engines); sending the contact form is, per IP address.
    // The database also caps each email address per day and the whole site per hour.
    options.AddPolicy("contact", context => HttpMethods.IsPost(context.Request.Method)
        ? RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) })
        : RateLimitPartition.GetNoLimiter("read"));
    // Free public tools and the calendar feed: generous for people, a brake for scrapers. RateLimits:ToolsPerMinute changes
    // it; the local test app raises it, since its browser paths open every tool page in both languages from one address.
    var toolsPerMinute = builder.Configuration.GetValue("RateLimits:ToolsPerMinute", 30);
    options.AddPolicy("tools", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = toolsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// The admin page requires the operator to sign in with Operator:SignInMethod (Microsoft by default). When that provider
// is not configured here, any method is accepted rather than locking the operator out: said at each start as an error,
// which the operator receives by email.
var operatorOptions = app.Services.GetRequiredService<Complice.Core.Admin.OperatorOptions>();
if (operatorOptions.RequiredMethodMissing(signInProviders.IsEnabled))
{
    app.Logger.LogError("Operator:SignInMethod is {Method} but that sign-in is not configured: the admin page accepts any sign-in method.",
        operatorOptions.SignInMethod);
}

// Security headers on every response, error pages included (roadmap #21, AD-27).
// Seo:NoIndex keeps the site out of search engines while it is private (scripts/azure-provision.ps1), except the page
// groups Seo:IndexAllowList opens on one province's domain: the X-Robots-Tag header is decided per request below.
var securityHeaders = Complice.Core.Security.SecurityHeaders.ForEveryResponse(app.Environment.IsDevelopment());
var seoOptions = app.Services.GetRequiredService<Complice.Core.Seo.SeoOptions>();
var jurisdictionOptions = app.Services.GetRequiredService<Complice.Core.Jurisdictions.JurisdictionOptions>();
foreach (var unknown in Complice.Core.Seo.SeoRules.UnknownGroups(seoOptions))
    app.Logger.LogWarning("Seo:IndexAllowList names {Group}, which is not a page group: it opens nothing.", unknown);
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        foreach (var (name, value) in securityHeaders) headers[name] = value;
        // Never listed, launch or not: private addresses (the app, account and token links) and any address that is
        // not a province domain (the azurewebsites.net name), whose pages would copy the real sites (docs/seo). While
        // the site is private, every page but those of the province's Seo:IndexAllowList. Never on robots.txt and sitemap.xml.
        if (Complice.Core.Seo.SeoRules.RobotsHeader(seoOptions, jurisdictionOptions, context.Request.Host.Host, context.Request.Path.Value) is { } robotsTag)
            headers["X-Robots-Tag"] = robotsTag;
        if (Complice.Core.Security.SecurityHeaders.NoStore(
                context.Request.Path, context.User.Identity?.IsAuthenticated == true, headers.ContainsKey("Cache-Control")))
        {
            headers.CacheControl = "no-store";
            headers.Pragma = "no-cache";
        }
        return Task.CompletedTask;
    });
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

// An unknown address, too many requests or a crash shows the error page in the visitor's language (roadmap #20):
// "/error" becomes "/fr/error" when the address that failed was French.
app.UseStatusCodePagesWithReExecute("/error");
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/error")
    {
        var failed = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodeReExecuteFeature>()?.OriginalPath
            ?? context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>()?.Path ?? "";
        var first = failed.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        var language = Cultures.IsSupported(first) ? first! : Cultures.ForVisitor(context, RequestJurisdiction.Get(context));
        context.Request.Path = $"/{language}/error";
    }
    await next();
});

app.UseHttpsRedirection();

// The request's domain picks the province (AD-5).
app.Use(async (context, next) =>
{
    var resolver = context.RequestServices.GetRequiredService<JurisdictionResolver>();
    context.Items[RequestJurisdiction.ItemKey] = resolver.Resolve(context.Request.Host.Host, context.Request.Query["jurisdiction"]);
    // Roadmap #98: tools that ask for /favicon.ico without reading the page get the icon of this domain's province.
    if (context.Request.Path == "/favicon.ico")
        context.Request.Path = Complice.Core.Seo.SiteIcons.For(RequestJurisdiction.Get(context)).Ico;
    // Roadmap #91: a province's sample documents only from its own domain (Québec content never from the Ontario one).
    if (Complice.Core.Seo.SampleDocuments.IsOtherProvince(context.Request.Path.Value, RequestJurisdiction.Get(context)))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});

app.UseRouting();

app.UseRequestLocalization(options =>
{
    var cultures = Cultures.Supported.Select(Cultures.ToCultureInfo).ToList();
    options.DefaultRequestCulture = new RequestCulture(cultures[0]);
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.RequestCultureProviders = [new RouteCultureProvider()];
});

// Remember the language the visitor chose, for their next visit to "/".
app.Use(async (context, next) =>
{
    if (context.GetRouteValue(Cultures.RouteKey) is string language && Cultures.IsSupported(language)
        && context.Request.Cookies[Cultures.CookieName] != language)
    {
        context.Response.Cookies.Append(Cultures.CookieName, language, new CookieOptions
        {
            MaxAge = TimeSpan.FromDays(365), HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, IsEssential = true,
        });
    }
    await next();
});

app.UseRateLimiter();
// Open pages ask whether an update is in progress (roadmap item 115): before sign-in, which it neither needs nor extends.
app.Use(DeployStatus.HandleAsync);
// A short address typed from a flyer, a call or a video ("complicequebec.ca/pilot") goes to the same page in the
// visitor's language, as "/" does, instead of "not found". Only GET and HEAD, only when nothing else answers it, and
// never a file name (bots asking for /wp-login.php still get 404).
app.Use(async (context, next) =>
{
    if (context.GetEndpoint() is null && (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
        && Complice.Core.Seo.LanguageRedirect.For(context.Request.Path.Value, Cultures.ForVisitor(context, RequestJurisdiction.Get(context))) is { } target)
    {
        context.Response.Redirect(target + context.Request.QueryString);
        return;
    }
    await next();
});
app.UseAuthentication();
// A business's pages open only on its own province's site (AD-5); the other site shows where to continue.
app.Use(Complice.Web.ProvinceSite.GuardAsync);
app.UseAuthorization();

app.MapMethods("/", [HttpMethods.Get, HttpMethods.Head], (HttpContext context) =>
    Results.Redirect($"/{Cultures.ForVisitor(context, RequestJurisdiction.Get(context))}"));
app.MapHealthChecks("/health");
// The commit this app was built from (commit.txt, written by the Deploy workflow; the repository is public): the deploy
// waits until it shows the new commit, instead of trusting the deploy tracker (false failure 2026-12-20).
var builtFrom = File.Exists(Path.Combine(AppContext.BaseDirectory, "commit.txt"))
    ? File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "commit.txt")).Trim() : "local";
app.MapGet("/health/commit", () => Results.Text(builtFrom));
app.MapSeo();
Complice.Web.Calendar.CalendarFile.Map(app);

// Stripe calls this after each subscription change. Anonymous: the Stripe signature is the proof.
app.MapPost("/stripe/webhook", async (HttpContext context, StripeBilling billing, ILogger<StripeBilling> logger) =>
{
    // Stripe reads the status code only: no error page in the response.
    if (context.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>() is { } pages) pages.Enabled = false;
    using var reader = new StreamReader(context.Request.Body);
    var json = await reader.ReadToEndAsync(context.RequestAborted);
    try
    {
        var applied = await billing.HandleWebhookAsync(json, context.Request.Headers["Stripe-Signature"].ToString(), context.RequestAborted);
        logger.LogInformation("Stripe webhook handled, applied: {Applied}.", applied);
        return Results.Ok();
    }
    catch (Stripe.StripeException ex)
    {
        logger.LogWarning(ex, "Stripe webhook refused: bad signature.");
        return Results.BadRequest();
    }
    catch (InvalidOperationException ex)
    {
        logger.LogError(ex, "Stripe webhook received but Stripe is not configured here; Stripe will retry.");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}).DisableAntiforgery();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
