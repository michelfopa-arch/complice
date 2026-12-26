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
/// Public page an employee opens from their email: read each policy, confirm, type their name (AD-7).
/// No account: the link's token is the only key. A per-person link (roadmap #87) shows every policy the person has to
/// sign, one after another ("Policy 2 of 3", "Sign and continue"); each is its own signature with its own proof. It is
/// used up when nothing is left. A one-policy link made before #87 signs its policy as before, then offers to continue.
/// </summary>
[EnableRateLimiting("signing")]
public partial class SignModel(
    EmployeeData employees, NewHireData newHires, PolicyData policies, PolicyQuiz quiz, IFileStore files, SigningRequests signingRequests,
    Complice.Core.Email.OutboxSignal outbox, Complice.Core.Proof.SignatureProofData proof, IStringLocalizer<SharedResource> t) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Token { get; set; } = "";
    /// <summary>The policy to show (a title picked in the list) or the one signed by the form.</summary>
    [BindProperty(SupportsGet = true, Name = "p")] public int? PolicyId { get; set; }
    /// <summary>The policy just signed, named at the top of the next one.</summary>
    [BindProperty(SupportsGet = true, Name = "done")] public int? DoneId { get; set; }
    [BindProperty] public bool Confirmed { get; set; }
    [BindProperty] public string? TypedName { get; set; }
    /// <summary>NH-05: the name the person already chose to keep after "this does not look like the name on file".</summary>
    [BindProperty] public string? NameChecked { get; set; }
    /// <summary>The template code of the policy the form showed: finds the new adoption if it was adopted again meanwhile.</summary>
    [BindProperty(Name = "code")] public string? PostedCode { get; set; }
    /// <summary>The SHA-256 (hex) of the text the form showed: a signature is refused when the text changed since.</summary>
    [BindProperty] public string? ShownHash { get; set; }
    /// <summary>Quiz answers: question code to choice code.</summary>
    [BindProperty] public Dictionary<string, string> Answers { get; set; } = [];

    public SigningBundle? Link { get; private set; }
    /// <summary>The policy shown with its form; null when there is nothing to sign on this page.</summary>
    public SigningPolicy? Current { get; private set; }
    public TemplateVersion? Version { get; private set; }
    public IReadOnlyList<DocumentBlock> Document { get; private set; } = [];
    public string DocumentHash { get; private set; } = "";
    /// <summary>LR2-04: staff who signed this adopted policy, for its signature lines.</summary>
    public IReadOnlyList<SignatureLineSigner> Signers { get; private set; } = [];
    public string? LogoDataUrl { get; private set; }
    public IReadOnlyList<QuizQuestion> Questions { get; private set; } = [];
    /// <summary>Questions answered wrongly on the last try: their explanation is shown.</summary>
    public IReadOnlyList<string> WrongAnswers { get; private set; } = [];
    /// <summary>The text changed while the person was reading: the new text is shown with a notice.</summary>
    public bool TextChanged { get; private set; }
    /// <summary>NH-05: the name typed shares nothing with the name on file; the page asks once, and signing again keeps it.</summary>
    public bool NameDiffers { get; private set; }
    /// <summary>NH-01: after a refused try, the part of the form to show and focus: "quiz", "confirm" or "name".</summary>
    public string? FocusOn { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>The policies of a per-person link: signed through it, then still to sign. Empty for a one-policy link.</summary>
    public IReadOnlyList<SigningPolicy> All => Link is { IsPerPerson: true } link
        ? link.Policies.Where(p => p.SignedThroughLink || p.IsPending).ToList()
        : [];
    /// <summary>"Policy N of M" for the policy shown.</summary>
    public int Position => Link is null || Current is null ? 0 : Link.SignedThroughLink.Count + 1;
    public SigningPolicy? JustSigned => DoneId is { } done ? Link?.SignedThroughLink.FirstOrDefault(p => p.AdoptedPolicyId == done) : null;
    /// <summary>A one-policy link may lead on to a per-person link for the rest (roadmap #87).</summary>
    public bool CanContinue => Link is { IsPerPerson: false, IsPastExpiry: false, BusinessClosed: false } link && Current is null && link.Pending.Count > 0;
    /// <summary>"Ask for a new link" (slice G): an expired link of a person who still has something to sign.</summary>
    public bool CanRenew => Link is { LinkStatus: "expired", BusinessClosed: false } link && Current is null
        && (link.Pending.Count > 0 || link.TrainingsToTake.Count > 0) && !Renewed;   // roadmap #39: a training to take counts
    /// <summary>Roadmap #39: the business's own trainings to take through this link, after the policies.</summary>
    public IReadOnlyList<Complice.Core.Training.SigningTraining> TrainingsToTake =>
        Link is { IsPerPerson: true, LinkStatus: "ok", BusinessClosed: false } link ? link.TrainingsToTake : [];
    /// <summary>The page of one training of this link (SignTraining).</summary>
    public string TrainingUrl(int ownTrainingId) => $"/{Culture}/sign/{Uri.EscapeDataString(Token)}/training/{ownTrainingId}";
    /// <summary>
    /// "Download your receipt" (roadmap #93): something was signed through this link and the link is not past its
    /// date. The receipt holds only this link's own signatures.
    /// </summary>
    public bool CanDownloadReceipt => Link is { IsPastExpiry: false, BusinessClosed: false } link && link.SignedThroughLink.Count > 0;
    /// <summary>The receipt's address: tokens are case-sensitive, so never through lowercase page URLs.</summary>
    public string ReceiptUrl(string handler = "Receipt") => $"/{Culture}/sign/{Uri.EscapeDataString(Token)}?handler={handler}";

    /// <summary>A new link was asked for: the page says the same thing whatever happened.</summary>
    [BindProperty(SupportsGet = true, Name = "renewed")] public bool Renewed { get; set; }

    // Roadmap 103 (NH-A): a new hire's per-person link opens a checklist (SignPack.cs).
    /// <summary>"rights": the "Your rights" step; "home": the checklist.</summary>
    [BindProperty(SupportsGet = true, Name = "step")] public string? Step { get; set; }
    /// <summary>"Done, next step" on the rights step: on to the next step once the rights were opened.</summary>
    [BindProperty(SupportsGet = true, Name = "next")] public bool Next { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(PolicyId, cancellationToken);
        // A signing link opens only on its business's province site (ProvinceSite): the same address there.
        if (Link is not null && ProvinceSite.OtherSiteUrl(HttpContext, Link.JurisdictionCode) is { } site) return Redirect(site);
        // Quality loop round 1: the business closed its account; the page says so and offers nothing to do.
        if (Link is { BusinessClosed: true }) return Page();
        if (await PackPageAsync(cancellationToken) is { } pack) return pack;
        // NH-05: the box starts empty: the person types their own name. On a later policy of the same link it starts with
        // what this person typed on the earlier one; never with the name the owner entered.
        TypedName ??= Link?.LastTypedName;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var posted = PolicyId;
        await LoadAsync(posted, cancellationToken);
        if (Link is not { LinkStatus: "ok" } link || Current is not { } current || Version is null) return Back();
        // Roadmap 103: the steps of a new hire's checklist are done in order; their rights come first.
        if (IsPack && !RightsDone) return LocalRedirect(StepUrl("rights"));

        // The policy posted is no longer to sign: signed in another tab (move on), or adopted again: its new text is
        // shown with a notice, never signed without being read.
        if (posted is { } id && id != current.AdoptedPolicyId)
        {
            if (link.IsPerPerson && link.Policies.All(p => p.AdoptedPolicyId != id)
                && link.Pending.FirstOrDefault(p => p.TemplateCode == PostedCode) is { } replacement)
            {
                await LoadAsync(replacement.AdoptedPolicyId, cancellationToken);
                TextChanged = true;
                return Page();
            }
            return Back();
        }
        if (!string.Equals(ShownHash, DocumentHash, StringComparison.OrdinalIgnoreCase))
        {
            TextChanged = true;
            return Page();
        }

        var name = string.Join(' ', (TypedName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        WrongAnswers = PolicyQuiz.Wrong(Questions, Answers);
        if (WrongAnswers.Count > 0) ModelState.AddModelError(nameof(Answers), t[Answers.Count < Questions.Count ? "SignQuizAnswerAll" : "SignQuizTryAgain"]);
        if (!Confirmed) ModelState.AddModelError(nameof(Confirmed), t["SignConfirmRequired"]);
        if (name.Length == 0) ModelState.AddModelError(nameof(TypedName), t["SignNameRequired"]);
        // NH-01: the page comes back at the first thing to fix, in the order of the form.
        FocusOn = WrongAnswers.Count > 0 ? "quiz" : !Confirmed ? "confirm" : name.Length == 0 ? "name" : null;
        if (!ModelState.IsValid) return Page();
        // NH-05: a name with nothing in common with the name on file is asked about once; signing again keeps it.
        if (!TypedNames.Resembles(name, link.FullName) && !string.Equals(NameChecked, name, StringComparison.Ordinal))
        {
            NameDiffers = true;
            NameChecked = name;
            FocusOn = "name";
            return Page();
        }

        // The hash covers exactly the text this page showed, in this language.
        var text = TemplateRenderer.ToPlainText(Document);
        var typed = name[..Math.Min(name.Length, 200)];
        // NH-05: "kept" when the name is the one this person typed on an earlier policy of this link (the box started
        // with it); "typed" when they typed it in the empty box, or changed it.
        var nameEntry = link.LastTypedName is { } earlier && string.Equals(earlier, typed, StringComparison.Ordinal) ? "kept" : "typed";
        var result = await employees.SignAsync(link.TenantId, Token, typed, Culture, text,
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(),
            Questions.Count > 0 ? Questions.ToDictionary(q => q.QuestionCode, q => Answers[q.QuestionCode]) : null,
            current.AdoptedPolicyId, Convert.FromHexString(DocumentHash), cancellationToken,
            employerSignedIn: Auth.UserClaims.TenantId(User) == link.TenantId, nameEntry: nameEntry, documentHash: Version.Pdf?.FileHash,
            receipt: SignatureReceipt.Build(t, Culture, link.JurisdictionCode, link.LegalName, current.Title(Culture)));
        switch (result)
        {
            case SignStatus.QuizNotPassed:
                ModelState.AddModelError(nameof(Answers), t["SignQuizTryAgain"]);
                FocusOn = "quiz";
                return Page();
            case SignStatus.NameRequired:
                ModelState.AddModelError(nameof(TypedName), t["SignNameRequired"]);
                FocusOn = "name";
                return Page();
            case SignStatus.TextChanged:
                await LoadAsync(current.AdoptedPolicyId, cancellationToken);
                TextChanged = true;
                return Page();
            case SignStatus.Signed when link.IsPerPerson:
                outbox.Notify();   // roadmap #93: the receipt email queued with the signature
                await NewHireDoneEmail.NotifyAsync(HttpContext, newHires, outbox, t, link, cancellationToken);   // roadmap 103
                return Back(done: current.AdoptedPolicyId);
            case SignStatus.Signed:
                outbox.Notify();
                await NewHireDoneEmail.NotifyAsync(HttpContext, newHires, outbox, t, link, cancellationToken);
                return Back();
            default:
                return Back();
        }
    }

    /// <summary>
    /// The employee's receipt (roadmap #93): every signature made through this link, with the exact texts, and no IP
    /// address. Only while the link is valid; 404 otherwise, the same as for an unknown link.
    /// </summary>
    public async Task<IActionResult> OnGetReceiptAsync(CancellationToken cancellationToken)
    {
        if (await proof.ForLinkAsync(Token, cancellationToken) is not { Count: > 0 } signed) return NotFound();
        Link = await employees.GetSigningBundleAsync(Token, cancellationToken);   // roadmap 103: a new hire's receipt lists every step
        return ProofFiles.Pdf(this, t, signed, Complice.Core.Proof.ProofMode.Receipt, ReceiptSteps(signed));
    }

    /// <summary>The exact text of one policy signed through this link, as a .txt file whose SHA-256 is the fingerprint
    /// (for a PDF policy, roadmap item 109, the PDF itself).</summary>
    public async Task<IActionResult> OnGetReceiptTextAsync(int policy, [FromServices] OwnPolicyFiles ownFiles, CancellationToken cancellationToken)
    {
        var signed = (await proof.ForLinkAsync(Token, cancellationToken))?.FirstOrDefault(s => s.Record.AdoptedPolicyId == policy);
        return signed is null ? NotFound() : await ProofFiles.SignedFileAsync(this, ownFiles, signed, cancellationToken);
    }

    /// <summary>
    /// Roadmap item 109: the PDF of an own policy that is a file, for the viewer on this page. Only a policy this link deals
    /// with, while the link is within its date and the business is open; 404 otherwise, as for an unknown link.
    /// </summary>
    public async Task<IActionResult> OnGetPolicyFileAsync([FromServices] OwnPolicyFiles ownFiles, CancellationToken cancellationToken)
    {
        Link = await employees.GetSigningBundleAsync(Token, cancellationToken);
        if (Link is not { BusinessClosed: false, IsPastExpiry: false } link
            || link.Policies.FirstOrDefault(p => p.AdoptedPolicyId == PolicyId) is not { Pdf: { } pdf })
            return NotFound();
        return await PolicyFiles.InlineAsync(this, ownFiles, pdf, cancellationToken);
    }

    /// <summary>The address of the PDF of the policy shown (roadmap item 109): through this link, never the owner's pages.</summary>
    public string PolicyFileUrl(int adoptedPolicyId) => $"/{Culture}/sign/{Uri.EscapeDataString(Token)}?handler=PolicyFile&p={adoptedPolicyId}";

    /// <summary>
    /// NH-04: the Ontario employment standards poster, opened from the signing page. Records the first open for the
    /// owner ("opened on {date}"; never "given") and sends the person to the PDF on ontario.ca. Only the signing page
    /// links here, not the email, so a mail scanner that follows links does not record an open. Any link that
    /// exists may record it, even past its date (the person still gets the poster).
    /// </summary>
    public async Task<IActionResult> OnGetPosterAsync(string? doc, CancellationToken cancellationToken)
    {
        var url = doc == "fr" ? NewHirePackEmail.EsaPosterPdfFr : NewHirePackEmail.EsaPosterPdfEn;
        // Roadmap 103: in Québec the same address records the first open of the CNESST rights page ("Your rights").
        if (await employees.GetSigningBundleAsync(Token, cancellationToken) is { } link)
        {
            if (link.JurisdictionCode == "QC") url = NewHirePackEmail.QuebecRightsUrl;
            await newHires.PosterOpenedAsync(link.TenantId, link.EmployeeId, cancellationToken);
            await NewHireDoneEmail.NotifyAsync(HttpContext, newHires, outbox, t, link, cancellationToken);
        }
        return Redirect(url);
    }

    /// <summary>NH-03: a new hire's rights, shown first on the page: the Ontario poster PDFs (English, and French for a
    /// French reader; opened through <see cref="OnGetPosterAsync"/>) or the CNESST page (information, not a required step).</summary>
    public IReadOnlyList<(string Label, string Url)> Rights => Link is { } link && link.ShowsRights(OntarioClock.Today)
        ? link.JurisdictionCode == "QC"
            ? [(t["SignRightsCnesst"].Value, ReceiptUrl("Poster") + "&doc=cnesst")]
            : NewHirePackEmail.EsaPosters(Culture).Select(p => (t["PackEmailPosterPdf_" + p.Language].Value, ReceiptUrl("Poster") + "&doc=" + p.Language)).ToList()
        : [];

    /// <summary>After signing through a one-policy link: a per-person link for the rest, then its page (roadmap #87).</summary>
    public async Task<IActionResult> OnPostContinueAsync(CancellationToken cancellationToken)
    {
        Link = await employees.GetSigningBundleAsync(Token, cancellationToken);
        if (Link is null || !CanContinue) return Back();
        var next = Complice.Core.Auth.LoginCodes.GenerateLinkToken();
        if (!await employees.ContinueAsync(Link.TenantId, Token, next, cancellationToken)) return Back();
        return LocalRedirect($"/{Culture}/sign/{Uri.EscapeDataString(next)}");
    }

    /// <summary>
    /// "Ask for a new link" from an expired link (roadmap #87, slice G). The new link goes only to the address on file,
    /// never on screen; without an address, the owners are told. The answer is the same in every case (sent, owners
    /// told, too many asks, nothing to sign), so the page never says whether an address is on file.
    /// </summary>
    public async Task<IActionResult> OnPostRenewAsync(CancellationToken cancellationToken)
    {
        Link = await employees.GetSigningBundleAsync(Token, cancellationToken);
        // Quality loop round 1: a closed business sends no new link (building it failed with TENANT_NOT_FOUND).
        if (Link is not { LinkStatus: "expired", BusinessClosed: false } link || (link.Pending.Count == 0 && link.TrainingsToTake.Count == 0)) return Back();

        var request = (await signingRequests.BuildAsync(link.TenantId, link.JurisdictionCode, link.LegalName,
            (c, k) => SiteLinks.Signing(HttpContext, link.JurisdictionCode, c, k), cancellationToken: cancellationToken,
            onlyPeople: new HashSet<int> { link.EmployeeId }, kind: SigningEmailKind.Renew)).FirstOrDefault();
        var notes = request is null
            ? RenewOwnerNote.Build(t, link.JurisdictionCode, link.LegalName, link.FullName, SiteLinks.Origin(HttpContext, link.JurisdictionCode))
            : [];
        var outcome = await employees.RenewLinkAsync(link.TenantId, Token, request, notes, cancellationToken);
        if (outcome is RenewOutcome.Sent or RenewOutcome.OwnersTold) outbox.Notify();
        return LocalRedirect($"/{Culture}/sign/{Uri.EscapeDataString(Token)}?renewed=true");
    }

    // Not RedirectToPage: lowercase URLs would lowercase the token, and tokens are case-sensitive.
    private LocalRedirectResult Back(int? done = null) =>
        LocalRedirect($"/{Culture}/sign/{Uri.EscapeDataString(Token)}" + (done is { } id ? $"?done={id}" : ""));

    private async Task LoadAsync(int? wanted, CancellationToken cancellationToken)
    {
        Link = await employees.GetSigningBundleAsync(Token, cancellationToken);
        if (Link is null || Link.BusinessClosed) return;

        if (Link.IsPerPerson)
        {
            if (Link.LinkStatus != "ok") return;
            var pending = Link.Pending;
            // A title picked in the list, else the policy that replaced the one posted (same template), else the first.
            Current = pending.FirstOrDefault(p => p.AdoptedPolicyId == wanted) ?? pending.FirstOrDefault();
        }
        else if (Link.LinkPolicy is { IsInForce: true, SignedUtc: null } policy && Link.LinkStatus == "ok")
        {
            Current = policy;
        }
        if (Current is null) return;

        Version = Current.OwnPolicyId is { } ownPolicyId
            ? OwnPolicies.AsVersion(ownPolicyId, null, Current.TitleEn, Current.TitleFr, Current.BodyEn, Current.BodyFr, Current.AdoptedOn, Current.Pdf)
            : await policies.GetVersionAsync(Link.JurisdictionCode, Current.TemplateCode, Current.TemplateVersionId, cancellationToken);
        if (Version is null)
        {
            Current = null;
            return;
        }
        Document = PolicyText.Render(Version, Current.Values, Link.LegalName, Current.AdoptedOn, Culture);
        // Roadmap item 109: a PDF policy is signed as its file: the hash is the SHA-256 of the file recorded at upload.
        DocumentHash = Convert.ToHexString(Version.Pdf?.FileHash ?? EmployeeData.HashDocument(TemplateRenderer.ToPlainText(Document)));
        // LR2-04: who signed, for the policy's "Signature : ____ Date : ____" lines (display only, after the hash).
        if (SignatureLines.AnyIn(Document)
            && await employees.SignaturesForPolicyAsync(Link.TenantId, Current.TemplateCode, cancellationToken) is { } signed
            && signed.AdoptedPolicyId == Current.AdoptedPolicyId)
            Signers = SignatureProof.Signers(signed.Employees);
        Questions = await quiz.ForTemplateAsync(Link.JurisdictionCode, Current.TemplateCode, cancellationToken);
        LogoDataUrl = await LogoFile.DataUrlAsync(files, Link.LogoFileKey, Link.LogoContentType, cancellationToken);
    }
}
