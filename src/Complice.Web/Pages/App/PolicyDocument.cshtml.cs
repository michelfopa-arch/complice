using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>Answers to translate for the <paramref name="Employees"/> employees who read the policy in <paramref name="Culture"/>.</summary>
public sealed record UntranslatedAnswers(string Culture, int Employees, IReadOnlyList<TemplateField> Fields);

/// <summary>The policy in force, rebuilt from its immutable template version and the saved answers. Printable.
/// Also shows who signed it and sends signing links to the others.</summary>
public class PolicyDocumentModel(
    PolicyData policies, BusinessData business, EmployeeData employees, BillingData billing, PolicyQuiz quiz, OutboxSignal outbox,
    Complice.Core.Storage.IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string RequestedKey = "SignaturesRequested";

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";

    public AdoptedPolicy? Adopted { get; private set; }
    public TemplateVersion? Version { get; private set; }
    public bool IsOutdated { get; private set; }
    public bool JustAdopted { get; private set; }
    public int? JustRequested { get; private set; }
    public IReadOnlyList<DocumentBlock> Document { get; private set; } = [];
    /// <summary>The business's logo (roadmap #33), printed above the policy.</summary>
    public string? LogoDataUrl { get; private set; }
    public string LegalName { get; private set; } = "";
    public IReadOnlyList<PolicySignature> Signatures { get; private set; } = [];
    /// <summary>The questions employees answer before signing; empty when the policy has none.</summary>
    public IReadOnlyList<QuizQuestion> Questions { get; private set; } = [];
    public bool HasPaidFeatures { get; private set; }
    /// <summary>Languages employees read the policy in, where some answers are only written in the other language.</summary>
    public IReadOnlyList<UntranslatedAnswers> Untranslated { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>Employees a link can be sent to: not signed yet, and with an email address.</summary>
    public IEnumerable<PolicySignature> ToAsk => Signatures.Where(s => s.SignedUtc is null && s.Email is not null);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        JustAdopted = TempData[PolicyModel.AdoptedKey] is true;
        JustRequested = TempData[RequestedKey] as int?;
        return Page();
    }

    public async Task<IActionResult> OnPostRequestSignaturesAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        var profile = await business.GetAsync(UserClaims.TenantId(User)!.Value, cancellationToken);
        var requests = ToAsk.Select(employee =>
        {
            var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
            var link = $"{Request.Scheme}://{Request.Host}/{employee.PreferredCulture}/sign/{token}";
            var (subject, html, text) = SignatureEmail.Build(t, employee.PreferredCulture, profile!.LegalName, Version!.Title(employee.PreferredCulture), link, profile.JurisdictionCode);
            return new SignatureRequest(employee.EmployeeId, token, subject, html, text);
        }).ToList();

        int queued;
        try
        {
            queued = requests.Count == 0 ? 0 : await employees.RequestSignaturesAsync(
                UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Adopted!.AdoptedPolicyId, requests, cancellationToken);
        }
        catch (PlanRequiredException)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredSignatures"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }
        if (queued > 0) outbox.Notify();

        TempData[RequestedKey] = queued;
        return RedirectToPage(new { culture = Culture, code = Code });
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        LegalName = profile.LegalName;
        LogoDataUrl = await Complice.Core.Storage.LogoFile.DataUrlAsync(files, profile.LogoFileKey, profile.LogoContentType, cancellationToken);

        Adopted = await policies.GetLatestAdoptionAsync(tenantId, Code, cancellationToken);
        if (Adopted is null)
            return OwnPolicies.IdOf(Code) is null
                ? RedirectToPage("/App/Policy", new { culture = Culture, code = Code })
                : RedirectToPage("/App/Policies", new { culture = Culture });

        Version = await policies.VersionOfAsync(profile.JurisdictionCode, Code, Adopted, cancellationToken);
        if (Version is null) return NotFound();
        if (!Version.IsOwn)
        {
            var current = await policies.GetVersionAsync(profile.JurisdictionCode, Code, cancellationToken: cancellationToken);
            IsOutdated = current is not null && current.TemplateVersionId != Version.TemplateVersionId;
        }

        Document = PolicyText.Render(Version, Adopted.Values, Adopted.LegalName, Adopted.AdoptedOn, Culture);
        Signatures = (await employees.SignaturesForPolicyAsync(tenantId, Code, cancellationToken)).Employees;
        Questions = await quiz.ForTemplateAsync(profile.JurisdictionCode, Code, cancellationToken);
        Untranslated = Signatures.GroupBy(s => s.PreferredCulture)
            .Select(g => new UntranslatedAnswers(g.Key, g.Count(), PolicyValues.Untranslated(Version.Fields, Adopted.Values, g.Key)))
            .Where(u => u.Fields.Count > 0)
            .OrderBy(u => u.Culture)
            .ToList();
        HasPaidFeatures = (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;
        return null;
    }
}
