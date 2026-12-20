namespace Complice.Core.News;

/// <summary>
/// Who the newsletter comes from. Canada's anti-spam law (CASL, s. 6(2); SOR/2012-36, s. 2) asks every newsletter email to name the sender and give
/// a mailing address and a way to reach them. Until MailingAddress is set, the sign-up form is hidden and no issue is sent.
/// </summary>
public sealed class NewsletterOptions
{
    public const string SectionName = "Newsletter";

    public string SenderName { get; set; } = "Complice";

    /// <summary>A real postal address on one line (SOR/2012-36 says "mailing address"; whether a post office box is enough was not read).</summary>
    public string? MailingAddress { get; set; }

    /// <summary>Issues are emailed only while this many days old or less, so an old item is never sent by surprise.</summary>
    public int SendWithinDays { get; set; } = 14;

    public bool IsReady => !string.IsNullOrWhiteSpace(MailingAddress);
}
