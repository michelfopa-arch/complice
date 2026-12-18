using Complice.Core.Deploys;

namespace Complice.Web;

/// <summary>
/// What open pages ask now and then (wwwroot/js/deploy-notice.js, roadmap item 115): is an update in progress? Answered from
/// memory, before sign-in is read: no query per request, and asking never extends a session.
/// </summary>
public static class DeployStatus
{
    public const string Path = "/deploy-status";

    public static async Task HandleAsync(HttpContext context, Func<Task> next)
    {
        if (context.Request.Path != Path || !HttpMethods.IsGet(context.Request.Method))
        {
            await next();
            return;
        }
        var active = await context.RequestServices.GetRequiredService<DeployNotice>().IsActiveAsync();
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.WriteAsJsonAsync(new { active });
    }
}
