using Complice.Core.Employees;
using Complice.Core.Training;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// Roadmap #39 (docs/design/imported-training-2026-12-16.md, P2): one of the business's own trainings, taken through the
/// person's link (no account). Open the PDF or play the video (the open is recorded), answer the owner's quiz if any,
/// type your name, confirm. The proof says what Complice knows: opened at, the quiz, the name typed; never "read" or "watched".
/// </summary>
[EnableRateLimiting("signing")]
public class SignTrainingModel(EmployeeData employees, OwnTrainingData trainings, OwnTrainingFiles files, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Token { get; set; } = "";
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    /// <summary>The player was asked for (after the click): the page shows it.</summary>
    [BindProperty(SupportsGet = true, Name = "play")] public bool Play { get; set; }
    /// <summary>The version the form showed: a change since is refused and shown again.</summary>
    [BindProperty] public int Version { get; set; }
    [BindProperty] public string? TypedName { get; set; }
    [BindProperty] public string? NameChecked { get; set; }
    /// <summary>Quiz answers: question index to choice index.</summary>
    [BindProperty] public Dictionary<int, int> Answers { get; set; } = [];

    public SigningBundle? Link { get; private set; }
    public SigningTraining? Training { get; private set; }
    public IReadOnlyList<int> WrongAnswers { get; private set; } = [];
    public bool Changed { get; private set; }
    public bool NotOpened { get; private set; }
    public bool NameDiffers { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public string HomeUrl => $"/{Culture}/sign/{Uri.EscapeDataString(Token)}";
    public string PageUrl => $"{HomeUrl}/training/{Id}";
    public string OpenUrl => $"{PageUrl}?handler=Open";
    public bool IsPack => Link is { IsPerPerson: true } link && link.LinkStatus != "expired" && link.ShowsRights(OntarioClock.Today);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Link is not null && ProvinceSite.OtherSiteUrl(HttpContext, Link.JurisdictionCode) is { } site) return Redirect(site);
        if (Link is null || Link.BusinessClosed) return LocalRedirect(HomeUrl);
        // The steps of a new hire's checklist are done in order; their rights come first.
        if (IsPack && Link.RightsDoneOn is null) return LocalRedirect(HomeUrl + "?step=rights");
        if (Training is { IsPending: false }) return LocalRedirect(HomeUrl);
        TypedName ??= Link.LastTypedName;
        return Page();
    }

    /// <summary>
    /// Opens the training through the link and records the first open: the PDF inline (only while it has its fingerprint
    /// at upload), the player on this page (YouTube or Vimeo, after this click), or the other site in the new tab.
    /// 404 for a version this person was not sent, as for an unknown link.
    /// </summary>
    public async Task<IActionResult> OnGetOpenAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Link is not { BusinessClosed: false } link || Training is not { } training) return NotFound();
        if (await trainings.OpenAsync(link.TenantId, Token, training.OwnTrainingVersionId, cancellationToken) is not { } opened) return NotFound();
        if (opened.Kind == "pdf")
        {
            if (opened.FileKey is null || opened.FileSha256 is null
                || await files.ReadAsync(opened.FileKey, opened.FileSha256, cancellationToken) is not { } bytes) return NotFound();
            Response.Headers.XContentTypeOptions = "nosniff";
            return PolicyFiles.Inline(this, bytes, opened.FileName ?? "training.pdf");
        }
        var video = VideoLink.Parse(opened.VideoUrl);
        if (video is null) return NotFound();
        return video.IsEmbedded ? LocalRedirect(PageUrl + "?play=true#video") : Redirect(video.Url);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Link is not { LinkStatus: "ok", BusinessClosed: false } link) return LocalRedirect(HomeUrl);
        if (Training is not { IsPending: true } training) return LocalRedirect(HomeUrl);
        if (Version != training.OwnTrainingVersionId)
        {
            Changed = true;
            return Page();
        }

        var name = string.Join(' ', (TypedName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        var quiz = training.Quiz;
        // NH-05: a name with nothing in common with the name on file is asked about once; confirming again keeps it.
        if (name.Length > 0 && OwnTrainingQuiz.Wrong(quiz, Answers).Count == 0
            && !TypedNames.Resembles(name, link.FullName) && !string.Equals(NameChecked, name, StringComparison.Ordinal))
        {
            NameDiffers = true;
            NameChecked = name;
            return Page();
        }

        var typed = name[..Math.Min(name.Length, 200)];
        var nameEntry = link.LastTypedName is { } earlier && string.Equals(earlier, typed, StringComparison.Ordinal) ? "kept" : "typed";
        var answers = Enumerable.Range(0, quiz.Count).Select(i => Answers.TryGetValue(i, out var a) ? a : -1).ToList();
        var result = await trainings.CompleteAsync(link.TenantId, Token, training.OwnTrainingVersionId, typed, Culture, answers, nameEntry,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        switch (result)
        {
            case TrainingCompletionStatus.Done:
            case TrainingCompletionStatus.Already:
                return LocalRedirect(HomeUrl);
            case TrainingCompletionStatus.NotOpened:
                NotOpened = true;
                return Page();
            case TrainingCompletionStatus.Wrong:
                WrongAnswers = OwnTrainingQuiz.Wrong(quiz, Answers);
                ModelState.AddModelError(nameof(Answers), t["OwnTrainingQuizTryAgain"]);
                return Page();
            case TrainingCompletionStatus.NameRequired:
                ModelState.AddModelError(nameof(TypedName), t["SignNameRequired"]);
                return Page();
            case TrainingCompletionStatus.Changed:
                await LoadAsync(cancellationToken);
                Changed = true;
                return Training is null ? LocalRedirect(HomeUrl) : Page();
            default:
                return LocalRedirect(HomeUrl);
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Link = await employees.GetSigningBundleAsync(Token, cancellationToken);
        Training = Link?.Trainings.FirstOrDefault(x => x.OwnTrainingId == Id && x.IsPending)
            ?? Link?.Trainings.FirstOrDefault(x => x.OwnTrainingId == Id);
    }
}
