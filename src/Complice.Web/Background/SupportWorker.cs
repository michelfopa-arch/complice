using Complice.Core.Support;

namespace Complice.Web.Background;

/// <summary>
/// The support agent (roadmap #80): every Support:PollMinutes (15 by default) reads the new messages of the support
/// mailbox, makes their tickets, writes reply drafts in the mailbox and notes the replies sent. Off unless
/// Support:Mailbox is set, so laptops and tests never call Microsoft Graph or Azure OpenAI. With several app
/// instances, each makes the same tickets only once (ops.SupportTicket_Create is idempotent).
/// </summary>
public sealed class SupportWorker(SupportAgent agent, SupportOptions support, AiOptions ai, ILogger<SupportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!support.AgentEnabled)
        {
            logger.LogInformation("Support agent off: Support:Mailbox is not set.");
            return;
        }
        var interval = TimeSpan.FromMinutes(Math.Max(5, support.PollMinutes));
        logger.LogInformation("Support agent on for {Mailbox}, every {Minutes} minutes; AI drafts {Ai}.",
            support.Mailbox, interval.TotalMinutes, ai.Enabled ? "on" : "off (acknowledgements only)");
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);  // let the app finish starting
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var run = await agent.RunOnceAsync(stoppingToken);
                    if (run.Tickets + run.Drafts + run.Answered > 0)
                        logger.LogInformation("Support: {Tickets} new ticket(s), {Drafts} draft(s), {Answered} answered.", run.Tickets, run.Drafts, run.Answered);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Support agent run failed; trying again at the next run.");
                }
                await Task.Delay(interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
