using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Jurisdictions;
using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

public enum ReminderOutcome { Queued, NothingToSay, Disabled, NotFound, AlreadyHandled, FreePlan }

public sealed record ReminderRun(ReminderOutcome Outcome, int Queued = 0);

/// <summary>Decides what one business's reminder says, then records the check and queues the emails.</summary>
public sealed class ReminderService(
    BusinessData business, ObligationData obligations, PolicyData policies, EmployeeData employees,
    ReminderData reminders, BillingData billing, TrainingOverview training, PosterData posters, NewHireData newHires,
    Complice.Core.Complaints.ComplaintData complaints, Complice.Core.Privacy.PrivacyRequestData privacyRequests, Complice.Core.Subcontractors.SubcontractorData subcontractors, JurisdictionOptions jurisdictions, OutboxSignal outbox, IStringLocalizer<SharedResource> t)
{
    /// <param name="isTest">From the test button: sends even when reminders are off or one was sent this week.</param>
    public async Task<ReminderRun> RunAsync(int tenantId, bool isTest, CancellationToken cancellationToken)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return await NothingAsync(tenantId, isTest, ReminderOutcome.NotFound, cancellationToken);
        // No weekly email for the operator's test businesses (roadmap item 116).
        if ((!profile.RemindersEnabled || profile.IsTest) && !isTest) return await NothingAsync(tenantId, isTest, ReminderOutcome.Disabled, cancellationToken);
        if (!profile.AllEmployeesInJurisdiction) return await NothingAsync(tenantId, isTest, ReminderOutcome.NothingToSay, cancellationToken);
        // QA2-012: not on the first day, when the trial's welcome email already lists the first steps.
        if (!isTest && ReminderSchedule.IsTooNew(DateOnly.FromDateTime(OntarioClock.FromUtc(profile.CreatedUtc)), OntarioClock.Today))
        {
            return await NothingAsync(tenantId, isTest, ReminderOutcome.NothingToSay, cancellationToken);
        }
        if (!isTest && (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true)
        {
            return await NothingAsync(tenantId, isTest, ReminderOutcome.FreePlan, cancellationToken);  // reminders are a paid feature
        }

        var digest = await DigestAsync(tenantId, profile.JurisdictionCode, cancellationToken);
        if (digest.IsEmpty) return await NothingAsync(tenantId, isTest, ReminderOutcome.NothingToSay, cancellationToken);

        if (!jurisdictions.BaseUrls.TryGetValue(profile.JurisdictionCode, out var baseUrl))
        {
            throw new InvalidOperationException($"Jurisdictions:BaseUrls:{profile.JurisdictionCode} is missing: reminder links need the site address.");
        }

        // Users who turned the weekly reminder off are left out (the development test button still reaches everyone).
        var emails = (await reminders.RecipientsAsync(tenantId, cancellationToken))
            .Where(r => r.WeeklyReminders || isTest)
            // Complaint cases (roadmap #25) go to the owner only: a manager must not learn that a complaint exists. The same
            // for requests about personal information (roadmap #92).
            .Select(r => (Recipient: r, Digest: digest.ForRole(r.Role)))
            .Where(x => !x.Digest.IsEmpty)
            .Select(x =>
            {
                var (r, mine) = x;
                var language = Cultures.IsSupported(r.PreferredCulture) ? r.PreferredCulture : profile.PreferredCulture;
                var unsubscribe = $"{baseUrl.TrimEnd('/')}/{language}/email-preferences/{r.EmailPrefsToken}";
                var (subject, html, text) = ReminderEmailText.Build(t, language, profile.LegalName, profile.JurisdictionCode, mine, baseUrl, unsubscribe);
                return new ReminderEmail(r.Email, subject, html, text, unsubscribe);
            })
            .ToList();

        var result = await reminders.RecordAsync(tenantId, emails, isTest, cancellationToken: cancellationToken, jurisdictionCode: profile.JurisdictionCode);
        if (!result.Recorded) return new ReminderRun(ReminderOutcome.AlreadyHandled);
        if (result.Queued > 0) outbox.Notify();
        return new ReminderRun(ReminderOutcome.Queued, result.Queued);
    }

    private async Task<ReminderDigest> DigestAsync(int tenantId, string jurisdictionCode, CancellationToken cancellationToken)
    {
        var list = await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken);
        // Roadmap #87, slice G: grouped by person, as the owner acts ("Dana: 3 policies to sign").
        var unsigned = (await employees.PeopleToSignAsync(tenantId, cancellationToken))
            .Select(p => new UnsignedPerson(p.EmployeeId, p.FullName, p.Policies.Select(x => x.AdoptedPolicyId).ToList(), p.LastRequestedUtc, p.LastRemindedUtc))
            .ToList();
        var adopted = (await policies.ListAsync(tenantId, cancellationToken)).Where(p => p.AdoptedPolicyId is not null).ToList();
        var outdated = adopted.Where(p => p.IsOutdated)
            .Select(p => new OutdatedPolicy(p.TemplateCode, p.TitleEn, p.TitleFr, p.CurrentVersionLabel, p.AdoptedPolicyId)).ToList();
        var courses = await training.ForTenantAsync(tenantId, jurisdictionCode, OntarioClock.Today, cancellationToken);
        var posterSnapshot = await posters.ForTenantAsync(tenantId, jurisdictionCode, OntarioClock.Today, cancellationToken);
        var hires = await newHires.OpenAsync(tenantId, jurisdictionCode, list.Any(o => o.ObligationCode == "new_hire_info"), cancellationToken);
        return ReminderDigest.Build(list, unsigned, OntarioClock.Today, outdated, courses.Courses, posterSnapshot.Missing, hires)
            with
            {
                Complaints = await complaints.ListOpenAsync(tenantId, cancellationToken),
                PrivacyRequests = jurisdictionCode == "QC" ? await privacyRequests.ListOpenAsync(tenantId, cancellationToken) : [],
                // Roadmap item 108: the reviews the owner chose for their own policies.
                OwnReviews = ReminderDigest.OwnReviewsOf(await policies.ListOwnAsync(tenantId, cancellationToken), OntarioClock.Today),
                // QA pre-pilot m-06: the subcontractor documents the dashboard counts (expired or ending within 30 days).
                SubcontractorDocs = (await subcontractors.SnapshotAsync(tenantId, jurisdictionCode, OntarioClock.Today, cancellationToken)).NeedingAttention(OntarioClock.Today),
            };
    }

    /// <summary>Logs the check with no email, so the business is looked at again tomorrow, not every hour.</summary>
    private async Task<ReminderRun> NothingAsync(int tenantId, bool isTest, ReminderOutcome outcome, CancellationToken cancellationToken)
    {
        var result = await reminders.RecordAsync(tenantId, [], isTest, cancellationToken: cancellationToken);
        return new ReminderRun(result.Recorded ? outcome : ReminderOutcome.AlreadyHandled);
    }
}
