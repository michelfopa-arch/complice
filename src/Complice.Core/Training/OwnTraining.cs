using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using UglyToad.PdfPig;

namespace Complice.Core.Training;

/// <summary>
/// Roadmap #39 (docs/design/imported-training-2026-12-16.md): the business imports its own training, a PDF or a video
/// link with an optional quiz it writes; its staff take it through their personal link and confirm with their typed name.
/// Complice writes no course and does not review the content. The app calls a training "own-{OwnTrainingId}".
/// </summary>
public static class OwnTrainings
{
    /// <summary>Trainings a business may have at once (not removed).</summary>
    public const int MaxPerBusiness = 50;
    public const int MaxTitle = 200;
    public const int MaxValidMonths = 120;
    /// <summary>The folder of the business's files where the PDFs are kept (AD-8).</summary>
    public const string FileFolder = "training-files";
    public const string CodePrefix = "own-";

    public static string Code(int ownTrainingId) => CodePrefix + ownTrainingId;

    /// <summary>The id in "own-12"; null for any other code.</summary>
    public static int? IdOf(string? trainingCode) =>
        trainingCode is not null && trainingCode.StartsWith(CodePrefix, StringComparison.Ordinal)
        && int.TryParse(trainingCode.AsSpan(CodePrefix.Length), out var id) ? id : null;

    /// <summary>About how long it takes: 2 minutes a page of a PDF whose pages are known, plus a minute for a quiz; null when unknown.</summary>
    public static int? Minutes(string kind, int? pageCount, bool hasQuiz) =>
        kind == "pdf" && pageCount is > 0 ? 2 * pageCount.Value + (hasQuiz ? 1 : 0) : null;
}

public enum TrainingPdfStatus { Ok, Empty, NotPdf, TooLarge }

/// <summary>What the upload check found: the fingerprint of the bytes as uploaded and, when it could be read, the page count.</summary>
public sealed record TrainingPdfCheck(TrainingPdfStatus Status, byte[]? Sha256 = null, int? PageCount = null)
{
    public bool IsOk => Status == TrainingPdfStatus.Ok;
}

/// <summary>
/// The file of an imported training: a PDF only, told by its first bytes ("%PDF-"), never its name; at most 10 MB (proofs
/// stay 5 MB). Slides and Word files are saved as PDF first. A password-protected PDF is accepted (the person's viewer
/// asks for it); its pages are counted only when the file can be read.
/// </summary>
public static class TrainingPdf
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const string Accept = ".pdf,application/pdf";

    public static TrainingPdfCheck Inspect(byte[] content)
    {
        if (content.Length == 0) return new(TrainingPdfStatus.Empty);
        if (!content.AsSpan().StartsWith("%PDF-"u8)) return new(TrainingPdfStatus.NotPdf);
        if (content.Length > MaxBytes) return new(TrainingPdfStatus.TooLarge);
        return new(TrainingPdfStatus.Ok, SHA256.HashData(content), Pages(content));
    }

    private static int? Pages(byte[] content)
    {
        try
        {
            using var document = PdfDocument.Open(content);
            return document.NumberOfPages > 0 ? document.NumberOfPages : null;
        }
        catch (Exception)
        {
            return null;   // encrypted or unusual: still accepted, the minutes are not shown
        }
    }

    /// <summary>The text key of the message for a refused file.</summary>
    public static string MessageKey(TrainingPdfStatus status) => status == TrainingPdfStatus.TooLarge ? "OwnTrainingFileTooLarge" : "OwnTrainingFileNotPdf";
}

/// <summary>Where a training video lives. <see cref="EmbedUrl"/>: the player added to the page only after a click
/// (youtube-nocookie.com, player.vimeo.com with dnt=1); null for another site, which opens in a new tab, never embedded.</summary>
public sealed record VideoLink(string Url, string Host, string? EmbedUrl, string SiteName)
{
    public const int MaxLength = 500;

    public bool IsEmbedded => EmbedUrl is not null;

