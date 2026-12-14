using System.Data;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.Support;

public enum ContactOutcome { Saved, Limited, Busy }

/// <summary>A message from the help page's contact form, as it is stored.</summary>
public sealed record ContactMessage(
    string JurisdictionCode, string Culture, string Topic, string Email, string? Name, string Message,
    string? PagePath = null, int? UserId = null, int? TenantId = null, string? Reference = null);

/// <summary>
/// The support address that receives contact-form notices (Email; empty: messages are stored only), and the support
/// agent (roadmap #80): the mailbox it reads through Microsoft Graph, how often, and the sender of its drafts per
/// province. No Mailbox: the agent is off (laptops and tests never call Graph).
/// </summary>
public sealed class SupportOptions
{
    public const string SectionName = "Support";

    public string? Email { get; set; }

    /// <summary>The Microsoft 365 mailbox the agent reads, for example support@complicequebec.ca. Empty: the agent is off.</summary>
    public string? Mailbox { get; set; }

    /// <summary>Minutes between two reads of the mailbox (at least 5).</summary>
    public int PollMinutes { get; set; } = 15;

    /// <summary>
    /// The sender of the reply drafts per province, for example "ON" → "support@compliceontario.ca", so an Ontario
    /// sender gets the answer from the Ontario domain. Needs "send from aliases" in Exchange Online
    /// (scripts/azure-support-mailbox.ps1 -ReplyFromAlias). Empty: drafts are from the mailbox itself.
    /// </summary>
    public Dictionary<string, string> ReplyFrom { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool AgentEnabled => !string.IsNullOrWhiteSpace(Mailbox);
}

/// <summary>The help page's contact form (roadmap #15): ops.ContactMessage, with caps per address and per site.</summary>
public sealed class ContactData(SqlConnectionFactory connections)
{
    public const int MinLength = 10;
    public const int MaxLength = 4000;
    public const int MaxNameLength = 100;

    /// <summary>The topics of the form, in the order it shows them. "rule": an error in a rule or a guide (roadmap #43), for the legal review list.</summary>
    public static readonly string[] Topics = ["account", "billing", "policies", "bug", "rule", "privacy", "other"];

    /// <summary>Trims each line and drops runs of blank lines; false when too short or too long.</summary>
    public static bool TryCleanMessage(string? input, out string message)
    {
        var lines = (input ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim());
        message = System.Text.RegularExpressions.Regex.Replace(string.Join('\n', lines), "\n{3,}", "\n\n").Trim();
        return message.Length is >= MinLength and <= MaxLength;
    }

    /// <summary>Single spaces, at most <see cref="MaxNameLength"/> characters; null when empty.</summary>
    public static string? CleanName(string? input)
    {
        var name = string.Join(' ', (input ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return name.Length == 0 ? null : name.Length > MaxNameLength ? name[..MaxNameLength] : name;
    }

    /// <param name="notice">The email to the support address, or null to store the message only.</param>
    public async Task<ContactOutcome> CreateAsync(ContactMessage message, EmailMessage? notice, CancellationToken cancellationToken = default)
    {
        if (!Topics.Contains(message.Topic)) throw new ArgumentException($"Unknown topic '{message.Topic}'.", nameof(message));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("ops.ContactMessage_Create", new
        {
            message.JurisdictionCode,
            message.Culture,
            message.Topic,
            message.Email,
            message.Name,
            message.Message,
            PagePath = Suggestions.SuggestionData.CleanPath(message.PagePath),
            message.UserId,
            message.TenantId,
            Reference = Monitoring.ErrorReference.Normalize(message.Reference),
            NotifyTo = notice?.To,
            notice?.Subject,
            notice?.HtmlBody,
            notice?.TextBody,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome switch
        {
            "saved" => ContactOutcome.Saved,
            "limited" => ContactOutcome.Limited,
            _ => ContactOutcome.Busy,
        };
    }
}
