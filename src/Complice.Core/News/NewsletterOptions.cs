namespace Complice.Core.News;

/// <summary>
/// Who the newsletter comes from. Canada's anti-spam law (CASL) asks every newsletter email to name the sender and give
/// a mailing address and a way to reach them. Until MailingAddress is set, the sign-up form is hidden and no issue is sent.
/// </summary>
public sealed class NewsletterOptions
{
    public const string SectionName = "Newsletter";

    public string SenderName { get; set; } = "Complice";

    /// <summary>A real postal address (a post office box is accepted), on one line.</summary>
    public string? MailingAddress { get; set; }

    /// <summary>Issues are emailed only while this many days old or less, so an old item is never sent by surprise.</summary>
    public int SendWithinDays { get; set; } = 14;

    public bool IsReady => !string.IsNullOrWhiteSpace(MailingAddress);
}