    /// <summary>
    /// A link the owner typed: https only, at most 500 characters. YouTube (watch?v=, youtu.be/, shorts/, embed/) and
    /// Vimeo (vimeo.com/{id}, with the hash of an unlisted video) are recognised; any other https site is a plain link.
    /// Null for anything else (http:, javascript:, data:, no host, too long).
    /// </summary>
    public static VideoLink? Parse(string? text)
    {
        var url = text?.Trim();
        if (string.IsNullOrEmpty(url) || url.Length > MaxLength) return null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(uri.Host)
            || !string.IsNullOrEmpty(uri.UserInfo))
            return null;
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal)) host = host[4..];
        var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (host is "youtube.com" or "m.youtube.com" or "youtube-nocookie.com" or "youtu.be")
        {
            var id = host == "youtu.be"
                ? parts.FirstOrDefault()
                : parts.Length >= 2 && parts[0] is "shorts" or "embed" or "live" ? parts[1]
                : parts.Length >= 1 && parts[0] == "watch" ? Query(uri, "v") : null;
            if (id is not null && IsVideoId(id))
                return new VideoLink(uri.AbsoluteUri, "youtube", $"https://www.youtube-nocookie.com/embed/{id}", "YouTube");
        }
        if (host is "vimeo.com" or "player.vimeo.com")
        {
            var numbers = parts.SkipWhile(p => p == "video").ToList();
            if (numbers.Count >= 1 && numbers[0].Length is > 0 and <= 15 && numbers[0].All(char.IsAsciiDigit))
            {
                var hash = numbers.Count >= 2 && numbers[1].Length <= 20 && numbers[1].All(char.IsAsciiLetterOrDigit) ? numbers[1] : Query(uri, "h");
                var embed = $"https://player.vimeo.com/video/{numbers[0]}?dnt=1" + (hash is { Length: > 0 and <= 20 } h && h.All(char.IsAsciiLetterOrDigit) ? $"&h={h}" : "");
                return new VideoLink(uri.AbsoluteUri, "vimeo", embed, "Vimeo");
            }
        }
        return new VideoLink(uri.AbsoluteUri, "other", null, host);
    }

    private static bool IsVideoId(string id) => id.Length is >= 6 and <= 20 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    private static string? Query(Uri uri, string name) =>
        uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2)).FirstOrDefault(p => p[0] == name && p.Length == 2)?[1] is { } value ? Uri.UnescapeDataString(value) : null;
}

/// <summary>One question the owner wrote: 2 to 4 answers, <see cref="Right"/> the index of the right one.</summary>
public sealed record TrainingQuestion(
    [property: JsonPropertyName("q")] string Question,
    [property: JsonPropertyName("choices")] IReadOnlyList<string> Choices,
    [property: JsonPropertyName("right")] int Right);

/// <summary>A question as the form sent it: blank answers are dropped; <see cref="Right"/> holds the answers ticked as right.</summary>
public sealed record QuizDraft(string? Question, IReadOnlyList<string?> Choices, IReadOnlyList<int> Right);

/// <summary>The owner's quiz: 0 to 5 questions, 2 to 4 answers each, exactly one right; question 300 characters, answer 150.</summary>
public static class OwnTrainingQuiz
{
    public const int MaxQuestions = 5;
    public const int MinChoices = 2;
    public const int MaxChoices = 4;
    public const int MaxQuestionLength = 300;
    public const int MaxChoiceLength = 150;

