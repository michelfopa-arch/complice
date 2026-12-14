using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Azure.Core;

namespace Complice.Core.Support;

/// <summary>A message received in the support mailbox.</summary>
public sealed record MailboxMessage(
    string Id, string? ConversationId, string? Subject, string FromAddress, string? FromName,
    IReadOnlyList<string> To, DateTime ReceivedUtc, string Body, string? WebLink);

/// <summary>A reply the mailbox sent, seen in its Sent Items.</summary>
public sealed record SentReply(string ConversationId, DateTime SentUtc);

/// <summary>A draft made in the mailbox; it waits there until a person sends it.</summary>
public sealed record MailDraft(string Id, string? WebLink, string? ConversationId);

/// <summary>
/// The support mailbox (roadmap #80). The app reads it and makes drafts in it; it never sends anything from it.
/// Only <see cref="GraphSupportMailbox"/> talks to Microsoft 365; tests use a fake.
/// </summary>
public interface ISupportMailbox
{
    /// <summary>Inbox messages received since <paramref name="sinceUtc"/>, oldest first.</summary>
    Task<IReadOnlyList<MailboxMessage>> ListReceivedAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>Messages sent from the mailbox since <paramref name="sinceUtc"/>.</summary>
    Task<IReadOnlyList<SentReply>> ListSentAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>A reply draft to a received message, with <paramref name="html"/> above the quoted message.</summary>
    Task<MailDraft> CreateReplyDraftAsync(string messageId, string html, string? from, CancellationToken cancellationToken = default);

    /// <summary>A new draft to an address (for a contact message or a pilot application, which came from a form).</summary>
    Task<MailDraft> CreateDraftAsync(string to, string subject, string html, string? from, CancellationToken cancellationToken = default);
}

/// <summary>
/// The support mailbox through Microsoft Graph, with an app-only token of the web app's managed identity. Exchange
/// Online limits that identity to this one mailbox (RBAC for Applications, scripts/azure-support-mailbox.ps1).
/// </summary>
public sealed class GraphSupportMailbox(HttpClient http, TokenCredential credential, string mailbox) : ISupportMailbox
{
    private const string Graph = "https://graph.microsoft.com/v1.0";
    private static readonly string[] Scopes = ["https://graph.microsoft.com/.default"];
    private const int MaxPages = 5;

    private string User => $"{Graph}/users/{Uri.EscapeDataString(mailbox)}";

    public async Task<IReadOnlyList<MailboxMessage>> ListReceivedAsync(DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        var url = $"{User}/mailFolders/inbox/messages?$filter=receivedDateTime ge {Iso(sinceUtc)}&$orderby=receivedDateTime asc&$top=50"
            + "&$select=id,conversationId,subject,from,toRecipients,ccRecipients,receivedDateTime,body,webLink";
        var messages = new List<MailboxMessage>();
        for (var page = 0; url is not null && page < MaxPages; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            // Plain text bodies: nothing of the message's HTML reaches the app or the AI.
            request.Headers.Add("Prefer", "outlook.body-content-type=\"text\"");
            var json = await SendAsync(request, cancellationToken);
            foreach (var m in json["value"]?.AsArray() ?? [])
            {
                if (m is null) continue;
                var from = m["from"]?["emailAddress"];
                var address = from?["address"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(address)) continue;
                var to = new[] { "toRecipients", "ccRecipients" }
                    .SelectMany(k => m[k]?.AsArray() ?? [])
                    .Select(r => r?["emailAddress"]?["address"]?.GetValue<string>())
                    .OfType<string>().ToList();
                messages.Add(new MailboxMessage(
                    m["id"]!.GetValue<string>(), m["conversationId"]?.GetValue<string>(), m["subject"]?.GetValue<string>(),
                    address.Trim(), from?["name"]?.GetValue<string>(), to,
                    m["receivedDateTime"]!.GetValue<DateTime>().ToUniversalTime(),
                    m["body"]?["content"]?.GetValue<string>() ?? "", m["webLink"]?.GetValue<string>()));
            }
            url = json["@odata.nextLink"]?.GetValue<string>();
        }
        return messages;
    }

