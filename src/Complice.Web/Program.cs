using Complice.Core;
using Complice.Core.Jurisdictions;
using Complice.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCompliceCore(builder.Configuration);
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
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
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