    private static readonly JsonSerializerOptions Json = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The quiz to save, or the text key of what to fix. A question left entirely blank is ignored.</summary>
    public static (IReadOnlyList<TrainingQuestion> Quiz, string? ErrorKey) Check(IEnumerable<QuizDraft> drafts)
    {
        var quiz = new List<TrainingQuestion>();
        foreach (var draft in drafts)
        {
            var question = draft.Question?.Trim() ?? "";
            var kept = draft.Choices.Select((c, i) => (Text: c?.Trim() ?? "", Index: i)).Where(c => c.Text.Length > 0).ToList();
            if (question.Length == 0 && kept.Count == 0) continue;
            if (question.Length == 0) return ([], "OwnTrainingQuizQuestionRequired");
            if (question.Length > MaxQuestionLength || kept.Any(c => c.Text.Length > MaxChoiceLength)) return ([], "OwnTrainingQuizTooLong");
            if (kept.Count is < MinChoices or > MaxChoices) return ([], "OwnTrainingQuizChoices");
            var right = draft.Right.Distinct().Where(r => kept.Any(c => c.Index == r)).ToList();
            if (right.Count != 1 || draft.Right.Distinct().Count() != 1) return ([], "OwnTrainingQuizRight");
            quiz.Add(new TrainingQuestion(question, kept.Select(c => c.Text).ToList(), kept.FindIndex(c => c.Index == right[0])));
        }
        return quiz.Count > MaxQuestions ? ([], "OwnTrainingQuizTooMany") : (quiz, null);
    }

    public static string? ToJson(IReadOnlyList<TrainingQuestion> quiz) => quiz.Count == 0 ? null : JsonSerializer.Serialize(quiz, Json);

    public static IReadOnlyList<TrainingQuestion> FromJson(string? json) =>
        string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<TrainingQuestion>>(json) ?? [];

    /// <summary>The questions answered wrongly (or not at all), by index; <paramref name="answers"/>: the choice picked per question.</summary>
    public static IReadOnlyList<int> Wrong(IReadOnlyList<TrainingQuestion> quiz, IReadOnlyDictionary<int, int> answers) =>
        Enumerable.Range(0, quiz.Count).Where(i => !answers.TryGetValue(i, out var a) || a != quiz[i].Right).ToList();
}

/// <summary>The fingerprint of a training's content: what a completion proves the person was given.</summary>
public static class OwnTrainingContent
{
    /// <summary>
    /// SHA-256 of the canonical JSON {"v":1,"title","culture","kind","file" (hex SHA-256 of the PDF) or "url","quiz"}: the
    /// same content always gives the same hash; any change to the title, file, link, language or quiz changes it.
    /// </summary>
    public static byte[] Hash(string title, string culture, string kind, byte[]? fileSha256, string? videoUrl, IReadOnlyList<TrainingQuestion> quiz)
    {
        var canonical = JsonSerializer.Serialize(new
        {
            v = 1,
            title,
            culture,
            kind,
            file = fileSha256 is null ? null : Convert.ToHexString(fileSha256).ToLowerInvariant(),
            url = videoUrl,
            quiz = quiz.Select(q => new { q = q.Question, choices = q.Choices, right = q.Right }),
        });
        return SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
    }
}

/// <summary>
/// An imported training on a person's link (roadmap #39, tenant.SigningBundle_Get result 3): one to take (the latest
/// version) or one completed through this link (that version). <see cref="Opened"/>: the version to take was opened.
/// </summary>
public sealed record SigningTraining
{
    public int OwnTrainingId { get; init; }
    public int OwnTrainingVersionId { get; init; }
    public string Title { get; init; } = "";
    public string Culture { get; init; } = "en";
    public string Kind { get; init; } = "pdf";
    public string? FileName { get; init; }
    public int? PageCount { get; init; }
    public string? VideoUrl { get; init; }
    public string? VideoHost { get; init; }
    public string? QuizJson { get; init; }
    public byte[] ContentHash { get; init; } = [];
    public bool IsPending { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public bool Opened { get; init; }

    public IReadOnlyList<TrainingQuestion> Quiz => OwnTrainingQuiz.FromJson(QuizJson);
    public bool HasQuiz => !string.IsNullOrEmpty(QuizJson);
    public VideoLink? Video => Kind == "video" ? VideoLink.Parse(VideoUrl) : null;
    public int? Minutes => OwnTrainings.Minutes(Kind, PageCount, HasQuiz);
}
