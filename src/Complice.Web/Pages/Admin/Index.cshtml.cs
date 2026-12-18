using System.Security.Claims;
using Complice.Core.Admin;
using Complice.Core.Email;
using Complice.Core.Monitoring;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Admin;

/// <summary>
/// The admin page for the people who run Complice (roadmap #17): counts, businesses and their plans, support tickets (roadmap #80), contact messages, pilot applications (roadmap #58),
/// suggested questions, failed emails, usage counts and logged errors (roadmap #19). Anyone who is not on Operator:Emails gets "not found", so the page does not
/// reveal that it exists. Signing in is required by the /Admin folder convention.
/// </summary>
public class IndexModel(AdminData admin, Complice.Core.Support.PilotData pilot, Complice.Core.Support.SupportTicketData support,
    Complice.Core.Support.SupportOptions supportOptions, Complice.Core.Support.AiOptions aiOptions, MonitoringData monitoring, OperatorOptions operators,
    Complice.Core.Auth.SignInProviders providers, OutboxSignal outbox, TestBusinessData tests, Complice.Web.Admin.TestBusinessBuilder testBuilder, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "AdminMessage";

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    /// <summary>Support tickets filter (roadmap #80): a status and a category, or all.</summary>
    [BindProperty(SupportsGet = true)] public string? TicketStatus { get; set; }
    [BindProperty(SupportsGet = true)] public string? TicketCategory { get; set; }

    public IReadOnlyList<Complice.Core.Support.AdminSupportTicket> SupportTickets { get; private set; } = [];
    public bool SupportAgentOn => supportOptions.AgentEnabled;
    public bool SupportAiOn => aiOptions.Enabled;

    public AdminOverview? Overview { get; private set; }
    public IReadOnlyList<AdminBusiness> Businesses { get; private set; } = [];
    public IReadOnlyList<AdminMessage> Messages { get; private set; } = [];
    public IReadOnlyList<AdminSuggestion> Suggestions { get; private set; } = [];
    public IReadOnlyList<Complice.Core.Support.AdminPilotApplication> PilotApplications { get; private set; } = [];
    public IReadOnlyList<AdminFailedEmail> FailedEmails { get; private set; } = [];
    public IReadOnlyList<UsageRow> Usage { get; private set; } = [];
    public IReadOnlyList<AppErrorRow> Errors { get; private set; } = [];
    public IReadOnlyList<AdminActivity> Activity { get; private set; } = [];
    public AdminFunnel Funnel { get; private set; } = new([], []);
    /// <summary>This site's province's test business (roadmap item 116); null when the province has none to offer.</summary>
    public TestBusiness? Test { get; private set; }
    public string? TestOwner => TestBusinesses.OwnerEmail(RequestJurisdiction.Get(HttpContext));
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    /// <summary>
    /// Anyone but an operator email gets "not found". An operator email signed in another way than Operator:SignInMethod
    /// (Microsoft by default) is sent to sign in with that provider first, then comes back here.
    /// </summary>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (!operators.IsOperator(email)) { context.Result = NotFound(); return; }
        if (operators.MayOpenAdmin(email, UserClaims.Method(User), providers.IsEnabled)) return;
        context.Result = HttpMethods.IsGet(Request.Method) && operators.RequiredMethod(providers.IsEnabled) is { } required
            ? Challenge(ExternalSignIn.ChallengeProperties(HttpContext, $"{Request.PathBase}{Request.Path}"), required)
            : NotFound();
    }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Message = TempData[MessageKey] as string;
        Overview = await admin.OverviewAsync(cancellationToken);
        Businesses = await admin.BusinessesAsync(Search, cancellationToken: cancellationToken);
        SupportTickets = await support.AdminListAsync(TicketStatus, TicketCategory, cancellationToken: cancellationToken);
        Messages = await admin.MessagesAsync(cancellationToken: cancellationToken);
        Suggestions = await admin.SuggestionsAsync(cancellationToken: cancellationToken);
        PilotApplications = await pilot.ListAsync(cancellationToken: cancellationToken);
        FailedEmails = await admin.FailedEmailsAsync(cancellationToken: cancellationToken);
        Activity = await admin.ActivityAsync(cancellationToken: cancellationToken);
        Funnel = await admin.FunnelAsync(cancellationToken: cancellationToken);
        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        if (Complice.Web.Admin.TestBusinessBuilder.IsOffered(jurisdiction)) Test = await tests.GetAsync(jurisdiction, cancellationToken);
        Usage = await monitoring.UsageAsync(cancellationToken);
        // A reference code from the error page (roadmap #43) in the search box shows only that error.
        Errors = await monitoring.ErrorsAsync(cancellationToken: cancellationToken, reference: Complice.Core.Monitoring.ErrorReference.Normalize(Search));
    }

    public async Task<IActionResult> OnPostRetryAsync(int id, CancellationToken cancellationToken)
    {
        var retried = await admin.RetryEmailAsync(id, cancellationToken);
        if (retried) outbox.Notify();
        return Back(retried ? "AdminRetried" : "AdminNothingChanged", "emails");
    }

    public async Task<IActionResult> OnPostMessageAsync(int id, string status, CancellationToken cancellationToken)
    {
        if (!AdminData.MessageStatuses.Contains(status)) return BadRequest();
        return Back(await admin.SetMessageStatusAsync(id, status, cancellationToken) ? "AdminSaved" : "AdminNothingChanged", "messages");
    }

    /// <summary>Marks a support ticket answered or closed, or opens it again (roadmap #80).</summary>
    public async Task<IActionResult> OnPostTicketAsync(int id, string status, CancellationToken cancellationToken)
    {
        if (!Complice.Core.Support.SupportStatuses.Settable.Contains(status)) return BadRequest();
        return Back(await support.SetStatusAsync(id, status, cancellationToken) ? "AdminSaved" : "AdminNothingChanged", "support");
    }

    public async Task<IActionResult> OnPostSuggestionAsync(int id, string status, string? publishedPath, CancellationToken cancellationToken)
    {
        if (!AdminData.SuggestionStatuses.Contains(status)) return BadRequest();
        return Back(await admin.SetSuggestionStatusAsync(id, status, publishedPath, cancellationToken) ? "AdminSaved" : "AdminNothingChanged", "suggestions");
    }

    /// <summary>Extends a business's trial (roadmap #56), recorded in the activity under the operator's sign-in email.</summary>
    public async Task<IActionResult> OnPostExtendTrialAsync(int id, int days, CancellationToken cancellationToken)
    {
        var result = await admin.ExtendTrialAsync(id, days, User.FindFirstValue(ClaimTypes.Email) ?? "", cancellationToken);
        return Back(result.Status switch
        {
            ExtendTrialStatus.Extended => "AdminTrialExtended",
            ExtendTrialStatus.BadDays => "AdminTrialBadDays",
            ExtendTrialStatus.AlreadyPaid => "AdminTrialAlreadyPaid",
            _ => "AdminNothingChanged",
        }, "businesses");
    }

    public async Task<IActionResult> OnPostResolveErrorAsync(int id, CancellationToken cancellationToken) =>
        Back(await monitoring.ResolveErrorAsync(id, cancellationToken) ? "AdminSaved" : "AdminNothingChanged", "errors");

    /// <summary>
    /// Creates this site's province's test business, or deletes it and makes it again (roadmap item 116). Never another
    /// province's, never an ordinary business: the caller only says which one the page showed.
    /// </summary>
    /// <param name="shown">The test business on the page when the form was sent; none when there was none.</param>
    /// <param name="confirm">The box "delete everything in it", needed to reset.</param>
    public async Task<IActionResult> OnPostTestBusinessAsync(int? shown, bool confirm, CancellationToken cancellationToken)
    {
        if (shown is not null && !confirm) return Back("AdminTestConfirmNeeded", "test-business");
        var result = await testBuilder.BuildAsync(RequestJurisdiction.Get(HttpContext), shown, cancellationToken);
        return Back(result.Status switch
        {
            ResetTestStatus.Ready when result.Filled => "AdminTestReady",
            ResetTestStatus.Ready => "AdminTestNotFilled",
            ResetTestStatus.Changed => "AdminTestChanged",
            ResetTestStatus.OwnerHasBusiness => "AdminTestOwnerElsewhere",
            _ => "AdminNothingChanged",
        }, "test-business");
    }

    private IActionResult Back(string key, string fragment)
    {
        TempData[MessageKey] = t[key].Value;
        return RedirectToPage(null, null, new { culture = Culture, search = Search, ticketStatus = TicketStatus, ticketCategory = TicketCategory }, fragment);
    }
}
