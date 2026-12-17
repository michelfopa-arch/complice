using System.Security.Claims;
using Complice.Core.Auth;
using Complice.Core.Email;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>Who signs in for the business. The owner invites managers by email and can remove them.</summary>
public class TeamModel(TeamData team, BusinessData business, PracticeData practices, OutboxSignal outbox, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "TeamMessage";

    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string Language { get; set; } = "en";

    public IReadOnlyList<TeamMember> Members { get; private set; } = [];
    public bool IsOwner => UserClaims.IsOwner(User);
    public int CurrentUserId => UserClaims.UserId(User);
    public bool CanInvite => Members.Count(m => m.IsManager) < TeamData.MaxManagers;

    /// <summary>An accountant working on a business they set up, not handed over yet (roadmap #24).</summary>
    public bool CanHandOver => IsOwner && UserClaims.IsClient(User) && !Members.Any(m => m.IsOwner);

    /// <summary>The real owner may invite an accountant while the business has none (roadmap #24).</summary>
    public bool CanInviteAccountant => IsOwner && !UserClaims.IsClient(User) && !Members.Any(m => m.IsAccountant);

    [BindProperty] public string Kind { get; set; } = InvitationKinds.Manager;
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Members = await team.ListAsync(tenantId, cancellationToken);
        Language = Culture;
        Message = TempData[MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostInviteAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!IsOwner) return Back("OwnerOnlyTeam");
        if (!LoginCodes.TryNormalizeEmail(Email, out var email))
        {
            ModelState.AddModelError(nameof(Email), t["InvalidEmail"]);
            Members = await team.ListAsync(tenantId, cancellationToken);
            return Page();
        }
        var language = Cultures.IsSupported(Language) ? Language : Culture;
        var profile = await business.GetAsync(tenantId, cancellationToken);
        if (profile is null) return NotFound();

        var token = LoginCodes.GenerateLinkToken();
        var link = Url.Page("/Account/Invite", pageHandler: null, values: new { culture = language, token }, protocol: Request.Scheme)!;
        var kind = InvitationKinds.IsKnown(Kind) ? Kind : InvitationKinds.Manager;
        // Legal review 2026-12-17 (m-10): an accountant handing a business over is named by their practice, with
        // their sign-in email in parentheses (the email alone when no practice name is known).
        var inviter = User.FindFirstValue(ClaimTypes.Email) ?? "";
        if (kind == InvitationKinds.Owner)
            inviter = InvitationEmail.OwnerInviter((await practices.GetAsync(UserClaims.UserId(User), cancellationToken))?.Name, inviter);
        var message = InvitationEmail.Build(t, language, email, profile.LegalName, inviter, link, profile.JurisdictionCode, kind);
        var status = await team.InviteAsync(tenantId, UserClaims.UserId(User), email, language, token, message, cancellationToken, kind);
        switch (status)
        {
            case InviteStatus.Sent:
                outbox.Notify();
                TempData[MessageKey] = t["TeamInviteSent", email].Value;
                return RedirectToPage(new { culture = Culture });
            case InviteStatus.PlanRequired:
                TempData[BillingModel.MessageKey] = t["PlanRequiredTeam"].Value;
                return RedirectToPage("/App/Billing", new { culture = Culture });
            default:
                return Back(status switch
                {
                    InviteStatus.UserHasBusiness => "TeamUserHasBusiness",
                    InviteStatus.AlreadyMember => "TeamAlreadyMember",
                    InviteStatus.UserLimit => "TeamUserLimit",
                    InviteStatus.OwnerRequired => "OwnerOnlyTeam",
                    InviteStatus.HasAccountant => "TeamHasAccountant",
                    InviteStatus.HasOwner => "TeamHasOwner",
                    _ => "InvalidEmail",
                });
        }
    }

    public async Task<IActionResult> OnPostRevokeAsync(int invitationId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!IsOwner) return Back("OwnerOnlyTeam");
        return Back(await team.RevokeAsync(tenantId, UserClaims.UserId(User), invitationId, cancellationToken) ? "TeamInviteCancelled" : "TeamNothingChanged");
    }

    public async Task<IActionResult> OnPostRemoveAsync(int userId, CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!IsOwner) return Back("OwnerOnlyTeam");
        return Back(await team.RemoveAsync(tenantId, UserClaims.UserId(User), userId, cancellationToken) ? "TeamRemoved" : "TeamNothingChanged");
    }

    private IActionResult Back(string messageKey)
    {
        TempData[MessageKey] = t[messageKey].Value;
        return RedirectToPage(new { culture = Culture });
    }
}
