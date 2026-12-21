using Complice.Core.Auth;
using Complice.Core.Storage;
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
// Security review L9: a request well above the logo limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(2 * Complice.Core.Storage.LogoFile.MaxBytes)]
public class BusinessModel(BusinessData business, AuthData auth, IFileStore files, Complice.Core.Policies.PolicyData policies,
    IStringLocalizer<SharedResource> t) : PageModel
{
    public const string SavedKey = "BusinessSaved";
    /// <summary>QA pre-pilot m-08: the business was renamed while policies were in force. Said once with the "saved"
    /// message, and once on the policies page: adopted policies keep the name they were signed with.</summary>
    public const string RenamedKey = "BusinessRenamedWithPolicies";
    /// <summary>Quality round 3: the business was just created; the first policy's form says so and links to the dashboard.</summary>
    public const string JustSetUpKey = "BusinessJustSetUp";
    public const string LogoMessageKey = "BusinessLogoMessage";
    public const string StaffRemindersMessageKey = "BusinessStaffRemindersMessage";

    [BindProperty] public string? LegalName { get; set; }
    [BindProperty] public Dictionary<string, string?> Answers { get; set; } = new();
    [BindProperty] public IFormFile? Logo { get; set; }


    /// <summary>The current logo (roadmap #33) as a data: URL, for the preview.</summary>
    public string? LogoDataUrl { get; private set; }
    public string? LogoMessage { get; private set; }
    public string? LogoError { get; private set; }
    /// <summary>Automatic reminders to staff (roadmap #87, slice G) are on.</summary>
    public bool StaffRemindersOn { get; private set; } = true;
    public string? StaffRemindersMessage { get; private set; }

    /// <summary>An accountant sets up a new client of their practice (roadmap #24), even while another business is open.</summary>
    [BindProperty(SupportsGet = true)] public bool Client { get; set; }

    /// <summary>Owner report, quality round 3: the page the profile was opened from (the Account menu's "Business
    /// profile"); saving goes back there, where the layout says it was saved. Otherwise the dashboard, as before.</summary>
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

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
            LogoDataUrl = await LogoFile.DataUrlAsync(files, profile.LogoFileKey, profile.LogoContentType, cancellationToken);
            LogoMessage = TempData[LogoMessageKey] as string;
            StaffRemindersOn = profile.StaffRemindersEnabled;
            StaffRemindersMessage = TempData[StaffRemindersMessageKey] as string;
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
        var before = tenantId is { } id ? await business.GetAsync(id, cancellationToken) : null;
        var jurisdiction = tenantId is not null ? before?.JurisdictionCode : RequestJurisdiction.Get(HttpContext);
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
            // QA pre-pilot m-08: nothing changes in the adopted policies (their text was signed); the owner is told how
            // to update one if they want the new name.
            if (!string.Equals(before?.LegalName, name, StringComparison.Ordinal) && (await policies.InForceAsync(existing, cancellationToken)).Count > 0)
                TempData[RenamedKey] = true;
            if (Url.IsLocalUrl(ReturnUrl) && !ReturnUrl.Contains("/app/business", StringComparison.OrdinalIgnoreCase)) return LocalRedirect(ReturnUrl);
            return RedirectToDashboard();
        }

        var created = await business.CreateAsync(userId, jurisdiction, name, Culture, answers, cancellationToken, asClient: Client);
        switch (created.Status)
        {
            case CreateBusinessStatus.Created:
                await UserClaims.SignInAsync(HttpContext, created.User!);
                // Quality round 3: the first step's form at once (the checklist's "Choose a policy", the "Start here"
                // policy), one screen and one click less; its note links to the dashboard and the list of rules. Not for
                // an accountant's client, nor a business with staff in another province (the dashboard explains that).
                if (!Client && answers.GetValueOrDefault(ProfileQuestionCodes.AllInProvince) == "yes")
                {
                    TempData[JustSetUpKey] = true;
                    return RedirectToPage("/App/Policies", new { culture = Culture, start = true });
                }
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

    /// <summary>Uploads or replaces the logo (roadmap #33): a PNG or JPEG of at most 1 MB, checked from its first bytes.</summary>
    public async Task<IActionResult> OnPostLogoAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId || await business.GetAsync(tenantId, cancellationToken) is not { } profile)
            return RedirectToPage(new { culture = Culture });
        var error = "LogoMissing";
        if (Logo is { Length: > 0 } upload)
        {
            var header = new byte[8];
            await using (var peek = upload.OpenReadStream())
                await peek.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
            var (check, extension, contentType) = LogoFile.Inspect(upload.Length, header);
            error = check switch { LogoCheck.Ok => "", LogoCheck.TooLarge => "LogoTooLarge", _ => "LogoWrongType" };
            if (check == LogoCheck.Ok)
            {
                var key = ProofFile.NewKey(profile.PublicId, LogoFile.Folder, extension!);
                await using (var content = upload.OpenReadStream())
                    await files.SaveAsync(key, content, contentType!, cancellationToken);
                var (saved, oldKey) = await business.SaveLogoAsync(tenantId, UserClaims.UserId(User), key, contentType, cancellationToken);
                if (!saved)
                {
                    await files.DeleteAsync(key, cancellationToken);
                    return NotFound();
                }
                if (oldKey is not null) await files.DeleteAsync(oldKey, cancellationToken);
                TempData[LogoMessageKey] = t["LogoSaved"].Value;
                return RedirectToPage(null, null, new { culture = Culture }, "logo");
            }
        }
        LogoError = t[error].Value;
        return await OnGetAsync(cancellationToken);
    }

    /// <summary>Turns the automatic reminders to staff on or off (roadmap #87, slice G).</summary>
    public async Task<IActionResult> OnPostStaffRemindersAsync(bool enabled, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage(new { culture = Culture });
        if (!await business.SetStaffRemindersAsync(tenantId, enabled, cancellationToken)) return NotFound();
        TempData[StaffRemindersMessageKey] = t[enabled ? "StaffRemindersTurnedOn" : "StaffRemindersOffNote"].Value;
        return RedirectToPage(null, null, new { culture = Culture }, "staff-reminders");
    }

    public async Task<IActionResult> OnPostRemoveLogoAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage(new { culture = Culture });
        var (saved, oldKey) = await business.SaveLogoAsync(tenantId, UserClaims.UserId(User), null, null, cancellationToken);
        if (!saved) return NotFound();
        if (oldKey is not null) await files.DeleteAsync(oldKey, cancellationToken);
        TempData[LogoMessageKey] = t["LogoRemoved"].Value;
        return RedirectToPage(null, null, new { culture = Culture }, "logo");
    }

    private IActionResult RedirectToDashboard() => RedirectToPage("/App/Index", new { culture = Culture });
}
