using System.Globalization;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Storage;
using Complice.Web.Localization;
using Complice.Web.Signing;
using Microsoft.AspNetCore.Mvc;

namespace Complice.Web.Pages;

/// <summary>One step of a new hire's checklist (roadmap 103): their rights, or one policy to sign.</summary>
/// <param name="Kind">"rights" or "policy".</param>
/// <param name="SignedUtc">A policy: when it was signed through this link.</param>
/// <param name="DoneOn">The rights: the day they were opened (or, in Ontario, recorded as given by the owner).</param>
/// <param name="Minutes">About how long the step takes: 200 words a minute, rounded up, plus a minute for a quiz.</param>
/// <param name="OwnTrainingId">A training (roadmap #39, Kind "training"): the business's own training to take; SignedUtc is when it was done.</param>
public sealed record PackStep(string Kind, int? AdoptedPolicyId, string Title, bool IsDone, DateTime? SignedUtc, DateOnly? DoneOn, int Minutes, bool HasQuiz,
    int? OwnTrainingId = null);

/// <summary>
/// Roadmap 103, slice NH-A: a new hire's per-person link opens a checklist (docs/design/packs-2026-12-16.md, 1.2): the
/// business, a welcome, the first day, how many steps and minutes, the quiz notice, then the steps in a fixed order (their
/// rights, then each policy). A step opens only when the one before is done, except their rights, which can be opened
/// again at any time. Staff who are not new hires keep the policy-after-policy page.
/// </summary>
public partial class SignModel
{
    /// <summary>The rights step: one poster or one page to open.</summary>
    public const int RightsMinutes = 2;

    /// <summary>The page's texts (the constructor's localizer is not in scope in this part of the class).</summary>
    private Microsoft.Extensions.Localization.IStringLocalizer<SharedResource> Text =>
        HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<SharedResource>>();

    /// <summary>A new hire's per-person link that is not expired: the checklist.</summary>
    public bool IsPack => Link is { IsPerPerson: true } link && link.LinkStatus != "expired" && link.ShowsRights(OntarioClock.Today);
    public bool RightsDone => Link?.RightsDoneOn is not null;
    /// <summary>The checklist (E1), or "all done" (E5) once every step is done.</summary>
    public bool ShowHome { get; private set; }
    /// <summary>The "Your rights" step (E2).</summary>
    public bool ShowRightsStep { get; private set; }
    /// <summary>"Done, next step" was tapped before the poster or the page was opened.</summary>
    public bool RightsNotOpened { get; private set; }
    public IReadOnlyList<PackStep> Steps { get; private set; } = [];

