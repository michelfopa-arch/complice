using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;

namespace Complice.Core.Support;

/// <summary>What a support message is about (roadmap #80).</summary>
public static class SupportCategories
{
    public const string Howto = "howto";
    public const string Bug = "bug";
    public const string Billing = "billing";
    public const string Privacy = "privacy";
    public const string Complaint = "complaint";
    public const string Other = "other";

    public static readonly string[] All = [Howto, Bug, Billing, Privacy, Complaint, Other];

    /// <summary>A person answers these: the draft is only an acknowledgement.</summary>
    public static readonly string[] PersonOnly = [Billing, Privacy, Complaint];
}

public static class SupportStatuses
{
    public const string New = "new";
    public const string Drafted = "drafted";
    public const string Answered = "answered";
    public const string Closed = "closed";

    public static readonly string[] All = [New, Drafted, Answered, Closed];

    /// <summary>What the operator can set on the admin page.</summary>
    public static readonly string[] Settable = [New, Answered, Closed];
}

/// <summary>A ticket to make: from the mailbox, or pointing to a contact message or a pilot application.</summary>
public sealed record NewSupportTicket
{
    public required string Source { get; init; }
    public required DateTime ReceivedUtc { get; init; }
    public required string FromAddress { get; init; }
    public string? FromName { get; init; }
    public string? ToAddress { get; init; }
    public string? Subject { get; init; }
    public int? UserId { get; init; }
    public int? TenantId { get; init; }
    public string? JurisdictionCode { get; init; }
    public required string Culture { get; init; }
    public required string Category { get; init; }
    public bool IsUrgent { get; init; }
    public bool AckOnly { get; init; }
    public string? GraphMessageId { get; init; }
    public string? ConversationId { get; init; }
    public string? WebLink { get; init; }
    public int? ContactMessageId { get; init; }
    public int? PilotApplicationId { get; init; }
    public required string Excerpt { get; init; }
    public string? Body { get; init; }
}

/// <summary>The operators' notice of an urgent ticket; "{number}" becomes the ticket number.</summary>
public sealed record UrgentNotice(IReadOnlyList<string> To, string Subject, string TextBody, string HtmlBody);

public sealed record SupportTicketCreated(int SupportTicketId, bool Created)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private SupportTicketCreated() : this(0, false) { }
}

public sealed record SenderAccount(int UserId, int? TenantId, string PreferredCulture)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private SenderAccount() : this(0, null, "en") { }
}

/// <summary>A contact message or pilot application without a ticket yet.</summary>
public sealed record SupportFormEntry
{
    public string Source { get; init; } = "";
    public int Id { get; init; }
    public DateTime CreatedUtc { get; init; }
    public string Email { get; init; } = "";
    public string? Name { get; init; }
    public string JurisdictionCode { get; init; } = "";
    public string Culture { get; init; } = "en";
    public string Topic { get; init; } = "";
    public string Text { get; init; } = "";
    public int? UserId { get; init; }
    public int? TenantId { get; init; }
}

/// <summary>A new ticket waiting for its reply draft, with the text to answer.</summary>
public sealed record SupportTicketToDraft
{
    public int SupportTicketId { get; init; }
    public string Source { get; init; } = "";
    public DateTime ReceivedUtc { get; init; }
    public string FromAddress { get; init; } = "";
    public string? FromName { get; init; }
    public string? ToAddress { get; init; }
    public string? Subject { get; init; }
    public int? UserId { get; init; }
    public int? TenantId { get; init; }
    public string? JurisdictionCode { get; init; }
    public string Culture { get; init; } = "en";
    public string Category { get; init; } = SupportCategories.Other;
    public bool IsUrgent { get; init; }
    public bool AckOnly { get; init; }
    public string? GraphMessageId { get; init; }
    public string? ConversationId { get; init; }
    public string Body { get; init; } = "";
    public string? BusinessName { get; init; }
}

/// <summary>A ticket as the admin page lists it (no email body).</summary>
public sealed record AdminSupportTicket
{
    public int SupportTicketId { get; init; }
    public string Source { get; init; } = "";
    public DateTime ReceivedUtc { get; init; }
    public string FromAddress { get; init; } = "";
    public string? FromName { get; init; }
    public string? ToAddress { get; init; }
    public string? Subject { get; init; }
    public int? UserId { get; init; }
    public int? TenantId { get; init; }
    public string? JurisdictionCode { get; init; }
    public string Culture { get; init; } = "en";
    public string Category { get; init; } = "";
    public bool IsUrgent { get; init; }
    public bool AckOnly { get; init; }
    public string Status { get; init; } = "";
    public DateTime StatusUtc { get; init; }
    public string? WebLink { get; init; }
    public int? ContactMessageId { get; init; }
    public int? PilotApplicationId { get; init; }
    public string Excerpt { get; init; } = "";
    public string? DraftKind { get; init; }
    public string? DraftWebLink { get; init; }
    public DateTime? DraftedUtc { get; init; }
    public int DraftAttempts { get; init; }
    public string? DraftError { get; init; }
}

/// <summary>ops.SupportTicket (roadmap #80): the support agent's tickets. Operator-level: never shown to businesses.</summary>
public sealed class SupportTicketData(SqlConnectionFactory connections)
{
    public const int MaxBodyLength = 20000;
    public const int ExcerptLength = 280;

    /// <summary>The first words of a message, on one line, for the ticket list.</summary>
    public static string ExcerptOf(string? text)
    {
        var line = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= ExcerptLength ? line : line[..(ExcerptLength - 1)] + "…";
    }

