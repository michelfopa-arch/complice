using System.Net;
using System.Text.RegularExpressions;
using Complice.Core.Admin;
using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Guides;
using Complice.Core.Jurisdictions;
using Complice.Core.Tenants;
using Microsoft.Extensions.Logging;

namespace Complice.Core.Support;

public sealed record SupportRun(int Tickets, int Drafts, int Answered);

/// <summary>
/// The support agent (roadmap #80). Each run: makes a ticket of every new message of the support mailbox and of every
/// new contact message or pilot application; emails the operators about urgent ones; writes a reply draft in the
/// mailbox for new tickets (an answer by the AI, or only an acknowledgement when a person must answer); and marks
/// answered the tickets whose conversation has a sent reply. It never sends a reply itself.
/// </summary>
public sealed partial class SupportAgent(
    SupportTicketData tickets, ISupportMailbox mailbox, ISupportDrafter drafter, ISupportHelpText help,
    SupportOptions support, AiOptions ai, EmailOptions email, OperatorOptions operators, JurisdictionOptions jurisdictions,
    BusinessData businesses, BillingData billing, GuideLibrary guides, ILogger<SupportAgent> logger)
{
    /// <summary>How far back the first run looks, and how far back the forms are checked.</summary>
    public static readonly TimeSpan FirstLook = TimeSpan.FromDays(2);

    /// <summary>Overlap with the last message seen, so a message that arrived during a run is not missed.</summary>
    public static readonly TimeSpan Overlap = TimeSpan.FromMinutes(30);

    public static readonly TimeSpan SentLook = TimeSpan.FromDays(14);

    public const int DraftsPerRun = 10;

    public async Task<SupportRun> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var made = 0;

        var last = await tickets.LastReceivedAsync(cancellationToken);
        var since = last is { } l ? l - Overlap : now - FirstLook;
        foreach (var message in await mailbox.ListReceivedAsync(since, cancellationToken))
        {
            try
            {
                if (await IngestAsync(message, cancellationToken) is { Created: true }) made++;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Support: could not make a ticket of a mailbox message; it is tried again at the next run.");
            }
        }

        foreach (var form in await tickets.ListFormsAsync(now - FirstLook, cancellationToken))
        {
            try
            {
                if ((await IngestAsync(form, cancellationToken)).Created) made++;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Support: could not make a ticket of {Source} {Id}.", form.Source, form.Id);
            }
        }

        var drafts = 0;
        foreach (var ticket in await tickets.ListToDraftAsync(DraftsPerRun, withAnswers: ai.Enabled, cancellationToken))
        {
            if (await DraftAsync(ticket, cancellationToken)) drafts++;
        }

        var answered = await tickets.MarkAnsweredAsync(await mailbox.ListSentAsync(now - SentLook, cancellationToken), cancellationToken);
        return new SupportRun(made, drafts, answered);
    }

    /// <summary>Makes the ticket of a mailbox message; null for the app's own emails (form notices, alerts) and automatic senders.</summary>
    public async Task<SupportTicketCreated?> IngestAsync(MailboxMessage message, CancellationToken cancellationToken = default)
    {
        if (IsOwnOrAutomatic(message.FromAddress)) return null;

        var (account, accountProvince) = await MatchAsync(message.FromAddress, null, null, cancellationToken);
        var sentTo = message.To.FirstOrDefault(a => ProvinceOfAddress(a) is not null);
        // The sender's own business decides the province, so a Quebec business never gets Ontario content; else the
        // domain the message was sent to.
        var province = accountProvince ?? (sentTo is null ? null : ProvinceOfAddress(sentTo));
        var culture = SupportClassifier.DetectLanguage($"{message.Subject}\n{message.Body}", account?.PreferredCulture ?? (province == "QC" ? "fr" : "en"));
        var classification = SupportClassifier.Classify(message.Subject, message.Body);
        var ticket = new NewSupportTicket
        {
            Source = "mail",
            ReceivedUtc = message.ReceivedUtc,
            FromAddress = message.FromAddress,
            FromName = message.FromName,
            ToAddress = sentTo ?? message.To.FirstOrDefault(),
            Subject = message.Subject,
            UserId = account?.UserId,
            TenantId = account?.TenantId,
            JurisdictionCode = province,
            Culture = culture,
            Category = classification.Category,
            IsUrgent = classification.IsUrgent,
            AckOnly = classification.AckOnly,
            GraphMessageId = message.Id,
            ConversationId = message.ConversationId,
            WebLink = message.WebLink,
            Excerpt = message.Body.Trim().Length > 0 ? message.Body : message.Subject ?? "",
            Body = message.Body,
        };
        return await tickets.CreateAsync(ticket, Notice(classification, ticket), cancellationToken);
    }

    /// <summary>Makes the ticket of a contact message or a pilot application; their text stays in their own table.</summary>
    public async Task<SupportTicketCreated> IngestAsync(SupportFormEntry form, CancellationToken cancellationToken = default)
    {
        var (account, accountProvince) = await MatchAsync(form.Email, form.UserId, form.TenantId, cancellationToken);
        var classification = SupportClassifier.Classify(null, form.Text, form.Topic);
        var ticket = new NewSupportTicket
        {
            Source = form.Source,
            ReceivedUtc = form.CreatedUtc,
            FromAddress = form.Email,
            FromName = form.Name,
            UserId = account?.UserId,
            TenantId = account?.TenantId,
            JurisdictionCode = accountProvince ?? form.JurisdictionCode,
            Culture = form.Culture is "fr" ? "fr" : "en",
            Category = classification.Category,
            IsUrgent = classification.IsUrgent,
            AckOnly = classification.AckOnly,
            ContactMessageId = form.Source == "contact" ? form.Id : null,
            PilotApplicationId = form.Source == "pilot" ? form.Id : null,
            Excerpt = form.Text,
        };
        return await tickets.CreateAsync(ticket, Notice(classification, ticket), cancellationToken);
    }

    /// <summary>Writes the ticket's reply draft in the mailbox. False when it failed (counted; tried again up to 3 times).</summary>
    public async Task<bool> DraftAsync(SupportTicketToDraft ticket, CancellationToken cancellationToken = default)
    {
        try
        {
            var (account, accountProvince) = await ContextAsync(ticket.TenantId, cancellationToken);
            var province = accountProvince ?? ticket.JurisdictionCode;
            var culture = ticket.Culture;
            var rules = new SupportClassification(ticket.Category, ticket.AckOnly, ticket.IsUrgent ? "earlier" : null);
            var classification = rules;
            string? answer = null;

            if (!rules.AckOnly && ai.Enabled)
            {
                var prompt = BuildPrompt(ticket, province, account);
                var draft = await drafter.DraftAsync(prompt, cancellationToken);
                if (draft is not null)
                {
                    classification = SupportClassifier.Merge(rules, draft.Category, draft.NeedsPerson);
                    if (classification.Category != rules.Category && classification.Category is SupportCategories.Privacy or SupportCategories.Complaint && !rules.IsUrgent)
                        classification = classification with { UrgentReason = classification.Category };
                    if (!classification.AckOnly && !PointMedian().IsMatch(draft.Answer)) answer = draft.Answer;
                    else classification = classification with { AckOnly = true };
                }
            }
            if (answer is null && !classification.AckOnly) return false;   // no AI: a person answers from Outlook

            var text = answer ?? SupportPrompts.Acknowledgement(culture, classification.Category);
            var html = SupportPrompts.ComposeHtml(culture, text, isAnswer: answer is not null);
            var from = province is not null && support.ReplyFrom.TryGetValue(province, out var alias) && !string.IsNullOrWhiteSpace(alias) ? alias : null;
            var made = ticket.Source == "mail" && ticket.GraphMessageId is { } messageId
                ? await mailbox.CreateReplyDraftAsync(messageId, html, from, cancellationToken)
                : await mailbox.CreateDraftAsync(ticket.FromAddress, FormSubject(ticket.Source, culture), html, from, cancellationToken);

            var notice = classification.IsUrgent && !rules.IsUrgent
                ? Notice(classification, new NewSupportTicket
                {
                    Source = ticket.Source, ReceivedUtc = ticket.ReceivedUtc, FromAddress = ticket.FromAddress, Subject = ticket.Subject,
                    JurisdictionCode = province, Culture = culture, Category = classification.Category, Excerpt = "",
                })
                : null;
            await tickets.SetDraftAsync(ticket.SupportTicketId, answer is null ? 'K' : 'A', made, province, classification, notice, cancellationToken);
            return true;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Support: the draft of ticket {TicketId} failed.", ticket.SupportTicketId);
            await tickets.DraftFailedAsync(ticket.SupportTicketId, ex.Message, cancellationToken);
            return false;
        }
    }

    /// <summary>The prompt for a ticket: only this ticket's text, its sender's own business and its province's guides.</summary>
    public SupportPrompt BuildPrompt(SupportTicketToDraft ticket, string? province, SupportAccountContext? account)
    {
        var links = province is null
            ? []
            : guides.For(province)
                .OrderBy(g => g.Group).ThenBy(g => g.Order)
                .Select(g => new SupportLink(g.Text(ticket.Culture).Title, $"{BaseUrl(province)}/{ticket.Culture}/guides/{g.SlugFor(ticket.Culture)}"))
                .ToList();
        var message = ticket.Source == "pilot" ? $"Pilot programme application from {ticket.BusinessName}. What they hope to fix:\n{ticket.Body}" : ticket.Body;
        return SupportPrompts.Build(ticket.Culture, province, ticket.Subject, message, account, links,
            province is null ? null : help.For(province, ticket.Culture), DateTime.UtcNow);
    }

    private async Task<(SenderAccount? Account, string? Province)> MatchAsync(string address, int? userId, int? tenantId, CancellationToken cancellationToken)
    {
        var account = userId is { } signedIn ? new SenderAccount(signedIn, tenantId, "en") : await tickets.MatchSenderAsync(address, cancellationToken);
        if (account?.TenantId is not { } tenant) return (account, null);
        var business = await businesses.GetAsync(tenant, cancellationToken);
        return (account with { PreferredCulture = business?.PreferredCulture ?? account.PreferredCulture }, business?.JurisdictionCode);
    }

    /// <summary>The sender's business on its own tenant connection: province and plan. Nothing of another business.</summary>
    private async Task<(SupportAccountContext? Account, string? Province)> ContextAsync(int? tenantId, CancellationToken cancellationToken)
    {
        if (tenantId is not { } tenant) return (null, null);
        var business = await businesses.GetAsync(tenant, cancellationToken);
        if (business is null) return (null, null);
        var plan = await billing.GetPlanAsync(tenant, cancellationToken);
        return (plan is null ? null : new SupportAccountContext(business.JurisdictionCode, plan.Access, plan.TrialEndsUtc, plan.PlanCode, plan.Status,
            plan.CancelAtPeriodEnd, plan.CoveredBy is not null), business.JurisdictionCode);
    }

    /// <summary>ON or QC by the domain of an address (Jurisdictions:Hosts), else null.</summary>
    public string? ProvinceOfAddress(string address)
    {
        var at = address.LastIndexOf('@');
        if (at < 0) return null;
        return jurisdictions.Hosts.TryGetValue(address[(at + 1)..].Trim(), out var code) ? code : null;
    }

    /// <summary>The mailbox itself, the app's own senders (form notices, urgent notices, alerts) and automatic senders make no ticket.</summary>
    public bool IsOwnOrAutomatic(string address)
    {
        var own = new[] { support.Mailbox, email.FromAddress }.Concat(email.FromAddresses.Values);
        if (own.Any(a => string.Equals(a?.Trim(), address.Trim(), StringComparison.OrdinalIgnoreCase))) return true;
        var local = address.Split('@')[0].ToLowerInvariant();
        return local is "mailer-daemon" or "postmaster" || local.StartsWith("noreply") || local.StartsWith("no-reply") || local.StartsWith("donotreply");
    }

    private string BaseUrl(string province) =>
        (jurisdictions.BaseUrls.TryGetValue(province, out var url) ? url : jurisdictions.BaseUrls.Values.FirstOrDefault() ?? "").TrimEnd('/');

    private static string FormSubject(string source, string culture) => (source, culture) switch
    {
        ("pilot", "fr") => "Votre candidature au programme pilote Complice",
        ("pilot", _) => "Your application to the Complice pilot programme",
        (_, "fr") => "Votre message à Complice",
        _ => "Your message to Complice",
    };

    /// <summary>The operators' email about an urgent ticket (English: it is for the team), or null when not urgent or no operator is set.</summary>
    private UrgentNotice? Notice(SupportClassification classification, NewSupportTicket ticket)
    {
        if (!classification.IsUrgent) return null;
        var to = operators.Emails.Select(e => e.Trim()).Where(e => e.Contains('@')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (to.Count == 0) return null;
        var reason = classification.UrgentReason switch
        {
            "sign-in" => "cannot sign in",
            "payment" => "payment failed",
            "privacy" => "privacy or deletion request",
            "complaint" => "complaint",
            _ => classification.Category,
        };
        var admin = $"{(jurisdictions.BaseUrls.TryGetValue("ON", out var on) ? on : jurisdictions.BaseUrls.Values.FirstOrDefault() ?? "").TrimEnd('/')}/en/admin#support";
        var subject = $"[Complice support] Urgent ticket #{{number}}: {reason}";
        var lines = new[]
        {
            $"Ticket #{{number}}: {reason} ({ticket.Category}, {ticket.Source}).",
            $"From: {ticket.FromAddress}",
            $"Province: {ticket.JurisdictionCode ?? "unknown"}, language: {ticket.Culture}",
            $"Subject: {ticket.Subject ?? "-"}",
            $"Received: {ticket.ReceivedUtc:yyyy-MM-dd HH:mm} UTC",
            "",
            "Open the support mailbox in Outlook, or the admin page: " + admin,
            "The draft in the mailbox is only an acknowledgement when a person must answer. Nothing is sent without you.",
        };
        var html = "<div style=\"font-family:Segoe UI,Arial,sans-serif\">"
            + string.Join("", lines.Select(l => l.Length == 0 ? "" : $"<p style=\"margin:0 0 6px\">{WebUtility.HtmlEncode(l)}</p>"))
            + "</div>";
        return new UrgentNotice(to, subject, string.Join("\n", lines) + "\n", html);
    }

    [GeneratedRegex(@"\w·\w")]
    private static partial Regex PointMedian();
}
