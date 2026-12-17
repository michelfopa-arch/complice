namespace Complice.Core.Employees;

/// <summary>One sentence of the message after a send: the key of an interface text and its values.</summary>
public sealed record OutcomeSentence(string Key, params object[] Arguments);

/// <summary>
/// What "Signatures by person" says after "Send to the people checked" (QA pre-pilot M-01). When someone was emailed: how
/// many, what comes next, who has no address, and who was left unchecked because the email would be the same. When
/// nobody was: a neutral note, never a green "Sent to 0 people", naming who was skipped and why.
/// </summary>
public sealed record SendOutcome(IReadOnlyList<OutcomeSentence> Sentences, bool NothingSent)
{
    /// <param name="queued">People emailed (a double click's second request counts the first one's, LR3-05).</param>
    /// <param name="noEmail">People with something to sign and no email address.</param>
    /// <param name="recent">Left unchecked by the page: emailed in the last 24 hours with nothing new to sign since.</param>
    /// <param name="chosen">The people checked; when nobody was emailed, they were all emailed since the page was shown.</param>
    public static SendOutcome Of(int queued, int noEmail, IReadOnlyList<string> recent, IReadOnlyList<string> chosen)
    {
        var sentences = new List<OutcomeSentence>();
        if (queued > 0)
        {
            sentences.Add(new("SendAllSent", queued));
            sentences.Add(new("SendAllNext"));
            if (noEmail > 0) sentences.Add(new("SendAllNoEmail", noEmail));
            if (recent.Count > 0) sentences.Add(new("SendAllSkippedRecent", Names(recent)));
            return new(sentences, false);
        }
        sentences.Add(new("SendAllNoneSent"));
        if (chosen.Count > 0) sentences.Add(new("SendAllSkippedJustSent", Names(chosen)));
        if (recent.Count > 0) sentences.Add(new("SendAllSkippedRecent", Names(recent)));
        if (chosen.Count == 0 && recent.Count == 0) sentences.Add(new("SendAllNoneChecked"));
        if (noEmail > 0) sentences.Add(new("SendAllNoEmail", noEmail));
        return new(sentences, true);
    }

    private static string Names(IReadOnlyList<string> names) => string.Join(", ", names);
}
