using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Complice.Core;
using Complice.Core.Jurisdictions;
using Complice.Web;
using Complice.Web.Background;
using Complice.Web.Billing;
using Complice.Web.Localization;
using Complice.Web.Seo;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCompliceCore(builder.Configuration);

// On Azure: sign-in keys kept in Blob storage so sessions survive restarts and deployments,
// and Application Insights when its connection string is set (scripts/azure-provision.ps1).
if (builder.Configuration["DataProtection:BlobUri"] is { Length: > 0 } keysBlob)
{
    builder.Services.AddDataProtection()
        .SetApplicationName("Complice")
        .PersistKeysToAzureBlobStorage(new Uri(keysBlob), new Azure.Identity.DefaultAzureCredential());
}
if (builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"] is { Length: > 0 })
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}
builder.Services.AddHostedService<EmailOutboxWorker>();
builder.Services.AddSingleton<Complice.Web.Reminders.ReminderService>();
builder.Services.AddHostedService<ReminderWorker>();
builder.Services.AddSingleton<Complice.Web.News.NewsletterService>();
builder.Services.AddSingleton(builder.Configuration.GetSection(Complice.Web.Legal.LegalOptions.SectionName).Get<Complice.Web.Legal.LegalOptions>() ?? new());
builder.Services.AddSingleton<Complice.Web.Legal.LegalInfo>();
builder.Services.AddScoped<Complice.Web.Account.BusinessExport>();
builder.Services.AddSingleton<Complice.Web.News.NewsletterSignup>();
builder.Services.AddSingleton<Complice.Web.Tools.ToolResultEmailer>();
builder.Services.AddHostedService<NewsletterWorker>();
builder.Services.AddHostedService<RetentionWorker>();

// Usage counts and the error log, with an email to the operator when a new error appears (roadmap #19).
builder.Services.AddSingleton<ILoggerProvider, Complice.Core.Monitoring.ErrorLogProvider>();
builder.Services.AddHostedService<MonitoringWorker>();

// Payments (AD-10). Without a secret key the billing page says payments are not set up, and the trial and free plan still work.
var stripe = builder.Configuration.GetSection(StripeOptions.SectionName).Get<StripeOptions>() ?? new();
builder.Services.AddSingleton(stripe);
builder.Services.AddSingleton<StripeBilling>();
builder.Services.AddSingleton<Complice.Web.Calendar.CalendarFile>();

// French and English (AD-15). Accented letters are written as-is in the HTML, not as &#xE9; codes.
builder.Services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.Add(new CulturePrefixConvention());
    options.Conventions.AuthorizeFolder("/App");
    options.Conventions.AuthorizeFolder("/Admin");
});

// Sign-in with an email code, then a 30-day cookie (AD-11).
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
    });
builder.Services.AddAuthorization();

// Limit sign-in requests per IP address, on top of the per-email limit in the database.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("signin", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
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
    // Free public tools: generous for people, a brake for scrapers.
    options.AddPolicy("tools", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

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
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", (HttpContext context) =>
    Results.Redirect($"/{Cultures.ForVisitor(context, RequestJurisdiction.Get(context))}"));
app.MapHealthChecks("/health");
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
