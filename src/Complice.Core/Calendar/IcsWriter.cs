using System.Text;

namespace Complice.Core.Calendar;

/// <summary>Texts the calendar file needs, in the business's language.</summary>
public sealed record IcsLabels(string CalendarName, Func<CalendarItem, string> Summary, string Description);

/// <summary>
/// Writes an iCalendar (RFC 5545) file of all-day events that Outlook, Google Calendar and Apple Calendar can
/// import once or subscribe to. Each event links back to the obligation's page in Complice.
/// </summary>
public static class IcsWriter
{
    public static string Write(IEnumerable<CalendarItem> items, IcsLabels labels, Func<CalendarItem, string> link, DateTime nowUtc)
    {
        var ics = new StringBuilder();
        Line(ics, "BEGIN:VCALENDAR");
        Line(ics, "VERSION:2.0");
        Line(ics, "PRODID:-//Complice//Compliance calendar//EN");
        Line(ics, "CALSCALE:GREGORIAN");
        Line(ics, "METHOD:PUBLISH");
        Line(ics, "X-WR-CALNAME:" + Escape(labels.CalendarName));
        // Ask subscribed calendars to read the feed again twice a day.
        Line(ics, "REFRESH-INTERVAL;VALUE=DURATION:PT12H");
        Line(ics, "X-PUBLISHED-TTL:PT12H");

        var stamp = nowUtc.ToString("yyyyMMdd'T'HHmmss'Z'");
        foreach (var item in items)
        {
            var url = link(item);
            Line(ics, "BEGIN:VEVENT");
            Line(ics, "UID:" + item.Uid);
            Line(ics, "DTSTAMP:" + stamp);
            Line(ics, "DTSTART;VALUE=DATE:" + item.Date.ToString("yyyyMMdd"));
            Line(ics, "DTEND;VALUE=DATE:" + item.Date.AddDays(1).ToString("yyyyMMdd"));
            Line(ics, "SUMMARY:" + Escape(labels.Summary(item)));
            Line(ics, "DESCRIPTION:" + Escape(labels.Description + "\n" + url));
            Line(ics, "URL:" + url);
            Line(ics, "TRANSP:TRANSPARENT");
            Line(ics, "END:VEVENT");
        }
        Line(ics, "END:VCALENDAR");
        return ics.ToString();
    }

    /// <summary>Backslash, semicolon, comma and line breaks are escaped in text values.</summary>
    internal static string Escape(string text) => text
        .Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,")
        .Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");

    /// <summary>Lines end with CRLF and are folded at 75 bytes, never inside a UTF-8 character.</summary>
    private static void Line(StringBuilder ics, string line)
    {
        var bytes = 0;
        var start = 0;
        for (var i = 0; i < line.Length; i++)
        {
            var size = char.IsHighSurrogate(line[i]) ? 4 : Encoding.UTF8.GetByteCount(line[i].ToString());
            var limit = start == 0 ? 75 : 74;   // continuation lines start with a space
            if (bytes + size > limit)
            {
                ics.Append(start == 0 ? "" : " ").Append(line, start, i - start).Append("\r\n");
                start = i;
                bytes = 0;
            }
            bytes += size;
            if (char.IsHighSurrogate(line[i])) i++;
        }
        ics.Append(start == 0 ? "" : " ").Append(line, start, line.Length - start).Append("\r\n");
    }
}
