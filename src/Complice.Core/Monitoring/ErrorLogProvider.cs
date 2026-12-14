using Complice.Core.Security;
using Microsoft.Extensions.Logging;

namespace Complice.Core.Monitoring;

/// <summary>
/// Sends every error the app logs (an unhandled exception on a page, a failed background job) to the
/// <see cref="ErrorQueue"/>, which the monitoring worker saves to ops.AppError and emails to the operator
/// (roadmap #19). Logging stays as it was for the console and Application Insights; this is one more listener.
/// </summary>
public sealed class ErrorLogProvider(ErrorQueue queue) : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider? scopes;

    public ILogger CreateLogger(string categoryName) => new ErrorLogger(categoryName, queue, () => scopes);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => scopes = scopeProvider;

    public void Dispose() { }

    private sealed class ErrorLogger(string category, ErrorQueue queue, Func<IExternalScopeProvider?> scopes) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            try
            {
                queue.Add(ErrorLogEntry.From(category, state, exception, formatter(state, exception), FindRequestPath(), DateTime.UtcNow));
            }
            catch
            {
                // Logging must never break the request that logs.
            }
        }

        private string? FindRequestPath()
        {
            string? path = null;
            scopes()?.ForEachScope((scope, _) =>
            {
                if (scope is IEnumerable<KeyValuePair<string, object?>> values)
                    foreach (var (key, value) in values)
                        if (key == "RequestPath" && value is string p) path = p;
            }, (object?)null);
            return path;
        }
    }
}

/// <summary>Turns one log call into an <see cref="ErrorEntry"/>. Link tokens in addresses are masked (<see cref="TokenPaths"/>).</summary>
public static class ErrorLogEntry
{
    public static ErrorEntry From<TState>(string category, TState state, Exception? exception, string formatted, string? requestPath, DateTime seenUtc)
    {
        string? template = null;
        if (state is IEnumerable<KeyValuePair<string, object?>> values)
            template = values.FirstOrDefault(v => v.Key == "{OriginalFormat}").Value as string;

        var root = exception?.GetBaseException();
        var message = formatted;
        if (root is not null && !string.IsNullOrWhiteSpace(root.Message) && !formatted.Contains(root.Message, StringComparison.Ordinal))
            message = $"{formatted} {root.Message}";
        var site = root is null ? null : ErrorReference.Site(root);

        return new ErrorEntry(
            Source: Cut(category, 200)!,
            ExceptionType: Cut(root?.GetType().FullName, 200),
            Message: Cut(TokenPaths.Mask(message.Trim()), 1000) is { Length: > 0 } m ? m : "(no message)",
            Template: template,
            Site: site,
            Detail: Cut(TokenPaths.Mask(exception?.ToString()), 4000),
            RequestPath: Cut(TokenPaths.Mask(requestPath), 400),
            SeenUtc: seenUtc);
    }

    private static string? Cut(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];
}
