using System.Net;
using System.Text;
using Complice.Core.Email;

namespace Complice.Core.Monitoring;

/// <summary>The email to the operator about new or returning errors (roadmap #19). In English: it is for the operator.</summary>
public static class ErrorAlertEmail
{
    public static EmailMessage Build(IReadOnlyList<AppErrorRow> errors, string? adminUrl)
    {
        var first = errors[0];
        var subject = errors.Count == 1
            ? $"[Complice] Error: {Short(first.Message, 120)}"
            : $"[Complice] {errors.Count} errors, latest: {Short(first.Message, 100)}";

        var text = new StringBuilder();
        var html = new StringBuilder("<div style=\"font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:680px\">");
        text.Append("The web app logged these errors. Each kind of error is emailed at most once an hour.\n\n");
        html.Append("<p>The web app logged these errors. Each kind of error is emailed at most once an hour.</p>");
        foreach (var e in errors)
        {
            var status = e.IsNew ? "New" : "Again";
            var when = $"{e.Count} {(e.Count == 1 ? "time" : "times")}, first {e.FirstSeenUtc:yyyy-MM-dd HH:mm} UTC, last {e.LastSeenUtc:yyyy-MM-dd HH:mm} UTC";
            text.Append($"[{status}] {e.Message}\n  {e.ExceptionType ?? "-"} in {e.Source}\n  Page: {e.RequestPath ?? "-"}\n  {when}\n\n");
            html.Append("<div style=\"border-left:3px solid #b42318;padding-left:12px;margin:12px 0\">")
                .Append($"<p style=\"margin:0\"><b>{status}:</b> {Enc(e.Message)}</p>")
                .Append($"<p style=\"margin:4px 0;color:#5b6770;font-size:13px\">{Enc(e.ExceptionType ?? "-")} in {Enc(e.Source)}<br>Page: {Enc(e.RequestPath ?? "-")}<br>{Enc(when)}</p>")
                .Append("</div>");
        }
        if (adminUrl is not null)
        {
            text.Append($"Details and the stack trace: {adminUrl}\n");
            html.Append($"<p>Details and the stack trace: <a href=\"{Enc(adminUrl)}\">{Enc(adminUrl)}</a></p>");
        }
        html.Append("</div>");
        return new EmailMessage("", subject, html.ToString(), text.ToString());
    }

    private static string Short(string value, int max)
    {
        var line = value.ReplaceLineEndings(" ");
        return line.Length <= max ? line : line[..(max - 1)] + "…";
    }

    private static string Enc(string value) => WebUtility.HtmlEncode(value);
}
