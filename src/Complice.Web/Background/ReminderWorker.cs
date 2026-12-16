using Complice.Core.Reminders;
using Complice.Web.Localization;
using Complice.Web.Reminders;

namespace Complice.Web.Background;

/// <summary>
/// Sends the weekly reminder emails. Every half hour during the day in Toronto (8 am to 6 pm), looks at the
/// businesses due for a check (at most daily, emails at most weekly; see ops.fn_ReminderIsDue) and queues their
/// emails in the outbox. Safe with several app instances: ops.Reminder_Record lets only one handle a business.
/// Then sends the trial emails that are due (roadmap #50): each goes once, ops.TrialEmail_Record makes sure of it.
/// Last, the policy update notices (roadmap #72): one email per business when templates it adopted have a new version,
/// never twice for a version (ops.PolicyUpdateEmail_Record).
/// Then the automatic reminders to staff (roadmap #87, slice G): 3 and 7 days after a signing link was emailed, only on
/// weekdays between 9:00 and 17:00 in Toronto (StaffReminderSchedule); tenant.StaffReminder_Send never sends one twice.
/// And the subcontractor document reminders (roadmap #101): one email per business 14 days before a document expires,
/// and a final notice the day it expires,
/// never twice for a document (ops.SubcontractorReminder_Record).
/// </summary>
public sealed class ReminderWorker(
    ReminderData reminders, ReminderService service, Complice.Core.Billing.TrialEmailData trialEmails, TrialEmailService trial,
    Complice.Core.Policies.PolicyUpdateEmailData policyUpdates, PolicyUpdateEmailService policyUpdate,
    StaffReminderData staffReminders, StaffReminderService staffReminder,
    Complice.Core.Contracts.ContractData contracts, Complice.Web.Signing.ContractCompletion contractReminder,
    Complice.Core.Subcontractors.SubcontractorData subcontractors, SubcontractorReminderService subcontractorReminder,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);
    private const int FirstHour = 8;
    private const int LastHour = 17;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);  // let the app finish starting
            while (!stoppingToken.IsCancellationRequested)
            {
                if (OntarioClock.Now.Hour is >= FirstHour and <= LastHour)
                {
                    await RunOnceAsync(stoppingToken);
                }
                await Task.Delay(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<int> due;
        try
        {
            due = await reminders.ListDueAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not list the businesses due for a reminder; trying again at the next run.");
            return;
        }

        foreach (var tenantId in due)
        {
            try
            {
                var run = await service.RunAsync(tenantId, isTest: false, cancellationToken);
                logger.LogInformation("Reminder for business {TenantId}: {Outcome}, {Queued} email(s).", tenantId, run.Outcome, run.Queued);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Reminder for business {TenantId} failed; it will be tried again at the next run.", tenantId);
            }
        }

        await SendTrialEmailsAsync(cancellationToken);
        await SendPolicyUpdatesAsync(cancellationToken);
        await SendSubcontractorRemindersAsync(cancellationToken);
        if (StaffReminderSchedule.IsSendingTime(OntarioClock.Now))
        {
            await SendStaffRemindersAsync(cancellationToken);
            await SendContractRemindersAsync(cancellationToken);
        }
    }

    /// <summary>The contract reminders (roadmap #102): the same days and hours as the staff reminders.</summary>
    private async Task SendContractRemindersAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Complice.Core.Contracts.DueContractReminder> due;
        try
        {
            due = await contracts.ListDueRemindersAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not list the contract reminders due; trying again at the next run.");
            return;
        }

        foreach (var business in due.GroupBy(d => d.TenantId))
        {
            try
            {
                if (await contractReminder.RemindAsync(business.Key, business.ToList(), cancellationToken) is > 0 and var queued)
                    logger.LogInformation("Contract reminders for business {TenantId}: {Queued} email(s).", business.Key, queued);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Contract reminders for business {TenantId} failed; they will be tried again at the next run.", business.Key);
            }
        }
    }

    private async Task SendStaffRemindersAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<DueStaffReminder> due;
        try
        {
            due = await staffReminders.ListDueAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not list the staff reminders due; trying again at the next run.");
            return;
        }

        foreach (var business in due.GroupBy(d => d.TenantId))
        {
            try
            {
                if (await staffReminder.RunAsync(business.Key, business.ToList(), cancellationToken) is > 0 and var queued)
                    logger.LogInformation("Staff reminders for business {TenantId}: {Queued} email(s).", business.Key, queued);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Staff reminders for business {TenantId} failed; they will be tried again at the next run.", business.Key);
            }
        }
    }

    private async Task SendSubcontractorRemindersAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<int> due;
        try
        {
            due = await subcontractors.ListRemindersDueAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not list the businesses due for a subcontractor reminder; trying again at the next run.");
            return;
        }

        foreach (var tenantId in due)
        {
            try
            {
                if (await subcontractorReminder.RunAsync(tenantId, cancellationToken: cancellationToken) is > 0 and var queued)
                    logger.LogInformation("Subcontractor reminder for business {TenantId}: {Queued} email(s).", tenantId, queued);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Subcontractor reminder for business {TenantId} failed; it will be tried again at the next run.", tenantId);
            }
        }
    }

    private async Task SendPolicyUpdatesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<int> due;
        try
        {
            due = await policyUpdates.ListDueAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not list the businesses due for a policy update notice; trying again at the next run.");
            return;
        }

        foreach (var tenantId in due)
        {
            try
            {
                if (await policyUpdate.RunAsync(tenantId, cancellationToken: cancellationToken) is > 0 and var queued)
                    logger.LogInformation("Policy update notice for business {TenantId}: {Queued} email(s).", tenantId, queued);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Policy update notice for business {TenantId} failed; it will be tried again at the next run.", tenantId);
            }
        }
    }

    private async Task SendTrialEmailsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<int> due;
        try
        {
            due = await trialEmails.ListDueAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not list the businesses due for a trial email; trying again at the next run.");
            return;
        }

        foreach (var tenantId in due)
        {
            try
            {
                if (await trial.RunAsync(tenantId, cancellationToken: cancellationToken) is { } code)
                    logger.LogInformation("Trial email {Code} for business {TenantId} queued.", code, tenantId);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Trial email for business {TenantId} failed; it will be tried again at the next run.", tenantId);
            }
        }
    }
}
