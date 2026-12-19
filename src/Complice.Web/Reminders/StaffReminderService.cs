using Complice.Core.Billing;
using Complice.Core.Email;
using Complice.Core.Jurisdictions;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Complice.Web.Signing;

namespace Complice.Web.Reminders;

/// <summary>
/// Automatic reminders to staff (roadmap #87, slice G): 3 and 7 days after Complice emailed a person a signing link,
/// if they still have something to sign. Each reminder is the "read and sign" email in the person's language with a
/// new link on the business's own province site. Sent on Complice's behalf for the business, which can turn them off.
/// </summary>
public sealed class StaffReminderService(
    StaffReminderData data, BusinessData business, BillingData billing, SigningRequests requests, JurisdictionOptions jurisdictions,
    OutboxSignal outbox)
{
    /// <summary>Queues the reminders of one business that are due. Returns how many were queued.</summary>
    public async Task<int> RunAsync(int tenantId, IReadOnlyList<DueStaffReminder> due, CancellationToken cancellationToken = default)
    {
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is not { StaffRemindersEnabled: true, IsTest: false }) return 0;  // nothing goes to a test business's invented staff (roadmap item 116)
        if ((await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures != true) return 0;  // a paid feature

        var byEmployee = due.Where(d => d.TenantId == tenantId).GroupBy(d => d.EmployeeId).ToDictionary(g => g.Key, g => g.First());
        if (byEmployee.Count == 0) return 0;
        var emails = await requests.BuildAsync(tenantId, profile.JurisdictionCode, profile.LegalName,
            (culture, token) => SiteLinks.Signing(jurisdictions, profile.JurisdictionCode, culture, token),
            cancellationToken: cancellationToken, onlyPeople: byEmployee.Keys.ToHashSet(), kind: SigningEmailKind.Reminder);
        if (emails.Count == 0) return 0;

        var queued = await data.SendAsync(tenantId, emails.Select(e =>
        {
            var reminder = byEmployee[e.EmployeeId];
            return new StaffReminder(reminder.SigningTokenId, reminder.ReminderNumber, e.Token, e.Subject, e.HtmlBody, e.TextBody);
        }), cancellationToken);
        if (queued > 0) outbox.Notify();
        return queued;
    }
}