    public async Task<SenderAccount?> MatchSenderAsync(string email, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<SenderAccount>(Proc("ops.SupportTicket_MatchSender", new { Email = email }, cancellationToken));
    }

    public async Task<SupportTicketCreated> CreateAsync(NewSupportTicket ticket, UrgentNotice? notice, CancellationToken cancellationToken = default)
    {
        if (!SupportCategories.All.Contains(ticket.Category)) throw new ArgumentException($"Unknown category '{ticket.Category}'.", nameof(ticket));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var body = ticket.Body is { Length: > MaxBodyLength } long_ ? long_[..MaxBodyLength] : ticket.Body;
        return await connection.QuerySingleAsync<SupportTicketCreated>(Proc("ops.SupportTicket_Create", new
        {
            ticket.Source,
            ticket.ReceivedUtc,
            ticket.FromAddress,
            ticket.FromName,
            ticket.ToAddress,
            ticket.Subject,
            ticket.UserId,
            ticket.TenantId,
            ticket.JurisdictionCode,
            ticket.Culture,
            ticket.Category,
            ticket.IsUrgent,
            ticket.AckOnly,
            ticket.GraphMessageId,
            ticket.ConversationId,
            ticket.WebLink,
            ticket.ContactMessageId,
            ticket.PilotApplicationId,
            Excerpt = ExcerptOf(ticket.Excerpt),
            Body = body,
            NotifyToJson = notice is null || notice.To.Count == 0 ? null : JsonSerializer.Serialize(notice.To),
            NotifySubject = notice?.Subject,
            NotifyText = notice?.TextBody,
            NotifyHtml = notice?.HtmlBody,
        }, cancellationToken));
    }

    public async Task<DateTime?> LastReceivedAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<DateTime?>(Proc("ops.SupportTicket_LastReceived", null, cancellationToken));
    }

    public async Task<IReadOnlyList<SupportFormEntry>> ListFormsAsync(DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<SupportFormEntry>(Proc("ops.SupportTicket_ListForms", new { Since = sinceUtc }, cancellationToken))).AsList();
    }

    /// <param name="withAnswers">False when no AI is set up: only the tickets that get an acknowledgement.</param>
    public async Task<IReadOnlyList<SupportTicketToDraft>> ListToDraftAsync(int top = 10, bool withAnswers = true, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<SupportTicketToDraft>(Proc("ops.SupportTicket_ListToDraft",
            new { Top = top, WithAnswers = withAnswers }, cancellationToken))).AsList();
    }

    /// <summary>Records the draft; the classification may only become more careful (see ops.SupportTicket_SetDraft).</summary>
    public async Task<bool> SetDraftAsync(int ticketId, char kind, MailDraft draft, string? jurisdictionCode, SupportClassification classification,
        UrgentNotice? notice, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(Proc("ops.SupportTicket_SetDraft", new
        {
            SupportTicketId = ticketId,
            DraftKind = kind.ToString(),
            DraftMessageId = draft.Id,
            DraftWebLink = draft.WebLink,
            draft.ConversationId,
            JurisdictionCode = jurisdictionCode,
            classification.Category,
            classification.AckOnly,
            classification.IsUrgent,
            NotifyToJson = notice is null || notice.To.Count == 0 ? null : JsonSerializer.Serialize(notice.To),
            NotifySubject = notice?.Subject,
            NotifyText = notice?.TextBody,
            NotifyHtml = notice?.HtmlBody,
        }, cancellationToken));
    }

    public async Task DraftFailedAsync(int ticketId, string error, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(Proc("ops.SupportTicket_DraftFailed",
            new { SupportTicketId = ticketId, Error = error.Length > 400 ? error[..400] : error }, cancellationToken));
    }

    /// <summary>Marks answered the open tickets of conversations with a reply sent after their message arrived.</summary>
    public async Task<int> MarkAnsweredAsync(IEnumerable<SentReply> sent, CancellationToken cancellationToken = default)
    {
        var list = sent.Select(s => new { c = s.ConversationId, s = s.SentUtc.ToString("yyyy-MM-ddTHH:mm:ss") }).ToList();
        if (list.Count == 0) return 0;
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<int>(Proc("ops.SupportTicket_MarkAnswered", new { SentJson = JsonSerializer.Serialize(list) }, cancellationToken));
    }

    /// <summary>The newest tickets first, for the admin page; filters are ignored when not a known status or category.</summary>
    public async Task<IReadOnlyList<AdminSupportTicket>> AdminListAsync(string? status, string? category, int top = 100, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AdminSupportTicket>(Proc("ops.Admin_SupportTickets", new
        {
            Status = SupportStatuses.All.Contains(status) ? status : null,
            Category = SupportCategories.All.Contains(category) ? category : null,
            Top = top,
        }, cancellationToken))).AsList();
    }

    public async Task<bool> SetStatusAsync(int ticketId, string status, CancellationToken cancellationToken = default)
    {
        if (!SupportStatuses.Settable.Contains(status)) throw new ArgumentException($"Unknown status '{status}'.", nameof(status));
        await using var connection = await connections.OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<bool>(Proc("ops.Admin_SetSupportTicketStatus", new { SupportTicketId = ticketId, Status = status }, cancellationToken));
    }

    private static CommandDefinition Proc(string name, object? parameters, CancellationToken cancellationToken) =>
        new(name, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);
}
