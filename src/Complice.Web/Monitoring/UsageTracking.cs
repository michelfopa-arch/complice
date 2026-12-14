using Complice.Core.Monitoring;

namespace Complice.Web.Monitoring;

/// <summary>Counts a free tool's result (roadmap #19), leaving out search engines and other robots.</summary>
public static class UsageTracking
{
    /// <summary>Counts once per result shown: the "email me this result" handler recomputes the result and is not counted again.</summary>
    public static void CountTool(this HttpContext context, string toolCode) =>
        Count(context, UsageCounter.ToolUsed, toolCode);

    /// <summary>Counts one answer of the public quiz, such as "subcontractors:yes" (roadmap #77), with the same rules as a tool.</summary>
    public static void CountQuizAnswer(this HttpContext context, string questionCode, string optionCode) =>
        Count(context, UsageCounter.QuizAnswer, $"{questionCode}:{optionCode}");

    private static void Count(HttpContext context, string eventCode, string detail)
    {
        if (string.Equals(context.Request.Query["handler"], "email", StringComparison.OrdinalIgnoreCase)) return;
        if (UsageCounter.IsRobot(context.Request.Headers.UserAgent)) return;
        context.RequestServices.GetRequiredService<UsageCounter>()
            .Count(eventCode, RequestJurisdiction.Get(context), detail);
    }
}
