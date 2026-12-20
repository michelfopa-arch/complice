using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Legal;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Director decision 2026-12-16: the terms of use are accepted before using the app, once per version, by everyone who
/// signs in (a new owner before setting up the business, an existing account once at its next visit); employees and
/// subcontractors using links are never asked. Also: the trial emails carry the "stop these emails" link, and a
/// subcontractor document still in force is "Not expired" (we do not check with the issuer).
/// </summary>
public class TermsAcceptanceTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private const string Version = "2026-12-16";
    private const string NextVersion = "2027-03-01";

    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _newUser, _ownerA, _tenantA, _ownerB, _tenantB;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _newUser = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("new") });
        (_ownerA, _tenantA) = await BusinessAsync("a");
        (_ownerB, _tenantB) = await BusinessAsync("b");
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "QC", $"Terms {name}", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        var users = new[] { _newUser, _ownerA, _ownerB };
        await using (var operatorConnection = await Connections.OpenForOperatorAsync())
        {
            await operatorConnection.ExecuteAsync("DELETE FROM auth.TermsAcceptance WHERE UserId IN @Users", new { Users = users });
        }
        await using var connection = await Connections.OpenAsync();
        foreach (var tenantId in new[] { _tenantA, _tenantB }.Where(id => id > 0))
        {
            await using var tenant = await Connections.OpenAsync();
            await tenant.ExecuteAsync("""
                DELETE FROM ops.TrialEmail WHERE TenantId = @TenantId;
                UPDATE auth.AppUser SET TenantId = NULL WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox)", new { Pattern = $"%-{_suffix}@test.complice.local" });
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = users });
    }

    // ---- Which pages ask -------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("/App/Index", true)]        // the dashboard
    [InlineData("/App/Business", true)]     // setting up the business starts the trial: asked before it
    [InlineData("/App/Billing", true)]
    [InlineData("/App/Team", true)]
    [InlineData("/Admin/Index", true)]      // the operator too
    [InlineData("/App/Account", false)]     // a person who does not accept may still download the data or close the account
    [InlineData("/Sign", false)]            // employees, new hires and subcontractors use links: never asked
    [InlineData("/EmailPreferences", false)]
    [InlineData("/Account/SignIn", false)]
    [InlineData("/Account/AcceptTerms", false)]
    [InlineData("/Legal/Terms", false)]
    [InlineData("/Index", false)]
    [InlineData(null, false)]
    public void The_app_and_operator_pages_ask_first_and_links_never_do(string? page, bool asks) =>
        Assert.Equal(asks, TermsAcceptance.AppliesTo(page));

    [Fact]
    public void Only_the_current_version_counts()
    {
        Assert.False(TermsAcceptance.IsCurrent(null, Version));          // an account from before: asked once
        Assert.False(TermsAcceptance.IsCurrent("2026-12-13", Version));  // an older version: asked again
        Assert.True(TermsAcceptance.IsCurrent(Version, Version));
    }

    // ---- What is recorded ------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_new_owner_accepts_once_per_version_before_having_a_business()
    {
        Assert.False(await new TermsAcceptanceData(Connections).HasAcceptedAsync(_newUser, Version));

        var terms = new TermsAcceptanceData(Connections);
        Assert.True(await terms.RecordAsync(_newUser, Version, "fr", "QC"));
        Assert.False(await terms.RecordAsync(_newUser, Version, "fr", "QC"));    // once per version
        Assert.True(await new TermsAcceptanceData(Connections).HasAcceptedAsync(_newUser, Version));

        // No business yet: the row has no tenant, seen by the operator only (RLS).
        await using (var operatorConnection = await Connections.OpenForOperatorAsync())
        {
            var row = await operatorConnection.QuerySingleAsync<(int? TenantId, string TermsVersion, string Culture, string JurisdictionCode, DateTime AcceptedUtc)>(
                "SELECT TenantId, TermsVersion, Culture, JurisdictionCode, AcceptedUtc FROM auth.TermsAcceptance WHERE UserId = @UserId", new { UserId = _newUser });
            Assert.Equal((null, Version, "fr", "QC"), (row.TenantId, row.TermsVersion, row.Culture, row.JurisdictionCode));
            Assert.True(Math.Abs((DateTime.UtcNow - row.AcceptedUtc).TotalMinutes) < 5);
        }

        // New terms: asked again, and a second row.
        Assert.False(await new TermsAcceptanceData(Connections).HasAcceptedAsync(_newUser, NextVersion));
        Assert.True(await terms.RecordAsync(_newUser, NextVersion, "en", "ON"));
        Assert.True(await new TermsAcceptanceData(Connections).HasAcceptedAsync(_newUser, NextVersion));
        await using var check = await Connections.OpenForOperatorAsync();
        Assert.Equal(2, await check.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM auth.TermsAcceptance WHERE UserId = @UserId", new { UserId = _newUser }));
    }

    [Fact]
    public async Task An_existing_owner_is_asked_once_and_the_acceptance_stays_with_their_business()
    {
        var terms = new TermsAcceptanceData(Connections);
        Assert.False(await terms.HasAcceptedAsync(_ownerA, Version));   // accounts from before the decision have none
        Assert.True(await terms.RecordAsync(_ownerA, Version, "en", "QC"));
        Assert.True(await terms.HasAcceptedAsync(_ownerA, Version));
        Assert.True(await new TermsAcceptanceData(Connections).HasAcceptedAsync(_ownerA, Version));   // from the database too

        // Tenant-secured: business A sees its own row, business B does not.
        await using (var a = await Connections.OpenForTenantAsync(_tenantA))
        {
            Assert.Equal(_ownerA, await a.QuerySingleAsync<int>("SELECT UserId FROM auth.TermsAcceptance WHERE TenantId = @TenantId", new { TenantId = _tenantA }));
        }
        await using (var b = await Connections.OpenForTenantAsync(_tenantB))
        {
            Assert.Equal(0, await b.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM auth.TermsAcceptance WHERE UserId = @UserId", new { UserId = _ownerA }));
        }
        // Owner B has not accepted: still asked.
        Assert.False(await terms.HasAcceptedAsync(_ownerB, Version));
    }

    [Fact]
    public void The_page_needs_the_box_and_every_app_page_goes_through_it()
    {
        var model = Web("Pages", "Account", "AcceptTerms.cshtml.cs");
        Assert.Contains("[BindProperty(Name = \"acceptTerms\")] public bool AcceptTerms", model);
        Assert.Matches(@"if \(!AcceptTerms\)\s*\{\s*Invalid = true;", model);
        var program = Web("Program.cs");
        Assert.Contains("options.Filters.AddService<Complice.Web.Legal.TermsGate>()", program);
        Assert.Contains("options.Conventions.AuthorizePage(\"/Account/AcceptTerms\")", program);
        var gate = Web("Legal", "TermsGate.cs");
        Assert.Contains("TermsAcceptance.AppliesTo(context.ActionDescriptor.ViewEnginePath)", gate);
        Assert.Contains("LegalInfo.TermsVersion", gate);
        // Québec: French first, with the link to the French terms, as before a purchase.
        var page = Web("Pages", "Account", "AcceptTerms.cshtml");
        Assert.Contains("RequestJurisdiction.Get(ViewContext.HttpContext) == \"QC\" && culture != \"fr\"", page);
        Assert.Contains("<span lang=\"fr\">@frenchAccept <a asp-page=\"/Legal/Terms\" asp-route-culture=\"fr\"", page);
        Assert.Contains("name=\"acceptTerms\" value=\"true\"", page);
    }

    [Fact]
    public void The_four_points_say_what_complice_is_and_is_not()
    {
        Assert.Equal("Complice is a document management tool for HR: policies, contracts, signatures and proof.", Value("SharedResource.resx", "TermsGatePoint1"));
        Assert.Equal("Complice is not a law firm, gives no legal advice, and its templates are not reviewed by a lawyer.", Value("SharedResource.resx", "TermsGatePoint2"));
        Assert.Equal("No guarantee of compliance: you choose, adapt and check your documents, with a lawyer if needed.", Value("SharedResource.resx", "TermsGatePoint3"));
        Assert.Equal("You remain responsible for your obligations as an employer.", Value("SharedResource.resx", "TermsGatePoint4"));
        Assert.Equal("Complice est un outil de gestion documentaire en ressources humaines : politiques, contrats, signatures et preuves.", Value("SharedResource.fr.resx", "TermsGatePoint1"));
        Assert.Equal("Complice n'est pas un cabinet juridique, ne donne aucun conseil juridique, et ses modèles ne sont pas révisés par une avocate ou un avocat.", Value("SharedResource.fr.resx", "TermsGatePoint2"));
        Assert.Equal("Aucune garantie de conformité : vous choisissez, adaptez et vérifiez vos documents, avec une avocate ou un avocat au besoin.", Value("SharedResource.fr.resx", "TermsGatePoint3"));
        Assert.Equal("Vous demeurez responsable de vos obligations d'employeur.", Value("SharedResource.fr.resx", "TermsGatePoint4"));
        Assert.Equal(("I accept the", "terms of use"), (Value("SharedResource.resx", "TermsGateAccept"), Value("SharedResource.resx", "TermsGateTermsLink")));
        Assert.Equal(("J'accepte les", "conditions d'utilisation"), (Value("SharedResource.fr.resx", "TermsGateAccept"), Value("SharedResource.fr.resx", "TermsGateTermsLink")));

        // The terms say the same in "Who we are" and record the acceptance in "Your account".
        var en = Web("Pages", "Legal", "_TermsEn.cshtml");
        var fr = Web("Pages", "Legal", "_TermsFr.cshtml");
        Assert.Contains("Complice is a document management tool for human resources", en[..en.IndexOf("<h2 class=\"h5\">2.", StringComparison.Ordinal)]);
        Assert.Contains("Complice est un outil de gestion documentaire en ressources humaines : il aide", fr[..fr.IndexOf("<h2 class=\"h5\">2.", StringComparison.Ordinal)]);
        Assert.Contains("you accept them by ticking a box after four short points", en);
        Assert.Contains("vous les acceptez en cochant une case après quatre courts énoncés", fr);
    }

    // ---- Trial emails: the "stop these emails" link ------------------------------------------------------------------

    /// <summary>Anti-spam Act s. 6(2) and SOR/2012-36 s. 2 (read 2026-12-19): an email that invites a purchase names its
    /// sender with a mailing address. No address set: the last trial email has no link to the plans.</summary>
    [Fact]
    public void Trial_emails_name_the_sender_and_invite_no_purchase_without_a_mailing_address()
    {
        var text = Web("Reminders", "TrialEmailText.cs");
        Assert.Contains("if (sender is { IsReady: true }) (button, buttonLink) = (t[\"TrialEndingButton\"].Value", text);
        Assert.Equal(1, text.Split("/billing").Length - 1);
        Assert.Contains("sender?.SenderName ?? \"Complice\", sender?.MailingAddress", text);
        Assert.Contains(".Append(Encode(from))", text);
        Assert.Contains("unsubscribe, sender)", Web("Reminders", "TrialEmailService.cs"));
    }

    [Fact]
    public async Task Trial_emails_carry_the_stop_link_and_skip_an_owner_who_stopped_them()
    {
        var text = Web("Reminders", "TrialEmailText.cs");
        Assert.Contains("if (unsubscribeUrl is not null) text.Append(stop)", text);
        Assert.Contains("Encode(unsubscribeUrl)", text);
        var service = Web("Reminders", "TrialEmailService.cs");
        Assert.Contains("/email-preferences/{r.EmailPrefsToken}", service);
        Assert.Contains("r.Role == UserRoles.Owner && r.WeeklyReminders", service);
        Assert.Contains("new TrialEmailMessage(r.Email, subject, html, text, unsubscribe)", service);

        var trial = new TrialEmailData(Connections);
        var stop = $"https://localhost/fr/email-preferences/{_suffix}";
        Assert.Equal(1, await trial.RecordAsync(_tenantA, "welcome", "QC", [new TrialEmailMessage(Email("a"), "S", "<p>h</p>", "t", stop)]));
        await using var connection = await Connections.OpenAsync();
        Assert.Equal(stop, await connection.ExecuteScalarAsync<string>(
            "SELECT ListUnsubscribeUrl FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("a") }));

        // An owner who used the link gets no more trial emails.
        await connection.ExecuteAsync("UPDATE auth.AppUser SET WeeklyReminders = 0 WHERE UserId = @UserId", new { UserId = _ownerB });
        Assert.Equal(0, await trial.RecordAsync(_tenantB, "welcome", "QC", [new TrialEmailMessage(Email("b"), "S", "<p>h</p>", "t", stop)]));
    }

    // ---- Subcontractor documents ------------------------------------------------------------------------------------

    [Fact]
    public void A_subcontractor_document_in_force_is_not_expired_not_valid()
    {
        // We record the document and its expiry date; we do not check with the issuer that it is valid.
        Assert.Equal("Not expired", Value("SharedResource.resx", "SubState_Valid"));
        Assert.Equal("Non expiré", Value("SharedResource.fr.resx", "SubState_Valid"));
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Web(params string[] path) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. path]));

    private static string Value(string file, string key) =>
        (string)XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .Single(d => (string)d.Attribute("name")! == key).Element("value")!;
}
