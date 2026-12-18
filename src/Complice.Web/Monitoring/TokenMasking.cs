using System.Diagnostics;
using Complice.Core.Security;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;

namespace Complice.Web.Monitoring;

/// <summary>
/// Application Insights never receives a link token: each request's address (and name) and each log message pass
/// through <see cref="TokenPaths.Mask(string)"/> before they are exported. Registered before the Azure Monitor exporter,
/// so it runs first.
/// </summary>
public static class TokenMasking
{
    public static IServiceCollection AddTokenMaskingTelemetry(this IServiceCollection services)
    {
        services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(new ActivityMasker()).AddProcessor(new PollSkipper()));
        services.ConfigureOpenTelemetryLoggerProvider(logging => logging.AddProcessor(new LogMasker()));
        return services;
    }

    private sealed class ActivityMasker : BaseProcessor<Activity>
    {
        public override void OnEnd(Activity data) => TokenPaths.Mask(data);
    }

    /// <summary>Open pages ask <see cref="DeployStatus.Path"/> every 40 seconds (roadmap item 115): not worth storing one by one.</summary>
    private sealed class PollSkipper : BaseProcessor<Activity>
    {
        public override void OnEnd(Activity data)
        {
            if (data.GetTagItem("url.path") as string == DeployStatus.Path) data.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
        }
    }

    private sealed class LogMasker : BaseProcessor<LogRecord>
    {
        public override void OnEnd(LogRecord data)
        {
            data.FormattedMessage = TokenPaths.Mask(data.FormattedMessage);
            data.Body = TokenPaths.Mask(data.Body);
        }
    }
}
