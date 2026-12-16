using Complice.Core.Legal;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Complice.Web.Legal;

/// <summary>
/// Director decision 2026-12-16: nobody uses the app before accepting the current terms of use. A signed-in person who
/// has not accepted <see cref="LegalInfo.TermsVersion"/> is sent to /Account/AcceptTerms before any app or operator page
/// (<see cref="TermsAcceptance.AppliesTo"/>): a new owner right after their first sign-in, before setting up the business
/// and starting the trial; anyone else once, at their next visit after the terms change. Links used by employees and
/// subcontractors are outside /App and never asked.
/// </summary>
public sealed class TermsGate(TermsAcceptanceData terms) : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true
            || !TermsAcceptance.AppliesTo(context.ActionDescriptor.ViewEnginePath)
            || await terms.HasAcceptedAsync(UserClaims.UserId(http.User), LegalInfo.TermsVersion, http.RequestAborted))
        {
            await next();
            return;
        }

        // Back to the page asked for after accepting; a form sent meanwhile is not replayed (back to the dashboard).
        var culture = Cultures.Current(http);
        var returnUrl = HttpMethods.IsGet(http.Request.Method)
            ? http.Request.PathBase + http.Request.Path + http.Request.QueryString
            : $"/{culture}/app";
        context.Result = new RedirectToPageResult("/Account/AcceptTerms", new { culture, returnUrl = returnUrl.ToString() });
    }
}
