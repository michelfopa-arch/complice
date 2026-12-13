using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace Complice.Core.Monitoring;

/// <summary>One logged error, before it is saved to ops.AppError.</summary>
public sealed record ErrorEntry(string Source, string? ExceptionType, string Message, string? Template, string? Site, string? Detail, string? RequestPath, DateTime SeenUtc)
{
    /// <summary>
    /// The kind of error: same source, exception type, message template and the method that threw (Site). The
    /// template keeps out the values (an id, an address), so the same error with different values is one row with a count.
    /// </summary>
    public string Fingerprint
    {
        get
        {
            var key = $"{Source}|{ExceptionType}|{Site}|{Template ?? Digits().Replace(Message, "#")}";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        }
    }

    /// <summary>The code the error page showed for this error (roadmap #43); null when no exception was logged.</summary>
    public string? Reference => ErrorReference.Code(ExceptionType, Site);

    private static readonly Regex DigitsPattern = new(@"\d+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static Regex Digits() => DigitsPattern;
}

/// <summary>
/// Errors logged anywhere in the app wait here until the monitoring worker saves them (roadmap #19). Bounded:
/// when the database is down and errors pile up, new ones are dropped rather than filling memory.
/// </summary>
public sealed class ErrorQueue
{
    public const int Capacity = 500;

    private readonly Channel<ErrorEntry> channel = Channel.CreateBounded<ErrorEntry>(
        new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public void Add(ErrorEntry entry) => channel.Writer.TryWrite(entry);

    public IReadOnlyList<ErrorEntry> Drain(int max = Capacity)
    {
        var list = new List<ErrorEntry>();
        while (list.Count < max && channel.Reader.TryRead(out var entry)) list.Add(entry);
        return list;
    }
}
