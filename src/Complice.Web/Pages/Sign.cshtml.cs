using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Storage;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages;

/// <summary>
/// Public page an employee opens from their email: read the policy, confirm, type their name (AD-7).
/// No account: the link's token is the only key, and it works once.
/// </summary>
[EnableRateLimiting("signing")]
public class SignModel(EmployeeData employees, PolicyData policies, PolicyQuiz quiz, IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Token { get; set; } = "";
    [BindProperty] public bool Confirmed { get; set; }
    [BindProperty] public string? TypedName { get; set; }
    /// <summary>Quiz answers: question code to choice code.</summary>
    [BindProperty] public Dictionary<string, string> Answers { get; set; } = [];

    public SigningPage? Link { get; private set; }
    public TemplateVersion? Version { get; private set; }
    public IReadOnlyList<DocumentBlock> Document { get; private set; } = [];
    public string? LogoDataUrl { get; private set; }
    public DateTime? SignedUtc { get; private set; }
    public IReadOnlyList<QuizQuestion> Questions { get; private set; } = [];
    /// <summary>Questions answered wrongly on the last try: their explanation is shown.</summary>
    public IReadOnlyList<string> WrongAnswers { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        TypedName ??= Link?.FullName;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Link is not { LinkStatus: "ok", IsInForce: true } link || Version is null) return Page();

        if (!Confirmed) ModelState.AddModelError(nameof(Confirmed), t["SignConfirmRequired"]);
        var name = TypedName?.Trim() ?? "";
        if (name.Length == 0) ModelState.AddModelError(nameof(TypedName), t["SignNameRequired"]);
        WrongAnswers = PolicyQuiz.Wrong(Questions, Answers);
        if (WrongAnswers.Count > 0) ModelState.AddModelError(nameof(Answers), t[Answers.Count < Questions.Count ? "SignQuizAnswerAll" : "SignQuizTryAgain"]);
        if (!ModelState.IsValid) return Page();

        // The hash covers exactly the text this page showed, in this language.
        var text = TemplateRenderer.ToPlainText(Document);
        var result = await employees.SignAsync(link.TenantId, Token, name[..Math.Min(name.Length, 200)], Culture, text,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(),
            Questions.Count > 0 ? Questions.ToDictionary(q => q.QuestionCode, q => Answers[q.QuestionCode]) : null, cancellationToken);
        if (result == SignStatus.QuizNotPassed)
        {
            ModelState.AddModelError(nameof(Answers), t["SignQuizTryAgain"]);
            return Page();
        }
        if (result == SignStatus.NameRequired)
        {
            ModelState.AddModelError(nameof(TypedName), t["SignNameRequired"]);
            return Page();
        }
        // Not RedirectToPage: lowercase URLs would lowercase the token, and tokens are case-sensitive.
        return LocalRedirect($"/{Culture}/sign/{Uri.EscapeDataString(Token)}");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Link = await employees.GetSigningPageAsync(Token, cancellationToken);
        if (Link is null) return;

        SignedUtc = Link.SignedUtc;
        Version = Link.OwnPolicyId is { } ownPolicyId
            ? OwnPolicies.AsVersion(ownPolicyId, null, Link.TitleEn, Link.TitleFr, Link.BodyEn, Link.BodyFr, Link.AdoptedOn)
            : await policies.GetVersionAsync(Link.JurisdictionCode, Link.TemplateCode, Link.TemplateVersionId, cancellationToken);
        if (Version is not null && SignedUtc is null && Link.IsInForce)
        {
            Document = PolicyText.Render(Version, Link.Values, Link.LegalName, Link.AdoptedOn, Culture);
            Questions = await quiz.ForTemplateAsync(Link.JurisdictionCode, Link.TemplateCode, cancellationToken);
            LogoDataUrl = await LogoFile.DataUrlAsync(files, Link.LogoFileKey, Link.LogoContentType, cancellationToken);
        }
    }
}
