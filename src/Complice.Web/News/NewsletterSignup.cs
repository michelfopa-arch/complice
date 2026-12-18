using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.News;

/// <summary>Step 1 of the newsletter's double opt-in, shared by the sign-up box and the free tools' checkbox.</summary>
public sealed class NewsletterSignup(
    NewsletterData newsletter, NewsletterOptions options, JurisdictionOptions jurisdictions, OutboxSignal outbox,
    IStringLocalizer<SharedResource> t, ILogger<NewsletterSignup> logger)
{
    /// <param name="consentText">The exact words the person agreed to, kept as the consent record.</param>
    public async Task RequestAsync(HttpContext context, string email, string consentText, CancellationToken cancellationToken)
    {
        if (!options.IsReady) return;
        if (Complice.Core.Admin.TestBusinesses.IsOwnerEmail(email)) return;
        var culture = Cultures.Current(context);
        var jurisdiction = RequestJurisdiction.Get(context);
        var siteUrl = jurisdictions.BaseUrls.TryGetValue(jurisdiction, out var baseUrl)
            ? $"{baseUrl.TrimEnd('/')}/{culture}/news"
            : $"{context.Request.Scheme}://{context.Request.Host}/{culture}/news";
        var token = NewsletterData.NewToken();
        // Built by hand: routing lowercases URLs, and the token is case-sensitive.
        var confirmUrl = $"{context.Request.Scheme}://{context.Request.Host}/{culture}/news/confirm/{token}";
        var message = NewsletterEmails.Confirmation(t, options, culture, email, confirmUrl, siteUrl, jurisdiction);

        var outcome = await newsletter.RequestAsync(email, jurisdiction, culture, consentText, token, message, cancellationToken);
        if (outcome == SubscribeOutcome.Queued) outbox.Notify();
        logger.LogInformation("Newsletter request: {Outcome}.", outcome);
    }
}
