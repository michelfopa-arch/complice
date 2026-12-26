using Complice.Core.Billing;
using Complice.Core.Binder;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Posters;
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

/// <summary>The proof binder: obligations, policies in force and their signatures, in one PDF in the page's language.</summary>
public class BinderModel(
    BusinessData business, ObligationData obligations, PolicyData policies, EmployeeData employees, BillingData billing, TrainingOverview training, PosterData posters,
    Complice.Core.Subcontractors.SubcontractorData subcontractors, Complice.Core.Storage.IFileStore files, IStringLocalizer<SharedResource> t,
    Complice.Core.Contracts.ContractData contracts) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>An obligation's note as printed or shown: an adoption's "Complice template v2026.3" reads "Template
    /// version 2026.3" in the page's language, and an own policy's notes are in the page's language too
    /// (<see cref="AdoptionNote"/>); the owner's own notes are unchanged.</summary>
    public static string? NoteText(IStringLocalizer t, string? note) =>
        AdoptionNote.TemplateVersion(note) is { } version ? t["TemplateVersionLabel", version].Value
        : AdoptionNote.OwnPolicyTitle(note) is { } title ? t["OwnPolicyNote", title].Value
        : AdoptionNote.RemovedOwnPolicyTitle(note) is { } removed ? t["OwnPolicyRemovedNote", removed].Value
        : note;

    /// <summary>Legal review 2026-12-17 (m-03): the binder's note on where a template's text comes from, outside the
    /// policy text; null for a business's own policy.</summary>
    public static string? SourceNote(IStringLocalizer t, string jurisdiction, TemplateVersion version, string culture) =>
        version.IsOwn || TemplateProvenance.For(jurisdiction, version.TemplateCode) is not { } provenance ? null
        : provenance.HasModel ? t["BinderProvenanceModel", provenance.Listed(culture)].Value
        : provenance.Sources.Count > 0 ? t["BinderProvenanceSources", provenance.Listed(culture)].Value
        : null;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();
        if (!profile.AllEmployeesInJurisdiction) return RedirectToPage("/App/Index", new { culture = Culture });
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true)
        {
            TempData[BillingModel.MessageKey] = t["PlanRequiredBinder"].Value;
            return RedirectToPage("/App/Billing", new { culture = Culture });
        }

        var culture = Culture;
        var today = OntarioClock.Today;

        var rows = new List<BinderObligationRow>();
        foreach (var obligation in await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken))
        {
            string? note = null;
            if (obligation.Status != ObligationStatus.Missing)
            {
                var latest = (await obligations.HistoryAsync(tenantId, obligation.ObligationCode, cancellationToken)).FirstOrDefault();
                note = latest is { IsDone: true } ? NoteText(t, latest.Note) : null;
            }
            rows.Add(new BinderObligationRow(
                obligation.Title(culture),
                t["Category_" + obligation.Category],
                obligation.Status,
                t["Status_" + obligation.Status],
                obligation.CompletedOn?.ToLongText(),
                obligation.NextReviewOn?.ToLongText(),
                note));
        }

        var inForce = new List<BinderPolicy>();
        foreach (var summary in await policies.InForceAsync(tenantId, cancellationToken))
        {
            var adopted = await policies.GetLatestAdoptionAsync(tenantId, summary.TemplateCode, cancellationToken);
            if (adopted is null) continue;
            var version = await policies.VersionOfAsync(profile.JurisdictionCode, summary.TemplateCode, adopted, cancellationToken);
            if (version is null) continue;

            // The same proof as on the screens (QT-02, QT-06). A signature on paper (QA-002) is never printed as an
            // electronic one: it says who recorded it and when.
            var signed = (await employees.SignaturesForPolicyAsync(tenantId, summary.TemplateCode, cancellationToken)).Employees;
            var signatures = signed
                .Select(s => SignatureProof.Text(t, s) is { } proof
                    ? new BinderSignatureRow(s.FullName, true, proof)
                    : new BinderSignatureRow(s.FullName, false, t["NotSigned"]))
                .ToList();

            inForce.Add(new BinderPolicy(
                version.Title(culture),
                PolicyText.AdoptedByLine(t, version, adopted),
                // LR2-04: a "Signature : ____ Date : ____" pair prints the date of the named person's signature, else its lines.
                Complice.Core.Policies.SignatureLines.ForPrint(
                    PolicyText.Render(version, adopted.Values, adopted.LegalName, adopted.AdoptedOn, culture),
                    SignatureProof.Signers(signed), signer => SignatureProof.LineText(t, signer, culture)),
                signatures,
                SourceNote(t, profile.JurisdictionCode, version, culture)));
        }

        var trainingSections = (await training.ForTenantAsync(tenantId, profile.JurisdictionCode, today, cancellationToken)).Courses
            .Select(c => new BinderTraining(c.Course.Title(culture), c.Rows
                .Select(r => new BinderTrainingRow(
                    r.FullName,
                    r.State is TrainingState.Valid or TrainingState.ExpiringSoon,
                    t["TrainingState_" + r.State],
                    r.Latest?.CompletedOn.ToLongText(),
                    r.Latest?.ExpiresOn?.ToLongText(),
                    // Roadmap #39: a business's own training taken through the person's link says so (the full proof is T3).
                    r.Latest is { ThroughLink: true } ? t["OwnTrainingBinderThroughLink"].Value : r.Latest?.Provider))
                .ToList()))
            .ToList();

        var posterRows = (await posters.ForTenantAsync(tenantId, profile.JurisdictionCode, today, cancellationToken)).Rows
            .Select(r => new BinderPosterRow(
                r.Poster.Title(culture),
                r.IsPosted,
                t[r.IsPosted ? "BinderPosterUp" : r.Latest is null ? "PosterNotRecorded" : "PosterTakenDown"],
                r.IsPosted ? r.Latest!.PostedOn!.Value.ToLongText() : null,
                r.IsPosted ? r.Latest!.Location : null))
            .ToList();

        // Roadmap #101: each subcontractor still listed, each kind of its province: the latest document with its state,
        // then the earlier ones as history; a kind with no document says so.
        var subcontractorSections = (await subcontractors.SnapshotAsync(tenantId, profile.JurisdictionCode, today, cancellationToken)).Rows
            .Select(r => new BinderSubcontractor(r.Subcontractor.Name, r.Kinds.SelectMany(k =>
            {
                var name = Complice.Web.Reminders.SubcontractorReminderText.DocName(t, k.Kind.Code, k.Label);
                var state = k.State == Complice.Core.Subcontractors.SubcontractorDocState.Valid && k.Latest?.ExpiresOn is null ? "SubState_OnFile" : "SubState_" + k.State;
                var latest = new BinderSubcontractorRow(name,
                    k.State is Complice.Core.Subcontractors.SubcontractorDocState.Valid or Complice.Core.Subcontractors.SubcontractorDocState.ExpiringSoon,
                    t[state], k.Latest?.ObtainedOn.ToLongText(), k.Latest?.ExpiresOn?.ToLongText());
                return k.Documents.Skip(1).Select(d => new BinderSubcontractorRow(name, true, t["SubState_Earlier"], d.ObtainedOn.ToLongText(), d.ExpiresOn?.ToLongText(), IsEarlier: true))
                    .Prepend(latest);
            }).ToList()))
            .ToList();

        var labels = new BinderLabels
        {
            Title = t["BinderTitle"],
            PreparedOn = t["BinderPreparedOn", today.ToLongText()],
            Intro = t["BinderIntro", profile.LegalName],
            Disclaimer = t["BinderDisclaimer"],
            Obligations = t["BinderObligations"],
            ColObligation = t["BinderColObligation"],
            ColStatus = t["BinderColStatus"],
            ColCompleted = t["BinderColCompleted"],
            ColNextReview = t["BinderColNextReview"],
            ColNote = t["BinderColNote"],
            Policies = t["BinderPolicies"],
            NoPolicies = t["BinderNoPolicies"],
            Signatures = t["SignaturesTitle"],
            ColEmployee = t["BinderColEmployee"],
            ColSigned = t["BinderColSigned"],
            NoEmployees = t["BinderNoEmployees"],
            Page = t["BinderPage"],
            Of = t["BinderOf"],
            Training = t["BinderTraining"],
            ColExpires = t["TrainingExpiresLabel"],
            ColProvider = t["TrainingProviderLabel"],
            NoTrainingRows = t["TrainingNobodyYet"],
            Posters = t["PostersTitle"],
            ColPoster = t["PosterLabel"],
            ColPostedOn = t["PosterPostedOnLabel"],
            ColLocation = t["PosterLocationColumn"],
            Contracts = t["BinderContracts"],
            ContractsNote = t["BinderContractsNote"],
            ColPerson = t["BinderColEmployee"],
            ColEmployer = t["BinderColCountersigned"],
            Subcontractors = t["SubTitle"],
            SubcontractorsIntro = t["BinderSubIntro"],
            ColDocument = t["BinderColDocument"],
            ColObtained = t["SubObtainedLabel"],
        };
        // Roadmap #102: who signed which contract, with each original's fingerprint (never the contracts' content).
        var contractSections = Complice.Core.Contracts.ContractBinder.Sections(
            await contracts.CopiesAsync(tenantId, cancellationToken: cancellationToken), SignatureProof.Words(t), culture);

        var pdf = BinderDocument.Generate(new BinderContent(profile.LegalName, profile.JurisdictionName(culture), labels, rows, inForce, trainingSections, posterRows,
            await Complice.Core.Storage.LogoFile.BytesAsync(files, profile.LogoFileKey, cancellationToken), subcontractorSections, contractSections));

        // Opens in the browser's PDF viewer; saving keeps a dated file name.
        Response.Headers.ContentDisposition = $"inline; filename=\"{BinderFileName(culture, today)}\"";
        Response.Headers.CacheControl = "no-store";
        return File(pdf, "application/pdf");
    }

    /// <summary>QA pre-pilot PP-09: the file name in the binder's language, as the certificates are ("certificat-…").</summary>
    public static string BinderFileName(string culture, DateOnly today) =>
        $"{(culture == "fr" ? "cahier-de-preuves" : "binder")}-{today:yyyy-MM-dd}.pdf";
}
