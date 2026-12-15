using System.Security.Claims;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.App;

/// <summary>
/// The key people of the business, named once (roadmap #87): who signs the policies, who receives complaints, the second
/// person and, in Québec, the privacy officer. Every policy form is filled in from them.
/// </summary>
public class KeyPeopleModel(KeyPeopleData keyPeople, BusinessData business, IStringLocalizer<SharedResource> t) : PageModel
{
    public const string MessageKey = "KeyPeopleMessage";

    /// <summary>One role as the form shows it.</summary>
    public sealed class RoleForm
    {
        public string Role { get; set; } = "";
        /// <summary>The same person as the signer (complaints and privacy officer only).</summary>
        public bool SameAsSigner { get; set; }
        public string? FullName { get; set; }
        /// <summary>A position from the list (its label or a name) or free text, in the page's language.</summary>
        public string? Position { get; set; }
        /// <summary>Free text only: the position in the other language.</summary>
        public string? PositionOther { get; set; }
        public bool SameInBothLanguages { get; set; }
        public string? Contact { get; set; }
    }

    [BindProperty] public List<RoleForm> People { get; set; } = [];

    public IReadOnlyList<Position> Positions { get; private set; } = [];
    public string JurisdictionCode { get; private set; } = "ON";
    /// <summary>Nothing saved yet: the boxes hold suggestions from the adopted policies.</summary>
    public bool IsSuggestion { get; private set; }
    /// <summary>The second person has the same name as the person who receives complaints.</summary>
    public bool AlternateIsSamePerson { get; private set; }
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);
    public string OtherCulture => Culture == "fr" ? "en" : "fr";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();

        var saved = await keyPeople.GetAsync(tenantId, cancellationToken);
        IsSuggestion = !saved.IsSaved && saved.People.Count > 0;
        var email = User.FindFirstValue(ClaimTypes.Email);
        People = KeyPersonRoles.For(JurisdictionCode).Select(role => ToForm(role, saved, email)).ToList();
        AlternateIsSamePerson = SameName(People);
        Message = TempData[MessageKey] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        if (!await LoadAsync(tenantId, cancellationToken)) return NotFound();

        var roles = KeyPersonRoles.For(JurisdictionCode);
        People = People.Where(p => roles.Contains(p.Role)).GroupBy(p => p.Role).Select(g => g.First()).ToList();
        var signer = People.FirstOrDefault(p => p.Role == KeyPersonRoles.Signer);
        if (signer is null || string.IsNullOrWhiteSpace(signer.FullName))
            ModelState.AddModelError("People[0].FullName", t["KeyPeopleSignerRequired"]);
        AlternateIsSamePerson = SameName(People);
        if (!ModelState.IsValid) return Page();

        var inputs = People.Select(ToInput).ToList();
        if (!await keyPeople.SaveAsync(tenantId, UserClaims.UserId(User), inputs, cancellationToken))
        {
            ModelState.AddModelError("", t["KeyPeopleInvalid"]);
            return Page();
        }
        TempData[MessageKey] = t["KeyPeopleSaved"].Value;
        return RedirectToPage(new { culture = Culture });
    }

    private async Task<bool> LoadAsync(int tenantId, CancellationToken cancellationToken)
    {
        if (await business.GetAsync(tenantId, cancellationToken) is not { } profile) return false;
        JurisdictionCode = profile.JurisdictionCode;
        Positions = await keyPeople.PositionsAsync(JurisdictionCode, cancellationToken);
        return true;
    }

    /// <summary>The form of one role: what was saved (or suggested), else "same as the signer" for the roles that can be.</summary>
    private RoleForm ToForm(string role, KeyPeople saved, string? accountEmail)
    {
        var form = new RoleForm { Role = role };
        var person = saved.Get(role);
        if (person is null)
        {
            form.SameAsSigner = KeyPersonRoles.CanBeSameAsSigner(role);
        }
        else if (person.SameAsRole == KeyPersonRoles.Signer)
        {
            form.SameAsSigner = true;
        }
        else if (person.IsSuggestion && KeyPersonRoles.CanBeSameAsSigner(role) && saved.Get(KeyPersonRoles.Signer) is { } signer
                 && string.Equals(signer.FullName?.Trim(), person.FullName?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            form.SameAsSigner = true;   // a suggestion naming the signer again
        }
        else
        {
            form.FullName = person.FullName;
            var listed = person.PositionCode is { } code ? Positions.FirstOrDefault(p => p.PositionCode == code) : null;
            if (listed is not null) form.Position = listed.Label(Culture);
            else
            {
                form.Position = person.Position(Culture);
                var other = OtherCulture == "fr" ? person.PositionFr : person.PositionEn;
                form.PositionOther = other;
                form.SameInBothLanguages = other is not null && other == form.Position;
            }
        }
        form.Contact = person?.Contact;
        if (role == KeyPersonRoles.PrivacyOfficer && string.IsNullOrWhiteSpace(form.Contact)) form.Contact = accountEmail;
        return form;
    }

    private KeyPersonInput ToInput(RoleForm form)
    {
        var contact = form.Role == KeyPersonRoles.PrivacyOfficer ? Trim(form.Contact, 200) : null;
        if (form.SameAsSigner && KeyPersonRoles.CanBeSameAsSigner(form.Role))
            return new KeyPersonInput(form.Role, KeyPersonRoles.Signer, null, null, null, null, contact);

        var name = Trim(form.FullName, 100);
        if (name is null) return new KeyPersonInput(form.Role, null, null, null, null, null, null);   // removed

        if (Complice.Core.Policies.Position.Find(Positions, form.Position) is { } listed)
            return new KeyPersonInput(form.Role, null, name, listed.PositionCode, null, null, contact);

        var shown = Trim(form.Position, 100);
        var other = shown is not null && form.SameInBothLanguages ? shown : Trim(form.PositionOther, 100);
        var (en, fr) = Culture == "fr" ? (other, shown) : (shown, other);
        return new KeyPersonInput(form.Role, null, name, null, en, fr, contact);
    }

    private static string? Trim(string? value, int maxLength)
    {
        var text = System.Text.RegularExpressions.Regex.Replace(value ?? "", @"\s+", " ").Trim();
        return text.Length == 0 ? null : text[..Math.Min(text.Length, maxLength)];
    }

    /// <summary>The second person is the one who receives complaints (or the signer, when that is the same person).</summary>
    private static bool SameName(IReadOnlyList<RoleForm> people)
    {
        string? NameOf(string role)
        {
            var form = people.FirstOrDefault(p => p.Role == role);
            if (form is null) return null;
            return form.SameAsSigner ? people.FirstOrDefault(p => p.Role == KeyPersonRoles.Signer)?.FullName : form.FullName;
        }
        var alternate = NameOf(KeyPersonRoles.Alternate)?.Trim();
        return !string.IsNullOrEmpty(alternate)
               && string.Equals(alternate, NameOf(KeyPersonRoles.Complaints)?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
