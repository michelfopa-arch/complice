using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// One employee: change their details, see their training, and get them started: the new-hire pack
/// (employment standards poster and the policies to sign, in one email) and the steps due after hiring.
/// </summary>
public class EmployeeModel(
    EmployeeData employees, BusinessData business, TrainingData training, NewHireData newHires, PolicyData policies,
    ObligationData obligations, OutboxSignal outbox, SignatureProofData proof, Complice.Core.Storage.IFileStore files,
    IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "EmployeeMessage";

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public string? FullName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? JobTitle { get; set; }
    [BindProperty] public string? Language { get; set; } = "en";
    [BindProperty] public DateOnly? StartedOn { get; set; }

    public Employee? Current { get; private set; }
    public IReadOnlyList<TrainingRecord> Training { get; private set; } = [];
    public IReadOnlyDictionary<string, string> CourseTitles { get; private set; } = new Dictionary<string, string>();
    /// <summary>Null when the employee has no start date.</summary>
    public NewHireStatus? NewHire { get; private set; }
    /// <summary>Roadmap 103 (NH-08): the new hire's pack, "2 of 4 done"; null when not a new hire.</summary>
    public NewHirePack? Pack { get; private set; }
    /// <summary>Started more than NewHireData.NewHireWindowDays before being added: already on staff, no new-hire section.</summary>
    public bool ExistingStaff { get; private set; }
    /// <summary>Policies in force the employee has not signed: the pack asks them to sign these.</summary>
    public IReadOnlyList<PolicySummary> ToSign { get; private set; } = [];
    /// <summary>Every policy in force that applies to the person, with where they stand on it (QT-02).</summary>
    public IReadOnlyList<(PolicySummary Policy, PolicySignature Signature)> Policies { get; private set; } = [];
    public string? Message { get; private set; }
    /// <summary>The link just made for this person (roadmap #87), shown on this answer only: the token is never stored.</summary>
    public ShownSigningLink? ShownLink { get; private set; }
    /// <summary>The business's province: the pack and the new-hire steps follow it, not the address the owner is on.</summary>
    public string Jurisdiction { get; private set; } = "ON";
    public bool IsQuebec => Jurisdiction == "QC";
    public DateOnly Today => OntarioClock.Today;
    /// <summary>NH-02: "Email the pack again" was tapped within 24 hours of the last pack: the page asks first.</summary>
    [BindProperty(SupportsGet = true)] public bool ConfirmResend { get; set; }
    /// <summary>When the last pack was emailed, if within the last 24 hours (NH-02).</summary>
    public DateTime? RecentPackUtc => NewHire?.Employee.PackSentUtc is { } sent && DateTime.SpecifyKind(sent, DateTimeKind.Utc) > DateTime.UtcNow.AddHours(-24)
        ? DateTime.SpecifyKind(sent, DateTimeKind.Utc) : null;
    /// <summary>The date a step's box starts with: today, except the Québec health and safety information before the
    /// first day (NH-18: it is given "by the first day, before they start working"; one tap must not record it earlier).</summary>
    public string DefaultDoneOn(string step) =>
        step == NewHireSteps.SafetyInfo && NewHire is { } hire && Today < DateOnly.FromDateTime(hire.Employee.StartedOn) ? "" : Today.ToString("yyyy-MM-dd");
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();

        (FullName, Email, JobTitle, Language) = (Current!.FullName, Current.Email, Current.JobTitle, Current.PreferredCulture);
        StartedOn = Current.StartedOn is { } started ? DateOnly.FromDateTime(started) : null;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var saved = await EmployeeForm.SaveAsync(this, employees, t, tenantId, Id, FullName, Email, JobTitle, Language, StartedOn, cancellationToken);
        if (saved is null)
        {
            if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();
            return Page();
        }
        return RedirectToPage("/App/Employees", new { culture = Culture });
    }

    /// <summary>Emails the pack: the employment standards poster (Ontario) or workers' rights (Québec), and one signing
    /// link for every policy not signed yet (roadmap #87).</summary>
    public async Task<IActionResult> OnPostSendPackAsync(bool confirmed, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken) || Current!.IsArchived) return NotFound();
        if (Current.Email is null) return Back("NewHireNoEmail");
        // NH-02: a pack emailed in the last 24 hours is not sent again without asking (a double tap, or "to make sure"):
        // the new email ends the first one's link.
        if (!confirmed && RecentPackUtc is not null)
            return RedirectToPage(null, null, new { culture = Culture, id = Id, confirmResend = true }, "new-hire");

        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        var language = Current.PreferredCulture;
        var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        var (subject, html, text) = NewHirePackEmail.Build(t, language, profile.JurisdictionCode, profile.LegalName, Current.FullName,
            ToSign.Select(p => p.Title(language)).ToList(), SiteLinks.Signing(HttpContext, profile.JurisdictionCode, language, token),
            Current.StartedOn is { } started ? DateOnly.FromDateTime(started) : null);

        var (status, _) = await newHires.SendPackAsync(tenantId, UserClaims.UserId(User), Id, subject, html, text, token, cancellationToken);
        switch (status)
        {
            case SendPackStatus.Sent:
                outbox.Notify();
                TempData[MessageKey] = t[IsQuebec ? "NewHirePackSentQuebec" : "NewHirePackSent", Current.Email].Value;
                return RedirectToPage(new { culture = Culture, id = Id });
            case SendPackStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredNewHire"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            default:
                return Back("NewHireNoEmail");
        }
    }

    /// <summary>Makes this person's link for every policy they have to sign and shows it with its QR code, on this answer
    /// only (roadmap #87, slice F: staff without an email address).</summary>
    public async Task<IActionResult> OnPostLinkAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken) || Current!.IsArchived) return NotFound();

        var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        var (status, expires) = await employees.CreateSigningLinkAsync(tenantId, UserClaims.UserId(User), null, Id, token, cancellationToken);
        if (status == SignatureActionStatus.PlanRequired)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredSignatures"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }
        if (status != SignatureActionStatus.Done) return RedirectToPage(new { culture = Culture, id = Id });

        (FullName, Email, JobTitle, Language) = (Current.FullName, Current.Email, Current.JobTitle, Current.PreferredCulture);
        StartedOn = Current.StartedOn is { } started ? DateOnly.FromDateTime(started) : null;
        var province = (await business.GetAsync(tenantId, cancellationToken))!.JurisdictionCode;
        ShownLink = ShownSigningLink.For(Id, Current.FullName,
            SiteLinks.Signing(HttpContext, province, Current.PreferredCulture, token), expires!.Value);
        // The page holds a secret that signs: do not keep it in caches or history.
        Response.Headers.CacheControl = "no-store";
        return Page();
    }

    /// <summary>Roadmap #93: the signature certificate of one of this person's signatures (?ack= electronic, ?paper= on paper).</summary>
    public Task<IActionResult> OnGetCertificateAsync(int? ack, int? paper, CancellationToken cancellationToken) =>
        ProofAsync(ack, paper, ProofMode.Certificate, asText: false, cancellationToken);

    /// <summary>The exact text signed, as a .txt file whose SHA-256 is the fingerprint.</summary>
    public Task<IActionResult> OnGetSignedTextAsync(int? ack, int? paper, CancellationToken cancellationToken) =>
        ProofAsync(ack, paper, ProofMode.Certificate, asText: true, cancellationToken);

    /// <summary>The person's own receipt (no IP address), to print or show on screen for staff without email.</summary>
    public Task<IActionResult> OnGetReceiptAsync(int? ack, int? paper, CancellationToken cancellationToken) =>
        ProofAsync(ack, paper, ProofMode.Receipt, asText: false, cancellationToken);

    private async Task<IActionResult> ProofAsync(int? ack, int? paper, ProofMode mode, bool asText, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        return await ProofFiles.DownloadAsync(this, proof, files, t, tenantId, ack, paper, mode, asText, Id, cancellationToken);
    }

    /// <summary>Records a step done by hand, such as the poster given on paper.</summary>
    public async Task<IActionResult> OnPostStepAsync(string step, DateOnly? doneOn, string? method, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!NewHireSteps.IsRecordable(step)) return NotFound();
        // NH-04: the poster is recorded with how it was given (printed, email, link).
        if (step == NewHireSteps.EsaPoster && !NewHireSteps.PosterMethods.Contains(method)) return Back("NewHirePosterHowRequired");
        if (doneOn is null || doneOn > Today) return Back("NewHireStepDateInvalid");
        return await newHires.RecordStepAsync(tenantId, UserClaims.UserId(User), Id, step, doneOn.Value, cancellationToken,
                step == NewHireSteps.EsaPoster ? method : null)
            ? Back("NewHireStepSaved")
            : Back("NewHireStepDateInvalid");
    }

    private IActionResult Back(string messageKey)
    {
        TempData[MessageKey] = t[messageKey].Value;
        return RedirectToPage(new { culture = Culture, id = Id });
    }

    private async Task<bool> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        Current = (await employees.ListAsync(tenantId, includeArchived: true, cancellationToken)).FirstOrDefault(e => e.EmployeeId == Id);
        if (Current is null || await business.GetAsync(tenantId, cancellationToken) is not { } profile) return false;
        Jurisdiction = profile.JurisdictionCode;

        Training = await training.RecordsAsync(tenantId, Id, cancellationToken);
        if (Training.Count > 0)
            CourseTitles = (await training.CoursesAsync(profile.JurisdictionCode, cancellationToken)).ToDictionary(c => c.TrainingCode, c => c.Title(Culture));

        if (Current.IsArchived) return true;
        // QA-003: staff who were already working when added have no new-hire steps.
        var withStart = (await newHires.ListAsync(tenantId, Id, cancellationToken)).FirstOrDefault();
        // QT-04: added as "already working here" without a first day is existing staff too.
        if ((withStart is not null && !NewHireData.IsNewHire(withStart)) || (withStart is null && Current.AddedAsNewHire == false))
        {
            ExistingStaff = true;
        }
        else if (withStart is { } hire)
        {
            var jobInfoApplies = (await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken))
                .Any(o => o.ObligationCode == "new_hire_info");
            NewHire = NewHireData.Tasks(hire, profile.JurisdictionCode, jobInfoApplies);
        }

        var rows = new List<(PolicySummary, PolicySignature)>();
        foreach (var policy in await policies.InForceAsync(tenantId, cancellationToken))
        {
            var signatures = (await employees.SignaturesForPolicyAsync(tenantId, policy.TemplateCode, cancellationToken)).Employees;
            if (signatures.FirstOrDefault(s => s.EmployeeId == Id) is { } signature) rows.Add((policy, signature));
        }
        Policies = rows;
        ToSign = rows.Where(r => r.Item2.SignedUtc is null).Select(r => r.Item1).ToList();
        if (NewHire is { } status) Pack = NewHirePack.For(status.Employee, Jurisdiction, rows.Count - ToSign.Count, rows.Count);
        return true;
    }
}