    public async Task<IReadOnlyList<SentReply>> ListSentAsync(DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        var url = $"{User}/mailFolders/sentitems/messages?$filter=sentDateTime ge {Iso(sinceUtc)}&$top=100&$select=conversationId,sentDateTime";
        var sent = new List<SentReply>();
        for (var page = 0; url is not null && page < MaxPages; page++)
        {
            var json = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url), cancellationToken);
            foreach (var m in json["value"]?.AsArray() ?? [])
            {
                if (m?["conversationId"]?.GetValue<string>() is { } conversation && m["sentDateTime"] is { } when)
                    sent.Add(new SentReply(conversation, when.GetValue<DateTime>().ToUniversalTime()));
            }
            url = json["@odata.nextLink"]?.GetValue<string>();
        }
        return sent;
    }

    public async Task<MailDraft> CreateReplyDraftAsync(string messageId, string html, string? from, CancellationToken cancellationToken = default)
    {
        var draft = await SendAsync(Json(HttpMethod.Post, $"{User}/messages/{Uri.EscapeDataString(messageId)}/createReply", new JsonObject()), cancellationToken);
        var id = draft["id"]!.GetValue<string>();
        var quoted = draft["body"]?["content"]?.GetValue<string>() ?? "";
        var update = new JsonObject { ["body"] = new JsonObject { ["contentType"] = "HTML", ["content"] = InsertAtTop(quoted, html) } };
        if (from is not null) update["from"] = Address(from);
        var updated = await SendAsync(Json(HttpMethod.Patch, $"{User}/messages/{Uri.EscapeDataString(id)}", update), cancellationToken);
        return new MailDraft(id, updated["webLink"]?.GetValue<string>() ?? draft["webLink"]?.GetValue<string>(),
            draft["conversationId"]?.GetValue<string>());
    }

    public async Task<MailDraft> CreateDraftAsync(string to, string subject, string html, string? from, CancellationToken cancellationToken = default)
    {
        var message = new JsonObject
        {
            ["subject"] = subject,
            ["body"] = new JsonObject { ["contentType"] = "HTML", ["content"] = html },
            ["toRecipients"] = new JsonArray(Address(to)),
        };
        if (from is not null) message["from"] = Address(from);
        var draft = await SendAsync(Json(HttpMethod.Post, $"{User}/messages", message), cancellationToken);
        return new MailDraft(draft["id"]!.GetValue<string>(), draft["webLink"]?.GetValue<string>(), draft["conversationId"]?.GetValue<string>());
    }

    /// <summary>Puts the new text right after the opening body tag of the quoted reply, else in front of it.</summary>
    internal static string InsertAtTop(string quoted, string html)
    {
        var body = Regex.Match(quoted, "<body[^>]*>", RegexOptions.IgnoreCase);
        return body.Success ? quoted.Insert(body.Index + body.Length, html) : html + quoted;
    }

    private static JsonObject Address(string address) => new() { ["emailAddress"] = new JsonObject { ["address"] = address } };

    private static string Iso(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ssZ");

    private static HttpRequestMessage Json(HttpMethod method, string url, JsonNode body) =>
        new(method, url) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };

    private async Task<JsonNode> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            var token = await credential.GetTokenAsync(new TokenRequestContext(Scopes), cancellationToken);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            using var response = await http.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Microsoft Graph answered {(int)response.StatusCode}: {GraphError(text)}", null, response.StatusCode);
            return JsonNode.Parse(text) ?? new JsonObject();
        }
    }

    /// <summary>Graph's error code and message only: never the request, which may hold an email.</summary>
    private static string GraphError(string text)
    {
        try
        {
            var error = JsonNode.Parse(text)?["error"];
            return $"{error?["code"]?.GetValue<string>()} {error?["message"]?.GetValue<string>()}".Trim();
        }
        catch (JsonException)
        {
            return "no details";
        }
    }
}

/// <summary>No Support:Mailbox: the agent is off and nothing may reach Microsoft 365.</summary>
public sealed class DisabledSupportMailbox : ISupportMailbox
{
    private static InvalidOperationException Off() => new("The support agent is off: Support:Mailbox is not set.");

    public Task<IReadOnlyList<MailboxMessage>> ListReceivedAsync(DateTime sinceUtc, CancellationToken cancellationToken = default) => throw Off();
    public Task<IReadOnlyList<SentReply>> ListSentAsync(DateTime sinceUtc, CancellationToken cancellationToken = default) => throw Off();
    public Task<MailDraft> CreateReplyDraftAsync(string messageId, string html, string? from, CancellationToken cancellationToken = default) => throw Off();
    public Task<MailDraft> CreateDraftAsync(string to, string subject, string html, string? from, CancellationToken cancellationToken = default) => throw Off();
}
