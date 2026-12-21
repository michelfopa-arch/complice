using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Complice.Web.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>Answers to translate for the <paramref name="Employees"/> employees who read the policy in <paramref name="Culture"/>.</summary>
public sealed record UntranslatedAnswers(string Culture, int Employees, IReadOnlyList<TemplateField> Fields);

/// <summary>A signing link made for one employee (QA-002), shown once to copy into a text message or scan as a QR code.</summary>
public sealed record ShownSigningLink(int EmployeeId, string FullName, string Url, string QrDataUrl, DateTime ExpiresUtc)
{
    /// <summary>The link with its QR code drawn as a PNG data address.</summary>
    public static ShownSigningLink For(int employeeId, string fullName, string url, DateTime expiresUtc) =>
        new(employeeId, fullName, url, "data:image/png;base64," + Convert.ToBase64String(Complice.Core.Posters.PosterPackDocument.QrPng(url)), expiresUtc);
}

/// <summary>The policy in force, rebuilt from its immutable template version and the saved answers. Printable.
/// Also shows who signed it and sends signing links to the others. For staff without an email address (QA-002), the
/// owner can show one person's link to copy or scan, or record a signature made on paper.</summary>
// Security review L9: a request well above the proof file limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(2 * Complice.Core.Storage.ProofFile.MaxBytes)]
public class PolicyDocumentModel(
    PolicyData policies, BusinessData business, EmployeeData employees, BillingData billing, PolicyQuiz quiz, OutboxSignal outbox,
    SigningRequests signingRequests, Complice.Core.Storage.IFileStore files, Complice.Core.Proof.SignatureProofData proof, OwnPolicyFiles ownFiles,
    ObligationData obligations, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string RequestedKey = "SignaturesRequested";
    public const string MessageKey = "SignaturesMessage";
    /// <summary>The folder of the signed sheets in the business's file store (AD-8).</summary>
    public const string PaperFolder = "paper-signatures";

    [BindProperty(SupportsGet = true)] public string Code { get; set; } = "";
    [BindProperty] public int? EmployeeId { get; set; }
    [BindProperty] public DateOnly? SignedOn { get; set; }
    [BindProperty] public string? PaperCulture { get; set; }
    [BindProperty] public IFormFile? SignedSheet { get; set; }

    public AdoptedPolicy? Adopted { get; private set; }
    public TemplateVersion? Version { get; private set; }
    public bool IsOutdated { get; private set; }
    public bool JustAdopted { get; private set; }
    /// <summary>After adopting (legal review 2026-12-19, A1): the program the Act asks for besides this policy, still to do.</summary>
    public Obligation? ProgramToDo { get; private set; }
    /// <summary>Simplify review 2026-12-16 (change 9): after a policy is adopted, the optional "How did you hear about
    /// Complice?" while the business has not answered it.</summary>
    public bool AskHeardFrom { get; private set; }
    public int? JustRequested { get; private set; }
    public string? Message { get; private set; }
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
    /// <summary>The link just made for one employee, shown on this answer only (the token is never stored).</summary>
    public ShownSigningLink? ShownLink { get; private set; }
    /// <summary>The employee whose paper signature form had an error, so it opens again.</summary>
    public int? PaperFormFor { get; private set; }
    /// <summary>Who has anything to sign, for "Send all unsigned policies" at the top (roadmap #87).</summary>
    public SendAllSummary SendAll { get; private set; } = new(0, 0);
    public DateOnly Today => OntarioClock.Today;
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>Employees a link can be sent to: not signed yet, and with an email address.</summary>
    public IEnumerable<PolicySignature> ToAsk => Signatures.Where(s => s.SignedUtc is null && s.Email is not null);

    /// <summary>The other ways to sign (a link to copy, paper) are offered: paid plan and the policy is current.</summary>
    public bool CanCollect => HasPaidFeatures && !IsOutdated;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        JustAdopted = TempData[PolicyModel.AdoptedKey] is true;
        if (JustAdopted)
        {
            var tenantId = UserClaims.TenantId(User)!.Value;
            AskHeardFrom = await business.HeardFromAsync(tenantId, cancellationToken: cancellationToken);
            ProgramToDo = PolicyPrograms.StillToDo(await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken), Version?.ObligationCode);
        }
        JustRequested = TempData[RequestedKey] as int?;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    /// <summary>Records the optional "How did you hear about Complice?" (change 9), once.</summary>
    public async Task<IActionResult> OnPostHeardFromAsync(string? heardFrom, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (Complice.Core.Tenants.HeardFrom.Clean(heardFrom) is not null)
        {
            await business.HeardFromAsync(tenantId, heardFrom, cancellationToken);
            TempData[MessageKey] = t["HeardFromThanks"].Value;
        }
        return RedirectToPage(new { culture = Culture, code = Code });
    }

    public async Task<IActionResult> OnPostRequestSignaturesAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;

        // Roadmap #87: one email and one link per person who has not signed this policy; the link covers everything
        // they have to sign, and the email lists it.
        var tenantId = UserClaims.TenantId(User)!.Value;
        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        var requests = await signingRequests.BuildAsync(tenantId, profile.JurisdictionCode, profile.LegalName, (c, k) => SiteLinks.Signing(HttpContext, profile.JurisdictionCode, c, k),
            Adopted!.AdoptedPolicyId, cancellationToken);

        int queued;
        try
        {
            queued = requests.Count == 0 ? 0 : await employees.RequestSignaturesAsync(
                tenantId, UserClaims.UserId(User), Adopted.AdoptedPolicyId, requests, cancellationToken);
        }
        catch (PlanRequiredException)
        {
            return PlanRequired();
        }
        if (queued > 0) outbox.Notify();

        TempData[RequestedKey] = queued;
        // QA 2026-12-20 (M-01): back where the confirmation is, not at the top of the page, where the same button
        // still showed and invited a second send.
        return RedirectToPage(null, null, new { culture = Culture, code = Code }, "signatures");
    }

    /// <summary>Makes one employee's signing link and shows it with its QR code, on this answer only (QA-002). The link
    /// covers every policy they have to sign (roadmap #87), this one included.</summary>
    public async Task<IActionResult> OnPostLinkAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (IsOutdated || Signatures.FirstOrDefault(s => s.EmployeeId == EmployeeId) is not { SignedUtc: null } employee)
            return RedirectToPage(new { culture = Culture, code = Code });

        var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        var (status, expires) = await employees.CreateSigningLinkAsync(
            UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), Adopted!.AdoptedPolicyId, employee.EmployeeId, token, cancellationToken);
        if (status == SignatureActionStatus.PlanRequired) return PlanRequired();
        if (status != SignatureActionStatus.Done) return RedirectToPage(new { culture = Culture, code = Code });

        var province = (await business.GetAsync(UserClaims.TenantId(User)!.Value, cancellationToken))!.JurisdictionCode;
        var url = SiteLinks.Signing(HttpContext, province, employee.PreferredCulture, token);
        ShownLink = ShownSigningLink.For(employee.EmployeeId, employee.FullName, url, expires!.Value);
        // The page holds a secret that works once: do not keep it in caches or history.
        Response.Headers.CacheControl = "no-store";
        return Page();
    }

    /// <summary>Records that an employee signed on paper, with the date and optionally the signed sheet (QA-002).</summary>
    public async Task<IActionResult> OnPostPaperAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var tenantId = UserClaims.TenantId(User)!.Value;
        // Checked here first so that a free plan never leaves a file in storage.
        if (!HasPaidFeatures) return PlanRequired();
        if (IsOutdated || Signatures.FirstOrDefault(s => s.EmployeeId == EmployeeId) is not { SignedUtc: null } employee)
            return RedirectToPage(new { culture = Culture, code = Code });

        PaperFormFor = employee.EmployeeId;
        var adoptedOn = DateOnly.FromDateTime(Adopted!.AdoptedOn);
        if (SignedOn is null) ModelState.AddModelError(nameof(SignedOn), t["DateRequired"]);
        else if (SignedOn > Today) ModelState.AddModelError(nameof(SignedOn), t["DateInFuture"]);
        else if (SignedOn < adoptedOn) ModelState.AddModelError(nameof(SignedOn), t["PaperSignedBeforeAdoption", adoptedOn.ToLongText()]);
        var culture = PaperCulture is "en" or "fr" ? PaperCulture : employee.PreferredCulture;

        var (upload, uploadError) = await ProofUpload.CheckAsync(SignedSheet, cancellationToken);
        if (uploadError is not null) ModelState.AddModelError(nameof(SignedSheet), t[uploadError]);
        if (!ModelState.IsValid) return Page();

        PaperSignatureFile? sheet = null;
        if (upload is not null)
        {
            var profile = await business.GetAsync(tenantId, cancellationToken);
            var (key, name, contentType) = await ProofUpload.SaveAsync(upload, files, profile!.PublicId, PaperFolder, cancellationToken);
            sheet = new PaperSignatureFile(key, name, contentType, upload.Sha256);
        }

        var status = await employees.RecordPaperSignatureAsync(tenantId, UserClaims.UserId(User),
            new NewPaperSignature(Adopted.AdoptedPolicyId, employee.EmployeeId, SignedOn!.Value, culture, sheet), cancellationToken);
        if (status != SignatureActionStatus.Done && sheet is not null)
            await files.DeleteAsync(sheet.FileKey, cancellationToken);   // nothing points to it

        switch (status)
        {
            case SignatureActionStatus.Done:
                // Roadmap #93: the employee keeps a copy of what they signed.
                TempData[MessageKey] = $"{t["PaperSignatureSaved", employee.FullName].Value} {t["PaperGiveCopy", employee.FullName].Value}";
                return RedirectToPage(new { culture = Culture, code = Code });
            case SignatureActionStatus.PlanRequired:
                return PlanRequired();
            case SignatureActionStatus.InvalidDate:
                ModelState.AddModelError(nameof(SignedOn), t["PaperSignedBeforeAdoption", adoptedOn.ToLongText()]);
                return Page();
            default:
                // Signed meanwhile, archived, or the policy was adopted again: the page shows where things stand now.
                return RedirectToPage(new { culture = Culture, code = Code });
        }
    }

    /// <summary>Removes a paper signature recorded by mistake; the record stays as history. <paramref name="wholeSheet"/>:
    /// every record made from the same combined sheet (roadmap #87).</summary>
    public async Task<IActionResult> OnPostRemovePaperAsync(int paperSignatureId, bool wholeSheet, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await employees.RemovePaperSignatureAsync(tenantId, UserClaims.UserId(User), paperSignatureId, cancellationToken, wholeSheet))
            TempData[MessageKey] = t["PaperSignatureRemoved"].Value;
        return RedirectToPage(new { culture = Culture, code = Code });
    }

    /// <summary>Sends the signed sheet back, only to the business that uploaded it (the procedure reads through RLS).</summary>
    public async Task<IActionResult> OnGetSheetAsync(int id, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await employees.GetPaperSignatureFileAsync(tenantId, id, cancellationToken) is not { } file) return NotFound();
        var stream = await files.OpenReadAsync(file.FileKey, cancellationToken);
        if (stream is null) return NotFound();
        return File(stream, file.ContentType, file.FileName);
    }


    /// <summary>Roadmap #93: the signature certificate of one signature of this business (?ack= electronic, ?paper= on paper).</summary>
    public async Task<IActionResult> OnGetCertificateAsync(int? ack, int? paper, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        return await ProofFiles.DownloadAsync(this, proof, files, t, tenantId, ack, paper, Complice.Core.Proof.ProofMode.Certificate, asText: false, null, cancellationToken);
    }

    /// <summary>The exact text signed, as a .txt file whose SHA-256 is the fingerprint.</summary>
    public async Task<IActionResult> OnGetSignedTextAsync(int? ack, int? paper, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        return await ProofFiles.DownloadAsync(this, proof, files, t, tenantId, ack, paper, Complice.Core.Proof.ProofMode.Certificate, asText: true, null, cancellationToken);
    }


    /// <summary>Roadmap item 109: the PDF of an own policy in force, to the business's own users only, after its fingerprint is checked.</summary>
    public async Task<IActionResult> OnGetPolicyFileAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (await policies.GetLatestAdoptionAsync(tenantId, Code, cancellationToken) is not { Pdf: { } pdf }) return NotFound();
        return await PolicyFiles.InlineAsync(this, ownFiles, pdf, cancellationToken);
    }
    private RedirectToPageResult PlanRequired()
    {
        TempData[BillingModel.MessageKey] = t["PlanRequiredSignatures"].Value;
        return RedirectToPage("/App/Billing", new { culture = Culture });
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
        SendAll = SendAllSummary.Of(await employees.PeopleToSignAsync(tenantId, cancellationToken));
        return null;
    }
}
