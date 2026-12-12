using Complice.Core.Monitoring;

namespace Complice.Web.Monitoring;

/// <summary>Counts a free tool's result (roadmap #19), leaving out search engines and other robots.</summary>
public static class UsageTracking
{
    /// <summary>Counts once per result shown: the "email me this result" handler recomputes the result and is not counted again.</summary>
    public static void CountTool(this HttpContext context, string toolCode)
    {
        if (string.Equals(context.Request.Query["handler"], "email", StringComparison.OrdinalIgnoreCase)) return;
        if (UsageCounter.IsRobot(context.Request.Headers.UserAgent)) return;
        context.RequestServices.GetRequiredService<UsageCounter>()
            .Count(UsageCounter.ToolUsed, RequestJurisdiction.Get(context), toolCode);
    }
}