    public bool AllDone => Steps.Count > 0 && Steps.All(s => s.IsDone);
    /// <summary>The first step not done (0-based); -1 when everything is done.</summary>
    public int NextIndex => Steps.ToList().FindIndex(s => !s.IsDone);
    /// <summary>Something was done already: "Welcome back".</summary>
    public bool IsReturning => Steps.Any(s => s.IsDone) && !AllDone;
    public int StepsLeft => Steps.Count(s => !s.IsDone);
    public int MinutesLeft => Steps.Where(s => !s.IsDone).Sum(s => s.Minutes);
    public bool QuizLeft => Steps.Any(s => !s.IsDone && s.HasQuiz);
    /// <summary>"Léa" from "Léa Tremblay".</summary>
    public string FirstName => (Link?.FullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
    /// <summary>"Step N of M" on a policy of the checklist: the rights step, then the policies signed through this link.</summary>
    public int PackPosition => 1 + (Link?.SignedThroughLink.Count ?? 0) + 1;
    public int PackTotal => 1 + All.Count + (Link?.Trainings.Count ?? 0);

    public string HomeUrl => $"/{Culture}/sign/{Uri.EscapeDataString(Token)}";
    public string StepUrl(string step) => $"{HomeUrl}?step={step}";
    public string PolicyUrl(int adoptedPolicyId) => $"{HomeUrl}?p={adoptedPolicyId}";
    /// <summary>Where "Start" or "Done, next step" leads: the first policy left, else the checklist.</summary>
    public string NextUrl => Link?.Pending.FirstOrDefault() is { } next && RightsDone ? PolicyUrl(next.AdoptedPolicyId) : HomeUrl;

    /// <summary>"Monday, December 21, 2026" / "lundi 21 décembre 2026".</summary>
    public string FirstDayText => Link?.StartedOn is { } day
        ? Culture == "fr"
            ? $"{day.ToString("dddd", CultureInfo.GetCultureInfo("fr-CA"))} {day.ToLongText("fr")}"
            : $"{day.ToString("dddd", CultureInfo.GetCultureInfo("en-CA"))}, {day.ToLongText("en")}"
        : "";

    /// <summary>
    /// The documents of the rights step, opened through <see cref="OnGetPosterAsync"/> (which records the first open):
    /// Ontario, the employment standards poster PDFs, the French one first for a French reader; Québec, the CNESST page.
    /// </summary>
    public IReadOnlyList<(string Label, string Url)> RightsDocuments => Link?.JurisdictionCode == "QC"
        ? [(Text["SignRightsCnesst"].Value, ReceiptUrl("Poster") + "&doc=cnesst")]
        : NewHirePackEmail.EsaPosters(Culture).OrderBy(p => p.Language == Culture ? 0 : 1)
            .Select(p => (Text["PackEmailPosterPdf_" + p.Language].Value, ReceiptUrl("Poster") + "&doc=" + p.Language)).ToList();

    /// <summary>
    /// The checklist pages of a new hire's link; null for any other page (a policy, or a link that is not a new hire's).
    /// Called after <see cref="LoadAsync"/>.
    /// </summary>
    private async Task<IActionResult?> PackPageAsync(CancellationToken cancellationToken)
    {
        if (!IsPack) return null;
        if (Step == "rights")
        {
            if (Next && RightsDone) return LocalRedirect(NextUrl);
            RightsNotOpened = Next;
            ShowRightsStep = true;
            Current = null;
            await LoadLogoAsync(cancellationToken);
            return Page();
        }
        // A policy picked or reached after a signature: only once the rights step is done (the order is fixed).
        if (Current is not null && (PolicyId is not null || DoneId is not null) && Step != "home")
            return RightsDone ? null : LocalRedirect(StepUrl("rights"));

        ShowHome = true;
        Current = null;
        await LoadStepsAsync(cancellationToken);
        await LoadLogoAsync(cancellationToken);
        return Page();
    }

    private async Task LoadLogoAsync(CancellationToken cancellationToken) =>
        LogoDataUrl = await LogoFile.DataUrlAsync(HttpContext.RequestServices.GetRequiredService<IFileStore>(), Link!.LogoFileKey, Link.LogoContentType, cancellationToken);

    /// <summary>The steps in their fixed order, with the minutes and the quiz of each policy still to sign.</summary>
    private async Task LoadStepsAsync(CancellationToken cancellationToken)
    {
        var link = Link!;
        var policyData = HttpContext.RequestServices.GetRequiredService<PolicyData>();
        var quizzes = HttpContext.RequestServices.GetRequiredService<PolicyQuiz>();
        var steps = new List<PackStep>
        {
            new("rights", null, Text[link.JurisdictionCode == "QC" ? "PackStepRightsEmployeeQuebec" : "PackStepRightsEmployee"].Value, RightsDone,
                null, link.RightsDoneOn is { } on ? DateOnly.FromDateTime(on) : null, RightsMinutes, false),
        };
        foreach (var policy in All)
        {
            var minutes = 0;
            var hasQuiz = false;
            if (!policy.SignedThroughLink)
            {
                var version = policy.OwnPolicyId is { } ownPolicyId
                    ? OwnPolicies.AsVersion(ownPolicyId, null, policy.TitleEn, policy.TitleFr, policy.BodyEn, policy.BodyFr, policy.AdoptedOn, policy.Pdf)
                    : await policyData.GetVersionAsync(link.JurisdictionCode, policy.TemplateCode, policy.TemplateVersionId, cancellationToken);
                hasQuiz = (await quizzes.ForTemplateAsync(link.JurisdictionCode, policy.TemplateCode, cancellationToken)).Count > 0;
                // Roadmap item 109: a PDF counts about two minutes a page.
                minutes = (policy.Pdf is { } pdf ? 2 * pdf.PageCount : version is null ? 1 : NewHirePack.ReadingMinutes(TemplateRenderer.ToPlainText(PolicyText.Render(version, policy.Values, link.LegalName, policy.AdoptedOn, Culture))))
                    + (hasQuiz ? 1 : 0);
            }
            steps.Add(new("policy", policy.AdoptedPolicyId, policy.Title(Culture), policy.SignedThroughLink, policy.SignedUtc, null, minutes, hasQuiz));
        }
        // Roadmap #39: the business's own trainings come after the policies.
        foreach (var training in link.Trainings)
        {
            steps.Add(new("training", null, Text["OwnTrainingStep", training.Title].Value, !training.IsPending, training.CompletedUtc, null,
                training.Minutes ?? 0, training.HasQuiz, training.OwnTrainingId));
        }
        Steps = steps;
    }

    /// <summary>The receipt's first page for a new hire: every step of the checklist and when it was done (NH-15).</summary>
    private IReadOnlyList<ProofFact>? ReceiptSteps(IReadOnlyList<ProofSignature> signed)
    {
        if (!IsPack || Link is not { } link) return null;
        var steps = new List<ProofFact>
        {
            new(Text[link.JurisdictionCode == "QC" ? "PackStepRightsEmployeeQuebec" : "PackStepRightsEmployee"].Value,
                link.RightsDoneOn is { } on ? Text["PackReceiptRightsOpened", on.ToLongText()].Value : Text["PackReceiptNotDone"].Value),
        };
        foreach (var policy in All)
        {
            var signature = signed.FirstOrDefault(s => s.Record.AdoptedPolicyId == policy.AdoptedPolicyId);
            steps.Add(new(policy.Title(Culture), signature is null
                ? Text["PackReceiptNotDone"].Value
                : Text["PackReceiptSigned", ProofWording.SignedText(signature.Record.SignedUtc, Culture)].Value));
        }
        return steps;
    }
}
