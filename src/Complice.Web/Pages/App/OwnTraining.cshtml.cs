using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>One question of the form: its text, up to four answers, and the index of the answer ticked as right.</summary>
public sealed class QuizQuestionForm
{
    public string? Text { get; set; }
    public List<string?> Choices { get; set; } = [];
    public int? Right { get; set; }
}

/// <summary>
/// Roadmap #39 (docs/design/imported-training-2026-12-16.md, O2 to O4): the business imports its own training, a PDF or a
/// video link, with an optional quiz it writes, and sends it to its staff like a policy (the same per-person link and
/// email). Without an id: add one. With an id: who took it, send it to more people, change it (a new version; people who
/// finished keep their proof), remove it. Complice does not review the content and never says it meets a legal requirement.
/// </summary>
[RequestSizeLimit(TrainingPdf.MaxBytes + 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = TrainingPdf.MaxBytes + 1024 * 1024)]
public class OwnTrainingModel(
    BusinessData business, OwnTrainingData trainings, OwnTrainingFiles files, EmployeeData employees, BillingData billing,
    SigningRequests signingRequests, OutboxSignal outbox, IStringLocalizer<SharedResource> t) : PageModel
{
    public const int QuizSlots = OwnTrainingQuiz.MaxQuestions;
    public const int ChoiceSlots = OwnTrainingQuiz.MaxChoices;
    private const string MessageKey = "OwnTrainingMessage";

    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public string? Title { get; set; }
    [BindProperty] public string Kind { get; set; } = "pdf";
    [BindProperty] public IFormFile? File { get; set; }
    [BindProperty] public string? VideoUrl { get; set; }
    [BindProperty] public string ContentCulture { get; set; } = "en";
    [BindProperty] public int? ValidMonths { get; set; }
    [BindProperty] public List<QuizQuestionForm> Questions { get; set; } = [];
    [BindProperty] public List<int> EmployeeIds { get; set; } = [];
    [BindProperty] public long? ShownTicks { get; set; }

    public OwnTrainingDetail? Training { get; private set; }
    public IReadOnlyList<OwnTrainingPerson> People { get; private set; } = [];
    public string? Message { get; private set; }
    public ShownSigningLink? ShownLink { get; private set; }
    public long NowTicks { get; } = DateTime.UtcNow.Ticks;
    public string Culture => Cultures.Current(HttpContext);
    public bool IsNew => Id is null;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!IsNew)
        {
            if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
            FillForm();
        }
        else ContentCulture = Culture;
        PadQuiz();
        Message = TempData[MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!IsNew && !await LoadAsync(tenantId, cancellationToken)) return NotFound();
        // Checked first so that a free plan never leaves a file in storage.
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true) return PlanRequired();

        var title = Title?.Trim() ?? "";
        if (title.Length == 0) ModelState.AddModelError(nameof(Title), t["OwnTrainingTitleRequired"]);
        else if (title.Length > OwnTrainings.MaxTitle) title = title[..OwnTrainings.MaxTitle];
        var culture = ContentCulture == "fr" ? "fr" : "en";
        if (ValidMonths is { } months && (months < 1 || months > OwnTrainings.MaxValidMonths))
            ModelState.AddModelError(nameof(ValidMonths), t["OwnTrainingValidMonthsRange", OwnTrainings.MaxValidMonths]);
        var (quiz, quizError) = OwnTrainingQuiz.Check(Questions.Select(q =>
            new QuizDraft(q.Text, q.Choices, q.Right is { } r ? [r] : [])));
        if (quizError is not null) ModelState.AddModelError(nameof(Questions), t[quizError]);

        VideoLink? video = null;
        byte[]? content = null;
        TrainingPdfCheck? check = null;
        var kind = Kind == "video" ? "video" : "pdf";
        if (kind == "video")
        {
            video = VideoLink.Parse(VideoUrl);
            if (video is null) ModelState.AddModelError(nameof(VideoUrl), t["OwnTrainingVideoInvalid"]);
        }
        else if (File is { Length: > 0 } upload)
        {
            if (upload.Length > TrainingPdf.MaxBytes) ModelState.AddModelError(nameof(File), t["OwnTrainingFileTooLarge"]);
            else
            {
                using var buffer = new MemoryStream();
                await using (var stream = upload.OpenReadStream()) await stream.CopyToAsync(buffer, cancellationToken);
                content = buffer.ToArray();
                check = TrainingPdf.Inspect(content);
                if (!check.IsOk) ModelState.AddModelError(nameof(File), t[TrainingPdf.MessageKey(check.Status)]);
            }
        }
        else if (Training is not { Kind: "pdf" })
        {
            ModelState.AddModelError(nameof(File), t["OwnTrainingFileRequired"]);
        }
        if (!ModelState.IsValid)
        {
            PadQuiz();
            return Page();
        }

        OwnTrainingFile? file = null;
        if (kind == "pdf")
        {
            if (content is not null && check is { Sha256: { } sha })
            {
                var profile = (await business.GetAsync(tenantId, cancellationToken))!;
                var key = await files.SaveAsync(profile.PublicId, content, cancellationToken);
                file = new OwnTrainingFile(key, Complice.Core.Storage.ProofFile.DisplayName(File!.FileName, ".pdf"), sha, content.Length, check.PageCount);
            }
            else
            {
                // A change without a new file keeps the file of the version in force.
                var current = Training!;
                file = new OwnTrainingFile(current.FileKey!, current.FileName!, current.FileSha256!, current.FileBytes ?? 0, current.PageCount);
            }
        }

        var result = await trainings.SaveAsync(tenantId, UserClaims.UserId(User), Id,
            new OwnTrainingInput(title, culture, ValidMonths, kind, file, video, quiz), cancellationToken);
        switch (result.Status)
        {
            case OwnTrainingSaveStatus.Saved:
                TempData[MessageKey] = t[IsNew ? "OwnTrainingSavedNew" : result.Changed ? "OwnTrainingSavedVersion" : "OwnTrainingSavedSame"].Value;
                return RedirectToPage(null, null, new { culture = Culture, id = result.OwnTrainingId }, IsNew ? "send" : null);
            case OwnTrainingSaveStatus.Limit:
                ModelState.AddModelError(nameof(Title), t["OwnTrainingLimit", OwnTrainings.MaxPerBusiness]);
                PadQuiz();
                return Page();
            case OwnTrainingSaveStatus.PlanRequired:
                return PlanRequired();
            default:
                return NotFound();
        }
    }

    /// <summary>O3: the training goes to the people ticked, in the same per-person email as their policies.</summary>
    public async Task<IActionResult> OnPostSendAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (IsNew || !await LoadAsync(tenantId, cancellationToken)) return NotFound();
        var chosen = EmployeeIds.Where(id => People.Any(p => p.EmployeeId == id)).ToHashSet();
        if (chosen.Count == 0)
        {
            TempData[MessageKey] = t["TrainingPeopleRequired"].Value;
            return RedirectToPage(null, null, new { culture = Culture, id = Id }, "send");
        }
        IReadOnlyList<int>? assigned;
        try
        {
            assigned = await trainings.AssignAsync(tenantId, UserClaims.UserId(User), Id!.Value, chosen, cancellationToken);
        }
        catch (PlanRequiredException)
        {
            return PlanRequired();
        }
        if (assigned is null) return NotFound();

        var withEmail = People.Where(p => chosen.Contains(p.EmployeeId) && p.Email is not null).Select(p => p.EmployeeId).ToHashSet();
        var queued = withEmail.Count == 0 ? 0 : await SignaturesModel.EmailPeopleAsync(HttpContext, employees, business, outbox, signingRequests,
            withEmail, SigningEmailKind.Request, ShownTicks, cancellationToken);
        if (queued is null) return PlanRequired();
        var noEmail = chosen.Count - withEmail.Count;
        TempData[MessageKey] = t["OwnTrainingSent", queued.Value].Value + (noEmail > 0 ? " " + t["OwnTrainingSentNoEmail", noEmail].Value : "");
        return RedirectToPage(null, null, new { culture = Culture, id = Id }, "send");
    }

    /// <summary>A person without an email: their per-person link (policies and trainings), to text or show as a QR code.</summary>
    public async Task<IActionResult> OnPostLinkAsync(int employeeId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (IsNew || !await LoadAsync(tenantId, cancellationToken)) return NotFound();
        if (People.FirstOrDefault(p => p.EmployeeId == employeeId) is not { } person) return NotFound();
        var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        var (status, expires) = await employees.CreateSigningLinkAsync(tenantId, UserClaims.UserId(User), null, employeeId, token, cancellationToken);
        if (status == SignatureActionStatus.PlanRequired) return PlanRequired();
        if (status != SignatureActionStatus.Done) return RedirectToPage(null, null, new { culture = Culture, id = Id }, "send");
        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        var language = (await employees.ListAsync(tenantId, cancellationToken: cancellationToken)).FirstOrDefault(e => e.EmployeeId == employeeId)?.PreferredCulture ?? Culture;
        ShownLink = ShownSigningLink.For(employeeId, person.FullName, SiteLinks.Signing(HttpContext, profile.JurisdictionCode, language, token), expires!.Value);
        Response.Headers.CacheControl = "no-store";
        FillForm();
        PadQuiz();
        return Page();
    }

    public async Task<IActionResult> OnPostRemoveAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (Id is { } id && await trainings.RemoveAsync(tenantId, UserClaims.UserId(User), id, cancellationToken))
            TempData[TrainingModel.SavedKey] = t["OwnTrainingRemoved"].Value;
        return RedirectToPage("/App/Training", new { culture = Culture });
    }

    /// <summary>The PDF of a version, only for the business that uploaded it (RLS), only while it has its fingerprint.</summary>
    public async Task<IActionResult> OnGetFileAsync(int version, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await trainings.GetFileAsync(tenantId, version, cancellationToken) is not { } file
            || await files.ReadAsync(file.FileKey, file.FileSha256, cancellationToken) is not { } bytes) return NotFound();
        return PolicyFiles.Inline(this, bytes, file.FileName);
    }

    private IActionResult PlanRequired()
    {
        TempData[BillingModel.MessageKey] = t["PlanRequiredTraining"].Value;
        return RedirectToPage("/App/Billing", new { culture = Culture });
    }

    private async Task<bool> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        if (Id is not { } id || await trainings.GetAsync(tenantId, id, cancellationToken) is not { } found) return false;
        (Training, People) = found;
        return true;
    }

    private void FillForm()
    {
        if (Training is not { } training) return;
        Title = training.Title;
        Kind = training.Kind;
        VideoUrl = training.VideoUrl;
        ContentCulture = training.Culture;
        ValidMonths = training.ValidMonths;
        Questions = training.Quiz.Select(q => new QuizQuestionForm { Text = q.Question, Choices = q.Choices.Cast<string?>().ToList(), Right = q.Right }).ToList();
    }

    /// <summary>The form always shows every question and answer box (blank ones are ignored).</summary>
    private void PadQuiz()
    {
        while (Questions.Count < QuizSlots) Questions.Add(new QuizQuestionForm());
        foreach (var question in Questions)
            while (question.Choices.Count < ChoiceSlots) question.Choices.Add(null);
    }
}
