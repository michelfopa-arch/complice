using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Complice.Core.Auth;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Core.Tools;
using Complice.Web.Localization;
using Complice.Web.News;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Tools;

public enum EmailResultStatus { Sent, InvalidEmail, Limited, Busy }

/// <summary>
/// "Email me this result" on the free tools (roadmap #11). The email shows the same result section as the page
/// (rendered from the tool's _...Result partial with ViewData["ForEmail"]), a link to open it again, and the sender.
/// It is sent only because the visitor asked for it: no advertising, and the newsletter only with its own checkbox
/// and double opt-in. Limits: 3 results per address a day, 300 an hour for the site, 10 per 10 minutes per IP address (an office shares one).
/// </summary>
public sealed partial class ToolResultEmailer(
    IRazorViewEngine views, ToolEmailData data, NewsletterSignup newsletter, NewsletterOptions options,
    JurisdictionOptions jurisdictions, OutboxSignal outbox, IStringLocalizer<SharedResource> t, ILogger<ToolResultEmailer> logger)
{
    /// <summary>Form fields that are not tool inputs.</summary>
    public static readonly string[] OwnFields = ["__RequestVerificationToken", "Email", "Newsletter", "handler"];

    private readonly PartitionedRateLimiter<string> perIp = PartitionedRateLimiter.Create<string, string>(ip =>
        RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10) }));

    /// <summary>Needs the mailing address, like the newsletter: every email from Complice to the public names its sender.</summary>
    public bool IsAvailable => options.IsReady;

    /// <param name="partialPath">For example "/Pages/Tools/_VacationResult.cshtml".</param>
    /// <param name="reopenWithInputs">True when the tool's inputs fit in its address, so the email can link to the same result.</param>
    public async Task<EmailResultStatus> SendAsync(
        PageModel page, string toolCode, string partialPath, string toolTitle, string? emailInput, bool newsletterOptIn,
        bool reopenWithInputs, CancellationToken cancellationToken)
    {
        if (!LoginCodes.TryNormalizeEmail(emailInput, out var email)) return EmailResultStatus.InvalidEmail;

        var context = page.HttpContext;
        using (var lease = perIp.AttemptAcquire(context.Connection.RemoteIpAddress?.ToString() ?? "unknown"))
        {
            if (!lease.IsAcquired) return EmailResultStatus.Busy;
        }

        var culture = Cultures.Current(context);
        var jurisdiction = RequestJurisdiction.Get(context);
        var site = jurisdictions.BaseUrls.TryGetValue(jurisdiction, out var baseUrl)
            ? baseUrl.TrimEnd('/')
            : $"{context.Request.Scheme}://{context.Request.Host}";
        var reopen = site + context.Request.Path + (reopenWithInputs ? InputsQuery(context.Request.Form) : "");

        var resultHtml = AbsoluteLinks(await RenderAsync(page, partialPath), site);
        var message = Build(email, culture, jurisdiction, toolTitle, resultHtml, reopen, site, newsletterOptIn);

        var outcome = await data.QueueAsync(toolCode, jurisdiction, culture, message, cancellationToken);
        logger.LogInformation("Tool result email for {Tool}: {Outcome}.", toolCode, outcome);
        if (outcome != ToolEmailOutcome.Queued) return outcome == ToolEmailOutcome.Limited ? EmailResultStatus.Limited : EmailResultStatus.Busy;

        outbox.Notify();
        if (newsletterOptIn) await newsletter.RequestAsync(context, email, t["ToolEmailNewsletter"], cancellationToken);
        return EmailResultStatus.Sent;
    }

    /// <summary>Handles the "Email" form of a tool page whose result was just recomputed: sends, then tells the form how it went.</summary>
    public async Task RespondAsync(
        PageModel page, string toolCode, string partialPath, string toolTitle, string? email, bool newsletterOptIn,
        bool reopenWithInputs, CancellationToken cancellationToken)
    {
        if (!IsAvailable) return;
        var status = await SendAsync(page, toolCode, partialPath, toolTitle, email, newsletterOptIn, reopenWithInputs, cancellationToken);
        page.ViewData["EmailResultStatus"] = status;
        if (status == EmailResultStatus.Sent) page.ViewData["EmailResultNewsletter"] = newsletterOptIn;
        else page.ViewData["EmailResultAddress"] = email;
    }

    /// <summary>The tool's inputs from the posted form, as a query string, so the email can reopen the same result.</summary>
    public static string InputsQuery(IFormCollection form)
    {
        var pairs = form.Where(f => !OwnFields.Contains(f.Key))
            .SelectMany(f => f.Value.Select(v => $"{Uri.EscapeDataString(f.Key)}={Uri.EscapeDataString(v ?? "")}"))
            .ToList();
        return pairs.Count == 0 ? "" : "?" + string.Join('&', pairs);
    }

    private EmailMessage Build(string email, string culture, string jurisdiction, string toolTitle, string resultHtml, string reopen, string site, bool newsletterOptIn)
    {
        var brand = EmailBrand.Color(jurisdiction);
        var intro = t["ToolEmailIntro", toolTitle].Value;
        var open = t["ToolEmailReopen"].Value;
        var disclaimer = t["PublicDisclaimer"].Value;
        // QA-015: when the box was ticked, the footer must not say "no other emails" next to the confirmation email.
        var why = t[newsletterOptIn ? "ToolEmailWhyNewsletter" : "ToolEmailWhy"].Value;
        var sender = string.Join(" · ", new[] { options.SenderName, options.MailingAddress, $"{site}/{culture}/tools" }
            .Where(p => !string.IsNullOrWhiteSpace(p)));
        var colon = Cultures.Colon(culture);

        var html = new StringBuilder()
            .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
            .Append("<p>").Append(Encode(intro)).Append("</p>")
            .Append("<div style='border:1px solid #e2e8e6;border-radius:6px;padding:12px 16px'>").Append(resultHtml).Append("</div>")
            .Append("<p style='margin-top:16px'><a style='color:").Append(brand).Append(";font-weight:600' href='").Append(Encode(reopen)).Append("'>")
            .Append(Encode(open)).Append("</a></p>")
            .Append("<p style='color:#55646c;font-size:12px'>").Append(Encode(disclaimer)).Append("</p>")
            .Append("<p style='color:#55646c;font-size:12px;border-top:1px solid #e2e8e6;padding-top:10px'>")
            .Append(Encode(why)).Append("<br>").Append(Encode(sender)).Append("</p>")
            .Append("</div>")
            .ToString();
        var text = new StringBuilder()
            .Append(intro).Append("\n\n")
            .Append(ToText(resultHtml)).Append("\n\n")
            .Append(open).Append(colon).Append(reopen).Append("\n\n")
            .Append(disclaimer).Append("\n\n--\n").Append(why).Append('\n').Append(sender).Append('\n')
            .ToString();
        return new EmailMessage(email, t["ToolEmailSubject", toolTitle].Value, html, text);
    }

    /// <summary>Renders the tool's result partial with the page as model, as the page shows it but for email.</summary>
    private async Task<string> RenderAsync(PageModel page, string partialPath)
    {
        var view = views.GetView(executingFilePath: null, viewPath: partialPath, isMainPage: false).View
            ?? throw new InvalidOperationException($"Result partial not found: {partialPath}");
        var viewData = new ViewDataDictionary(page.ViewData) { Model = page, ["ForEmail"] = true };
        await using var writer = new StringWriter();
        var viewContext = new ViewContext(page.PageContext, view, viewData, page.TempData, writer, new HtmlHelperOptions());
        await view.RenderAsync(viewContext);
        return writer.ToString();
    }

    /// <summary>Links in the result ("/en/obligations/...") point to the site from an email.</summary>
    private static string AbsoluteLinks(string html, string site) => html.Replace("href=\"/", $"href=\"{site}/", StringComparison.Ordinal);

    /// <summary>Plain-text version of the result: one line per paragraph, heading or list item.</summary>
    public static string ToText(string html)
    {
        var text = BlockEnd().Replace(html, "\n");
        text = ListItem().Replace(text, "\n- ");
        text = WebUtility.HtmlDecode(Tag().Replace(text, ""));
        var lines = new List<string>();
        var dash = false;  // "<li>" then a line break in the markup: the dash goes on the item's first line
        foreach (var line in text.Split('\n').Select(l => Spaces().Replace(l, " ").Trim()).Where(l => l.Length > 0))
        {
            if (line == "-") { dash = true; continue; }
            lines.Add(dash && !line.StartsWith("- ", StringComparison.Ordinal) ? "- " + line : line);
            dash = false;
        }
        return string.Join('\n', lines);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    [GeneratedRegex(@"</(p|h\d|li|div|ul|figure)>|<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEnd();

    [GeneratedRegex(@"<li[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ListItem();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    // Quality loop round 1: "\s" also matches the non-breaking spaces French needs before ":" and inside « »,
    // so the plain-text email lost them. Collapse every white space except those two.
    [GeneratedRegex(@"[^\S  ]+")]
    private static partial Regex Spaces();
}
