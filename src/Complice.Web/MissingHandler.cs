using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Complice.Web;

/// <summary>
/// Quality round 5: a form sent to a page with no handler of that name (an old tab after a deploy, a mistyped
/// "?handler=", a robot) used to render the page without running any handler, so its model was empty and the page
/// crashed (a 500 and an app error in the log). A POST, PUT, PATCH or DELETE that matches no handler now answers 404
/// (the error page in the visitor's language) before the page runs. GET and HEAD are left as they are.
/// </summary>
public sealed class MissingHandler : IPageFilter
{
    public void OnPageHandlerSelected(PageHandlerSelectedContext context) { }

    public void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        var method = context.HttpContext.Request.Method;
        if (context.HandlerMethod is null && !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method))
            context.Result = new NotFoundResult();
    }

    public void OnPageHandlerExecuted(PageHandlerExecutedContext context) { }
}
