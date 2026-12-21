using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Complice.Web.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>How many people have policies to sign, for the "Send all unsigned policies" button (roadmap #87).</summary>
public sealed record SendAllSummary(int WithEmail, int WithoutEmail)
{
    public static SendAllSummary Of(IReadOnlyList<PersonToSign> people) =>
        new(people.Count(p => p.Email is not null), people.Count(p => p.Email is null));
}

/// <summary>
/// "Signatures by person" (roadmap #87): everyone who still has policies to sign, one row per person. One click emails
/// each checked person one link for all their policies (slice D). For staff without an email address (slice F): one
/// link and QR code for all their policies, one printed sheet for all of them, and the signed sheet recorded at once.
/// </summary>
// Security review L9: a request well above the proof file limit is refused before it is read (Kestrel's default is 30 MB).
[RequestSizeLimit(2 * Complice.Core.Storage.ProofFile.MaxBytes)]
public class SignaturesModel(
    EmployeeData employees, BusinessData business, BillingData billing, OutboxSignal outbox, SigningRequests signingRequests,
    Complice.Core.Storage.IFileStore files, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "SignaturesByPersonMessage";
    /// <summary>Set when the message says nothing was sent: shown as a neutral note, not a green success (QA pre-pilot M-01).</summary>
    public const string MessageNeutralKey = "SignaturesByPersonMessageNeutral";

    /// <summary>People emailed within this many hours start unchecked, with the date shown, unless something to sign was
    /// adopted since that email (QA pre-pilot M-01): then the new email is not the same one twice.</summary>
    public const int RecentHours = 24;

    /// <summary>Without the time the page was shown, people emailed in the last this many seconds are skipped.</summary>
    public const int DoubleClickSeconds = 60;

    /// <summary>The people checked to email.</summary>
    [BindProperty] public List<int> Send { get; set; } = [];
    /// <summary>When the page with the boxes was shown (UTC ticks, whole seconds): people emailed after it are skipped,
    /// so a double click or a second tab sends nothing twice, while a box checked again on a new page is sent.</summary>
    [BindProperty] public long? ShownTicks { get; set; }
    [BindProperty] public int? EmployeeId { get; set; }
    [BindProperty] public DateOnly? SignedOn { get; set; }
    [BindProperty] public string? PaperCulture { get; set; }
    [BindProperty] public IFormFile? SignedSheet { get; set; }
    /// <summary>The policies ticked as initialled on the sheet.</summary>
    [BindProperty] public List<int> Initialled { get; set; } = [];

    /// <summary>Simplify review 2026-12-16 (change 8): "?from=dashboard", the checklist's link: the back link goes there.</summary>
    [BindProperty(SupportsGet = true)] public string? From { get; set; }
    public bool FromDashboard => From == "dashboard";

    public IReadOnlyList<PersonToSign> People { get; private set; } = [];
    /// <summary>The policies on each person's sheet, with their version and fingerprints.</summary>
    public IReadOnlyDictionary<int, SheetPolicy> SheetPolicies { get; private set; } = new Dictionary<int, SheetPolicy>();
    public bool HasPaidFeatures { get; private set; }
    /// <summary>Roadmap item 116: the sends below email nobody; the note at the top says so.</summary>
    public bool IsTestBusiness { get; private set; }
    /// <summary>The business sends automatic reminders to staff (slice G).</summary>
    public bool StaffRemindersOn { get; private set; }
    public string? Message { get; private set; }
    /// <summary>The link just made for one person, shown on this answer only (the token is never stored).</summary>
    public ShownSigningLink? ShownLink { get; private set; }
    /// <summary>The person whose sheet form had an error, so it opens again with what was entered.</summary>
    public int? SheetFormFor { get; private set; }
    public DateOnly Today => OntarioClock.Today;
    /// <summary>When this page was shown, to the tick (LR3-05: the send guard rounds it the way the database rounds link times).</summary>
    public long NowTicks { get; } = DateTime.UtcNow.Ticks;
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>Starts unchecked: emailed in the last <see cref="RecentHours"/> hours with nothing new to sign since.</summary>
    public bool IsRecent(PersonToSign person) => person.EmailedRecentlyWithNothingNew(DateTime.UtcNow, RecentHours);
    /// <summary>The message after a send or a reminder is a neutral note (nothing was sent), not a success.</summary>
    public bool MessageIsNeutral { get; private set; }

    public IEnumerable<PersonToSign> WithEmail => People.Where(p => p.Email is not null);
    public IEnumerable<PersonToSign> WithoutEmail => People.Where(p => p.Email is null);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        Message = TempData[MessageKey] as string;
        MessageIsNeutral = TempData[MessageNeutralKey] is true;
        return Page();
    }

    /// <summary>Emails each checked person one link for every policy they have to sign (roadmap #87, slice D).</summary>
    public async Task<IActionResult> OnPostSendAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        var chosen = Send.ToHashSet();
        // Who was left out and why, from the page as it was before this send (QA pre-pilot M-01).
        var notChosen = WithEmail.Where(p => !chosen.Contains(p.EmployeeId)).ToList();
        var recent = notChosen.Where(IsRecent).Select(p => p.FullName).ToList();
        var chosenNames = WithEmail.Where(p => chosen.Contains(p.EmployeeId)).Select(p => p.FullName).ToList();
        if (await EmailAsync(chosen, SigningEmailKind.Request, cancellationToken) is not { } queued) return PlanRequired();
        var outcome = SendOutcome.Of(queued, WithoutEmail.Count(), recent, chosenNames);
        TempData[MessageKey] = string.Join(" ", outcome.Sentences.Select(s => t[s.Key, s.Arguments].Value));
        if (outcome.NothingSent) TempData[MessageNeutralKey] = true;
        return RedirectToPage(new { culture = Culture, from = FromDashboard ? "dashboard" : null });
    }

    /// <summary>What "Signatures by person" says after a send that emailed someone: how many, what comes next (quality
    /// round 1), who has no address.</summary>
    public static string SentMessage(IStringLocalizer t, int queued, int noEmail) =>
        string.Join(" ", SendOutcome.Of(queued, noEmail, [], []).Sentences.Select(s => t[s.Key, s.Arguments].Value));

    /// <summary>"Remind" on one person (slice G): emails them a new link for everything they have to sign, worded as a
    /// reminder. It counts as a link the owner emailed, so the automatic reminders start again from it.</summary>
    public async Task<IActionResult> OnPostRemindAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (WithEmail.FirstOrDefault(p => p.EmployeeId == EmployeeId) is not { } person) return RedirectToPage(new { culture = Culture });
        if (await EmailAsync(new HashSet<int> { person.EmployeeId }, SigningEmailKind.Reminder, cancellationToken) is not { } queued) return PlanRequired();
        TempData[MessageKey] = queued > 0 ? t["PersonRemindSent", person.FullName].Value : t["PersonRemindSkipped", person.FullName].Value;
        if (queued == 0) TempData[MessageNeutralKey] = true;
        return RedirectToPage(null, null, new { culture = Culture }, $"person-{person.EmployeeId}");
    }

    /// <summary>
    /// The time from which a link emailed means "already sent from this page": people emailed a link stored after it are
    /// skipped. Links store their time rounded to the nearest second (DATETIME2(0)).
    /// LR3-05: the page gave the second it was shown cut to the second (S) and the guard started at S + 1 second, so a
    /// link emailed in the first moments after the page appeared could be stored as S or S + 1 and not be seen: a double
    /// click soon after the page appeared (a quick owner, the instant "Send for signature" after adding someone) emailed
    /// the person twice, the first link ended by the second. Now the page gives the exact time it was shown, rounded here
    /// the way the database rounds (R): every link emailed after the page was shown is stored at R or later and is seen,
    /// and only a link emailed less than a second before the page was shown is seen too.
    /// </summary>
    public static DateTime ShownUtc(long? shownTicks)
    {
        var shownUtc = shownTicks is { } ticks && ticks > 0 && ticks <= DateTime.MaxValue.Ticks - TimeSpan.TicksPerSecond
            ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow.AddSeconds(-DoubleClickSeconds);
        var rounded = (shownUtc.Ticks + TimeSpan.TicksPerSecond / 2) / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond;
        return new DateTime(rounded, DateTimeKind.Utc).AddSeconds(-1);   // stored after this = stored at R or later
    }

    /// <summary>Emails the chosen people one link each; null on the free plan. People emailed since the page was shown
    /// are skipped, so a double click or a second tab sends nothing twice.</summary>
    private Task<int?> EmailAsync(IReadOnlySet<int> chosen, SigningEmailKind kind, CancellationToken cancellationToken) =>
        EmailPeopleAsync(HttpContext, employees, business, outbox, signingRequests, chosen, kind, ShownTicks, cancellationToken);

    /// <summary>
    /// Emails each chosen person one link for everything they have to sign; null on the free plan. Also the staff page's
    /// "Add and send to sign" (quality round 3), for the person just added. People emailed after <paramref name="shownTicks"/>
    /// (or in the last <see cref="DoubleClickSeconds"/> seconds without it) are skipped, so a double click sends once.
    /// </summary>
    public static async Task<int?> EmailPeopleAsync(HttpContext http, EmployeeData employees, BusinessData business, OutboxSignal outbox,
        SigningRequests signingRequests, IReadOnlySet<int> chosen, SigningEmailKind kind, long? shownTicks, CancellationToken cancellationToken)
    {
        if (chosen.Count == 0) return 0;
        var tenantId = UserClaims.TenantId(http.User)!.Value;
        // A reminder is a deliberate action on one person: only a link emailed after the page was shown stops it (stored
        // after R), never one emailed just before the page appeared (browser path "Remind one person").
        var shownUtc = kind == SigningEmailKind.Reminder ? ShownUtc(shownTicks).AddSeconds(1) : ShownUtc(shownTicks);
        var profile = (await business.GetAsync(tenantId, cancellationToken))!;
        var requests = await signingRequests.BuildAsync(tenantId, profile.JurisdictionCode, profile.LegalName, (c, k) => SiteLinks.Signing(http, profile.JurisdictionCode, c, k),
            cancellationToken: cancellationToken, onlyPeople: chosen, kind: kind);
        int queued;
        try
        {
            queued = requests.Count == 0 ? 0 : await employees.RequestSignaturesAsync(
                tenantId, UserClaims.UserId(http.User), null, requests, cancellationToken, skipEmailedAfterUtc: shownUtc);
        }
        catch (PlanRequiredException)
        {
            return null;
        }
        if (queued > 0) outbox.Notify();
        // LR3-05: the second request of a double click sends nothing (the guard), and it is the answer the browser shows
        // ("Sent to 0 people", or the staff page after "Add and send"): the people chosen who were emailed since the page
        // was shown count as sent.
        if (queued == 0 && kind == SigningEmailKind.Request)
            queued = (await employees.PeopleToSignAsync(tenantId, cancellationToken))
                .Count(p => chosen.Contains(p.EmployeeId) && p.LastRequestedUtc is { } requested && DateTime.SpecifyKind(requested, DateTimeKind.Utc) > shownUtc);
        return queued;
    }

    /// <summary>Makes one person's link for all their policies and shows it with its QR code, on this answer only (slice F).</summary>
    public async Task<IActionResult> OnPostLinkAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        if (People.FirstOrDefault(p => p.EmployeeId == EmployeeId) is not { } person) return RedirectToPage(new { culture = Culture });

        var token = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        var (status, expires) = await employees.CreateSigningLinkAsync(
            UserClaims.TenantId(User)!.Value, UserClaims.UserId(User), null, person.EmployeeId, token, cancellationToken);
        if (status == SignatureActionStatus.PlanRequired) return PlanRequired();
        if (status != SignatureActionStatus.Done) return RedirectToPage(new { culture = Culture });

        var province = (await business.GetAsync(UserClaims.TenantId(User)!.Value, cancellationToken))!.JurisdictionCode;
        ShownLink = ShownSigningLink.For(person.EmployeeId, person.FullName, SiteLinks.Signing(HttpContext, province, person.PreferredCulture, token), expires!.Value);
        // The page holds a secret that signs: do not keep it in caches or history.
        Response.Headers.CacheControl = "no-store";
        return Page();
    }

    /// <summary>Records one person's signed combined sheet: one paper signature per policy initialled (slice F).</summary>
    public async Task<IActionResult> OnPostSheetAsync(CancellationToken cancellationToken)
    {
        if (await LoadAsync(cancellationToken) is { } stop) return stop;
        // Checked here first so that a free plan never leaves a file in storage.
        if (!HasPaidFeatures) return PlanRequired();
        if (People.FirstOrDefault(p => p.EmployeeId == EmployeeId) is not { } person) return RedirectToPage(new { culture = Culture });

        SheetFormFor = person.EmployeeId;
        var ticked = Initialled.Distinct().Where(id => person.Policies.Any(p => p.AdoptedPolicyId == id)).ToList();
        if (ticked.Count == 0) ModelState.AddModelError(nameof(Initialled), t["PersonSheetNoneTicked"]);
        var adoptedOn = ticked.Select(id => SheetPolicies.GetValueOrDefault(id)).OfType<SheetPolicy>()
            .Select(p => DateOnly.FromDateTime(p.Adopted.AdoptedOn)).DefaultIfEmpty(DateOnly.MinValue).Max();
        if (SignedOn is null) ModelState.AddModelError(nameof(SignedOn), t["DateRequired"]);
        else if (SignedOn > Today) ModelState.AddModelError(nameof(SignedOn), t["DateInFuture"]);
        else if (SignedOn < adoptedOn) ModelState.AddModelError(nameof(SignedOn), t["PaperSignedBeforeAdoption", adoptedOn.ToLongText()]);
        var culture = PaperCulture is "en" or "fr" ? PaperCulture : person.PreferredCulture;

        var (upload, uploadError) = await ProofUpload.CheckAsync(SignedSheet, cancellationToken);
        if (uploadError is not null) ModelState.AddModelError(nameof(SignedSheet), t[uploadError]);
        if (!ModelState.IsValid) return Page();

        var tenantId = UserClaims.TenantId(User)!.Value;
        PaperSignatureFile? scan = null;
        if (upload is not null)
        {
            var profile = await business.GetAsync(tenantId, cancellationToken);
            var (key, name, contentType) = await ProofUpload.SaveAsync(upload, files, profile!.PublicId, PolicyDocumentModel.PaperFolder, cancellationToken);
            scan = new PaperSignatureFile(key, name, contentType, upload.Sha256);
        }

        var (status, recorded) = await employees.RecordPaperSheetAsync(tenantId, UserClaims.UserId(User),
            new NewPaperSheet(person.EmployeeId, ticked, SignedOn!.Value, culture, scan), cancellationToken);
        if (status != SignatureActionStatus.Done && scan is not null)
            await files.DeleteAsync(scan.FileKey, cancellationToken);   // nothing points to it

        switch (status)
        {
            case SignatureActionStatus.Done:
                // Roadmap #93: the employee keeps a copy of what they signed.
                TempData[MessageKey] = $"{t["PersonSheetSaved", person.FullName, recorded].Value} {t["PaperGiveCopy", person.FullName].Value}";
                return RedirectToPage(new { culture = Culture });
            case SignatureActionStatus.PlanRequired:
                return PlanRequired();
            case SignatureActionStatus.InvalidDate:
                ModelState.AddModelError(nameof(SignedOn), t["PaperSignedBeforeAdoption", adoptedOn.ToLongText()]);
                return Page();
            case SignatureActionStatus.PolicyNotInForce:
                // A policy was adopted again after the sheet was printed: the sheet names another version.
                TempData[MessageKey] = t["PersonSheetPolicyChanged", person.FullName].Value;
                return RedirectToPage(null, null, new { culture = Culture }, $"person-{person.EmployeeId}");
            default:
                // Signed meanwhile (another way), or archived: the page shows where things stand now.
                TempData[MessageKey] = t["PersonSheetAlreadySigned", person.FullName].Value;
                return RedirectToPage(null, null, new { culture = Culture }, $"person-{person.EmployeeId}");
        }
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
        People = await employees.PeopleToSignAsync(tenantId, cancellationToken);
        IsTestBusiness = profile.IsTest;
        StaffRemindersOn = profile.StaffRemindersEnabled;
        HasPaidFeatures = (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;
        if (People.Count > 0)
        {
            var pending = People.SelectMany(p => p.Policies).Select(p => p.AdoptedPolicyId).ToHashSet();
            SheetPolicies = (await signingRequests.SheetPoliciesAsync(tenantId, profile.JurisdictionCode, pending, cancellationToken))
                .ToDictionary(p => p.AdoptedPolicyId);
        }
        return null;
    }
}
