using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Complice.Core;
using Complice.Core.Jurisdictions;
using Complice.Web;
using Complice.Web.Background;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCompliceCore(builder.Configuration);
builder.Services.AddHostedService<EmailOutboxWorker>();
builder.Services.AddSingleton<Complice.Web.Reminders.ReminderService>();
builder.Services.AddHostedService<ReminderWorker>();

// French and English (AD-15). Accented letters are written as-is in the HTML, not as &#xE9; codes.
builder.Services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.Add(new CulturePrefixConvention());
    options.Conventions.AuthorizeFolder("/App");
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
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/en/error");
    app.UseHsts();
}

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
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
