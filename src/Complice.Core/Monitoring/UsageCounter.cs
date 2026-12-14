using System.Collections.Concurrent;

namespace Complice.Core.Monitoring;

/// <summary>One day's count of one event (ops.UsageDaily).</summary>
public sealed record UsageItem(DateOnly Day, string JurisdictionCode, string EventCode, string Detail, int Count);

/// <summary>
/// Counts events the web app sees but no procedure records, such as a free tool giving a result (roadmap #19).
/// Counts wait in memory and <see cref="MonitoringData.AddUsageAsync"/> saves them about once a minute; a crash loses
/// at most that minute. Events that change data (an account, a policy, a signature, a subscription) are counted by
/// their procedures instead, in the same transaction.
/// </summary>
public sealed class UsageCounter(TimeProvider clock)
{
    public const string ToolUsed = "tool.used";

    /// <summary>One answer of the public quiz, detail "question:option" (roadmap #77: demand for subcontractor documents).</summary>
    public const string QuizAnswer = "quiz.answer";

    private static readonly string[] RobotWords = ["bot", "crawl", "spider", "slurp", "preview", "monitor", "headless", "curl", "wget", "python"];

    /// <summary>Search engines, link previews and scripts: their visits are not counted.</summary>
    public static bool IsRobot(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent) || RobotWords.Any(w => userAgent.Contains(w, StringComparison.OrdinalIgnoreCase));

    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private ConcurrentDictionary<(DateOnly Day, string Jurisdiction, string Event, string Detail), int> counts = new();

    public UsageCounter() : this(TimeProvider.System) { }

    public void Count(string eventCode, string jurisdictionCode, string? detail = null)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(clock.GetUtcNow().UtcDateTime, Eastern));
        var key = (day, jurisdictionCode, eventCode, Truncate(detail ?? "", 60));
        counts.AddOrUpdate(key, 1, (_, n) => n + 1);
    }

    /// <summary>Takes every count gathered so far, leaving none.</summary>
    public IReadOnlyList<UsageItem> Drain()
    {
        var taken = Interlocked.Exchange(ref counts, new());
        return [.. taken.Select(p => new UsageItem(p.Key.Day, p.Key.Jurisdiction, p.Key.Event, p.Key.Detail, p.Value))];
    }

    /// <summary>Puts back counts that could not be saved, to try again with the next ones.</summary>
    public void Restore(IEnumerable<UsageItem> items)
    {
        foreach (var i in items)
            counts.AddOrUpdate((i.Day, i.JurisdictionCode, i.EventCode, i.Detail), i.Count, (_, n) => n + i.Count);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
