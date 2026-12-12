using Complice.Core.Auth;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// Business setup after the first sign-in, and later the place to change the answers (AD-16).
/// A user without a business creates one here; a user with one edits it.
/// </summary>
public class BusinessModel(BusinessData business, AuthData auth, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string SavedKey = "BusinessSaved";

    [BindProperty] public string? LegalName { get; set; }
    [BindProperty] public Dictionary<string, string?> Answers { get; set; } = new();

    /// <summary>An accountant sets up a new client of their practice (roadmap #24), even while another business is open.</summary>
    [BindProperty(SupportsGet = true)] public bool Client { get; set; }

    public IReadOnlyList<ProfileQuestion> Questions { get; private set; } = [];
    public bool IsNew { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (Client && !UserClaims.HasPractice(User)) return RedirectToPage("/App/Clients", new { culture = Culture });
        if (!Client && UserClaims.TenantId(User) is { } tenantId)
        {
            var profile = await business.GetAsync(tenantId, cancellationToken);
            if (profile is null) return NotFound();
            LegalName = profile.LegalName;
            Answers = profile.Answers.ToDictionary(a => a.Key, a => (string?)a.Value);
            Questions = await business.ListQuestionsAsync(profile.JurisdictionCode, cancellationToken);
        }
        else
        {
            IsNew = true;
            Questions = await business.ListQuestionsAsync(RequestJurisdiction.Get(HttpContext), cancellationToken);

            // Answers carried from the public quiz (?Answers[headcount]=n25_49...): pre-checked, still editable.
            foreach (var question in Questions)
            {
                var carried = Request.Query[$"Answers[{question.QuestionCode}]"].ToString();
                if (question.Options.Any(o => o.OptionCode == carried)) Answers[question.QuestionCode] = carried;
            }
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var tenantId = Client ? null : UserClaims.TenantId(User);
        IsNew = tenantId is null;
        var jurisdiction = tenantId is { } id
            ? (await business.GetAsync(id, cancellationToken))?.JurisdictionCode
            : RequestJurisdiction.Get(HttpContext);
        if (jurisdiction is null) return NotFound();

        Questions = await business.ListQuestionsAsync(jurisdiction, cancellationToken);
        if (Questions.Count == 0)
        {
            ModelState.AddModelError("", t["JurisdictionNotOpen"]);
            return Page();
        }

        var name = LegalName?.Trim() ?? "";
        if (name.Length == 0) ModelState.AddModelError(nameof(LegalName), t["BusinessNameRequired"]);

        var answers = new Dictionary<string, string>();
        foreach (var question in Questions)
        {
            var picked = Answers.GetValueOrDefault(question.QuestionCode);
            if (question.Options.Any(o => o.OptionCode == picked)) answers[question.QuestionCode] = picked!;
            else ModelState.AddModelError($"Answers[{question.QuestionCode}]", t["AnswerRequired"]);
        }

        if (!ModelState.IsValid) return Page();

        var userId = UserClaims.UserId(User);
        if (tenantId is { } existing)
        {
            var saved = await business.SaveAsync(existing, userId, name, answers, cancellationToken);
            if (saved == SaveBusinessStatus.NotFound) return NotFound();
            if (saved != SaveBusinessStatus.Saved)
            {
                ModelState.AddModelError("", t["AnswerRequired"]);
                return Page();
            }
            TempData[SavedKey] = true;
            return RedirectToDashboard();
        }

        var created = await business.CreateAsync(userId, jurisdiction, name, Culture, answers, cancellationToken, asClient: Client);
        switch (created.Status)
        {
            case CreateBusinessStatus.Created:
                await UserClaims.SignInAsync(HttpContext, created.User!);
                return RedirectToDashboard();
            case CreateBusinessStatus.UserHasBusiness:
                // Set up on another device: refresh the cookie and show that business.
                if (await auth.GetUserAsync(userId, cancellationToken) is { } user) await UserClaims.SignInAsync(HttpContext, user);
                return RedirectToDashboard();
            case CreateBusinessStatus.ClientLimit:
                ModelState.AddModelError("", t["ClientsFull", Practices.MaxClients]);
                return Page();
            case CreateBusinessStatus.PracticeRequired:
                return RedirectToPage("/App/Clients", new { culture = Culture });
            case CreateBusinessStatus.JurisdictionNotOpen:
                ModelState.AddModelError("", t["JurisdictionNotOpen"]);
                return Page();
            default:
                ModelState.AddModelError("", t["AnswerRequired"]);
                return Page();
        }
    }

    private IActionResult RedirectToDashboard() => RedirectToPage("/App/Index", new { culture = Culture });
}
