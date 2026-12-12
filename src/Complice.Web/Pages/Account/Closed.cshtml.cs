using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Account;

/// <summary>Shown once after deleting an account or closing a business (roadmap #13), after signing out.</summary>
public class ClosedModel : PageModel
{
    /// <summary>"business" or "account".</summary>
    [BindProperty(SupportsGet = true)] public string? What { get; set; }

    public bool IsBusiness => What == "business";
}
