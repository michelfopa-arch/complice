using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Calendar;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Subcontractors;
using Complice.Core.Tenants;
using Complice.Core.Text;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Pre-pilot QA report 2026-12-17 (docs/qa/qa-report-prepilot-2026-12-17.md), fixes B: "Send for signature" on a
/// person's page sends (m-05); subcontractor expiry dates in the calendar and the weekly reminder (m-06); the rename
/// note (m-08); own PDF policies (m-09); the polish items without legal wording. The browser paths "QA pre-pilot: ..."
/// and the steps they extend run the pages for real.
/// </summary>
public class PrePilotFixesBTests
{
    private static readonly DateOnly Today = new(2026, 12, 17);

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string WebFile(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static string Format(string format, string language, params object[] arguments) =>
        TextFormat.Format(format, arguments, new CultureInfo(language), new CultureInfo(language));

    private static SubcontractorSnapshot Snapshot()
    {
        SubcontractorDocument Doc(int id, int sub, string code, DateOnly expires, string? label = null) => new()
        {
            ContractorDocumentId = id, ContractorId = sub, DocTypeCode = code, Label = label,
            ObtainedOn = Today.AddYears(-1).ToDateTime(TimeOnly.MinValue), ExpiresOn = expires.ToDateTime(TimeOnly.MinValue),
        };
        var subs = new[] { new Subcontractor { ContractorId = 1, Name = "Ann Cleaning" }, new Subcontractor { ContractorId = 2, Name = "Bo Snow" } };
        var docs = new[]
        {
            Doc(1, 1, "other", Today.AddDays(10), "Site safety card"),        // ends soon
            Doc(2, 1, "liability_insurance", Today.AddDays(200)),              // in the calendar, not in the reminder
            Doc(3, 2, "wsib_clearance", Today.AddDays(-10)),                   // ended
            Doc(4, 2, "licence", Today.AddMonths(13)),                         // too far for the calendar
            Doc(5, 1, "wsib_clearance", Today.AddDays(-400)),                  // an earlier one, replaced below
            Doc(6, 1, "wsib_clearance", Today.AddDays(300)),
        };
        return new SubcontractorSnapshot(SubcontractorDocuments.Status("ON", subs, docs, Today));
    }

    /// <summary>m-06: the latest document of each kind with an expiry date, as the subcontractor page shows it.</summary>
    [Fact]
    public void Subcontractor_expiry_dates_are_the_latest_document_of_each_kind()
    {
        var expiries = Snapshot().Expiries(Today);
        Assert.Equal([3, 1, 2, 6, 4], expiries.Select(e => e.ContractorDocumentId));    // soonest first; the replaced clearance is gone
        Assert.True(expiries[0].Expired);
        Assert.Equal("Site safety card", expiries[1].Label);
        // The weekly reminder: what the dashboard counts (ended, or ending within 30 days).
        Assert.Equal([3, 1], Snapshot().NeedingAttention(Today).Select(e => e.ContractorDocumentId));
    }

    [Fact]
    public void The_calendar_lists_subcontractor_documents_ending_and_ended_and_links_to_their_page()
    {
        var calendar = ComplianceCalendar.Build(Today, [], [], new Dictionary<DateOnly, IReadOnlyList<Obligation>>())
            .WithSubcontractors(Today, Snapshot().Expiries(Today), (e, language) => $"{e.Label ?? e.DocTypeCode}/{language}");

        var ended = Assert.Single(calendar.Overdue);
        Assert.Equal((CalendarItemKind.SubcontractorDocExpired, "wsib_clearance/en — Bo Snow", "wsib_clearance/fr — Bo Snow"), (ended.Kind, ended.TitleEn, ended.TitleFr));
        Assert.Equal("subcontractors", ended.AppPath);
        Assert.True(ended.IsSubcontractor && ended.IsEnd && !ended.IsTraining);
        Assert.Equal(["Site safety card/en — Ann Cleaning", "liability_insurance/en — Ann Cleaning", "wsib_clearance/en — Ann Cleaning"],
            calendar.Upcoming.Select(i => i.TitleEn));
        Assert.All(calendar.Upcoming, i => Assert.Equal(CalendarItemKind.SubcontractorDocExpires, i.Kind));
        Assert.Equal(calendar.Items.Count, calendar.Items.Select(i => i.Uid).Distinct().Count());   // one event per document
        // Obligations and training keep their own pages.
        Assert.Equal("obligation/harassment_policy", new CalendarItem(Today, CalendarItemKind.Review, "harassment_policy", "", "").AppPath);
        Assert.Equal("training", new CalendarItem(Today, CalendarItemKind.TrainingExpires, "first_aid", "", "").AppPath);

        // Every kind has its label on the page and its event title in the feed, in both languages.
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
        {
            var texts = Texts(file);
            foreach (var kind in Enum.GetNames<CalendarItemKind>())
                Assert.True(texts.ContainsKey("CalKind_" + kind), $"CalKind_{kind} is missing in {file}");
            Assert.True(texts.ContainsKey("CalEvent_SubcontractorDocExpires") && texts.ContainsKey("CalEvent_SubcontractorDocExpired"));
        }
        Assert.Contains(".WithSubcontractors(t, await subcontractors.SnapshotAsync(", WebFile("Pages", "App", "Calendar.cshtml.cs"));
        Assert.Contains(".WithSubcontractors(t, await subcontractors.SnapshotAsync(", WebFile("Calendar", "CalendarFile.cs"));
    }

    [Fact]
    public void The_weekly_reminder_lists_subcontractor_documents_needing_attention()
    {
        var digest = ReminderDigest.Build([], [], Today) with { SubcontractorDocs = Snapshot().NeedingAttention(Today) };
        Assert.False(digest.IsEmpty);
        Assert.Equal(2, digest.ItemCount);
        Assert.Contains("SubcontractorDocs = (await subcontractors.SnapshotAsync(", WebFile("Reminders", "ReminderService.cs"));
        Assert.Contains("Add(\"ReminderSubcontractors\"", WebFile("Reminders", "ReminderEmailText.cs"));
        var fr = Texts("SharedResource.fr.resx");
        Assert.Equal("Ann Cleaning\u00a0: Carte, expire le 27 décembre 2026", Format(fr["ReminderSubDocItem"], "fr", "Ann Cleaning", "Carte", "27 décembre 2026"));
    }

    /// <summary>m-05: the person's page sends in one click, with the double-click guard, and answers on the page.</summary>
    [Fact]
    public void Send_for_signature_on_a_persons_page_sends_to_that_person()
    {
        var page = WebFile("Pages", "App", "Employee.cshtml");
        Assert.Contains("asp-page-handler=\"Send\"", page);
        Assert.Contains("name=\"ShownTicks\" value=\"@Model.NowTicks\"", page);
        Assert.Contains("data-send-result", page);
        Assert.DoesNotContain("asp-fragment=\"person-@Model.Id\" class=\"btn btn-sm text-white bg-brand\" data-send-for-signature", page);
        var model = WebFile("Pages", "App", "Employee.cshtml.cs");
        Assert.Contains("SignaturesModel.EmailPeopleAsync(HttpContext, employees, business, outbox, signingRequests,", model);
        Assert.Contains("new HashSet<int> { Id }, SigningEmailKind.Request, ShownTicks, cancellationToken)", model);
        foreach (var file in new[] { "SharedResource.resx", "SharedResource.fr.resx" })
            Assert.True(Texts(file).ContainsKey("PersonSendSent") && Texts(file).ContainsKey("PersonSendNothing"));
    }

    /// <summary>m-08: a rename changes no adopted policy; the owner is told once how to update one.</summary>
    [Fact]
    public void A_rename_with_policies_in_force_is_said_once_without_changing_them()
    {
        var model = WebFile("Pages", "App", "Business.cshtml.cs");
        Assert.Contains("!string.Equals(before?.LegalName, name, StringComparison.Ordinal) && (await policies.InForceAsync(existing, cancellationToken)).Count > 0", model);
        Assert.Contains("TempData.Peek(Complice.Web.Pages.App.BusinessModel.RenamedKey) is true", WebFile("Pages", "App", "Index.cshtml"));
        Assert.Contains("TempData.Peek(Complice.Web.Pages.App.BusinessModel.RenamedKey) is true", WebFile("Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("Renamed = TempData[BusinessModel.RenamedKey] is true;", WebFile("Pages", "App", "Policies.cshtml.cs"));
        Assert.Contains("adoptez-la de nouveau", Texts("SharedResource.fr.resx")["BusinessRenamedPolicies"]);
        Assert.Contains("adopt it again", Texts("SharedResource.resx")["BusinessRenamedPolicies"]);
    }

    /// <summary>m-09: "(1 page)", the signed PDF offered as a PDF, and "adopted by" the key people's signer.</summary>
    [Fact]
    public void Own_pdf_policies_say_page_name_the_signed_file_and_the_person_who_adopted()
    {
        foreach (var (file, language) in new[] { ("SharedResource.resx", "en"), ("SharedResource.fr.resx", "fr") })
        {
            var texts = Texts(file);
            Assert.EndsWith("(1 page)", Format(texts["OwnPdfOpenNamed"], language, "a.pdf", 1));
            Assert.EndsWith("(3 pages)", Format(texts["OwnPdfOpenNamed"], language, "a.pdf", 3));
            Assert.Contains("(1 page)", Format(texts["OwnPdfCurrentFile"], language, "a.pdf", 1));
            Assert.Contains("(1 page)", Format(texts["ProofAnnexNotePdf"], language, "a.pdf", 1));
            Assert.Contains("PDF", texts["SignReceiptPdf"]);
            Assert.Contains("PDF", texts["ProofFileLink"]);
        }
        Assert.Contains("T[policy.Pdf is null ? \"SignReceiptText\" : \"SignReceiptPdf\"]", WebFile("Pages", "Sign.cshtml"));
        Assert.Contains("T[policy.IsPdf ? \"ProofFileLink\" : \"ProofTextLink\"]", WebFile("Pages", "App", "Employee.cshtml"));
        Assert.Contains("T[version.Pdf is null ? \"ProofTextLink\" : \"ProofFileLink\"]", WebFile("Pages", "App", "PolicyDocument.cshtml"));

        // The name typed in a template's box comes first, then the signer kept with an own policy, then the account.
        AdoptedPolicy Adopted(string json) => new() { ValuesJson = json, AdoptedBy = "owner@example.com" };
        Assert.Equal("Mélanie Roy", PolicyValues.AdoptedByName(Adopted("""{"business_name":"Café inc.","adopted_by_name":"Mélanie Roy"}"""), "fr"));
        Assert.Equal("Ann", PolicyValues.AdoptedByName(Adopted("""{"signed_by_name":"Ann","adopted_by_name":"Mélanie Roy"}"""), "en"));
        Assert.Equal("owner@example.com", PolicyValues.AdoptedByName(Adopted("""{"business_name":"Café inc.","adopted_by_name":"  "}"""), "en"));
    }

    /// <summary>Polish items: wording and small UI changes (PP-01 to PP-12, PP-14; PP-13 and PP-15 are for the legal checker).</summary>
    [Fact]
    public void Polish_items_read_as_the_report_asks()
    {
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");
        Assert.StartsWith("Start your trial with this button", en["QuizCtaHint"]);                         // PP-01
        Assert.StartsWith("Commencez l'essai avec ce bouton", fr["QuizCtaHint"]);
        Assert.Contains("currentPage != \"/App/Index\"", WebFile("Pages", "Shared", "_Layout.cshtml"));      // PP-02
        Assert.Equal(("Record as taken down", "Noter comme retirée"), (en["PosterTakeDownButton"], fr["PosterTakeDownButton"]));   // PP-03
        Assert.Contains(": Model.Today.ToString(\"yyyy-MM-dd\"))\" required data-posted-on", WebFile("Pages", "App", "Posters.cshtml"));   // PP-04
        Assert.Equal("1 expire bientôt", Format(fr["TrainingExpiringCount"], "fr", 1));                     // PP-05
        Assert.Equal("2 expirent bientôt", Format(fr["TrainingExpiringCount"], "fr", 2));
        Assert.Equal("1 expirée", Format(fr["TrainingExpiredCount"], "fr", 1));
        Assert.Equal("3 manquantes", Format(fr["TrainingMissingCount"], "fr", 3));
        Assert.StartsWith("Date d'obtention", fr["SubObtainedShown"]);                                       // PP-06
        Assert.StartsWith("Étape faite le", fr["PackStepDoneOn"]);                                            // PP-08
        Assert.StartsWith("Étape faite le", fr["PackReceiptRightsOpened"]);
        Assert.Contains("(culture == \"fr\" ? \"cahier-de-preuves\" : \"binder\")", WebFile("Pages", "App", "Binder.cshtml.cs"));   // PP-09
        Assert.Contains("filename=\\\"{BinderFileName(culture, today)}\\\"", WebFile("Pages", "App", "Binder.cshtml.cs"));
        Assert.Contains("ShowEntire()", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Core", "Binder", "BinderDocument.cs")));   // PP-10
        Assert.Contains("data-client-questions-note", WebFile("Pages", "App", "Business.cshtml"));          // PP-12
        Assert.Contains("@T[\"NewHirePackTitle\"]@Cultures.Colon(culture)@T[\"PackProgress\"", WebFile("Pages", "App", "Index.cshtml"));   // PP-14

        // PP-07: one Québec form for times on the employee pages: no "HH:mm" left in the pages.
        foreach (var page in Directory.EnumerateFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cs*", SearchOption.AllDirectories))
            Assert.DoesNotContain(".ToString(\"HH:mm\")", File.ReadAllText(page));
    }
}

/// <summary>m-09 against the database: an own policy keeps the signer saved in key people when it was adopted.</summary>
public class PrePilotFixesBDatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(LongDate.EasternTime(DateTime.UtcNow));

    private readonly PolicyData _policies = new(Connections);
    private readonly BusinessData _businesses = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"owner-{_suffix}@test.complice.local" });
        _tenantId = (await _businesses.CreateAsync(_userId, "QC", "Pré-pilote B inc.", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n1_5", ["sector"] = "food", ["unionized"] = "no", ["payroll_2m"] = "no",
            ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
        {
            await connection.ExecuteAsync("""
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
                EXEC tenant.Tenant_Purge @TenantId = @TenantId;
                """, new { TenantId = _tenantId });
        }
        await using var plain = await Connections.OpenAsync();
        await plain.ExecuteAsync("DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId; DELETE FROM auth.AppUser WHERE UserId = @UserId;",
            new { TenantId = _tenantId, UserId = _userId });
    }

    [Fact]
    public async Task An_own_policy_is_adopted_by_the_signer_named_in_key_people_then_and_keeps_that_name()
    {
        // Before any key people: the account, as before.
        var first = await _policies.SaveOwnAsync(_tenantId, _userId, null, new OwnPolicyInput(null, "Chaussures", null, "## Chaussures\nDes chaussures fermées.", null, Today));
        Assert.Equal(OwnPolicySaveStatus.Saved, first.Status);
        var code = OwnPolicies.Code(first.OwnPolicyId!.Value);
        Assert.Contains("@test.complice.local", PolicyValues.AdoptedByName((await _policies.GetLatestAdoptionAsync(_tenantId, code))!, "fr"));

        Assert.True(await new KeyPeopleData(Connections).SaveAsync(_tenantId, _userId,
            [new KeyPersonInput(KeyPersonRoles.Signer, null, "Mélanie Roy", null, "Présidente", null, null)]));
        await _policies.SaveOwnAsync(_tenantId, _userId, first.OwnPolicyId, new OwnPolicyInput(null, "Chaussures", null, "## Chaussures\nDes chaussures fermées, en tout temps.", null, Today));
        var adopted = (await _policies.GetLatestAdoptionAsync(_tenantId, code))!;
        Assert.Equal("Mélanie Roy", PolicyValues.AdoptedByName(adopted, "fr"));
        Assert.Equal("Pré-pilote B inc.", adopted.Values[TemplateRenderer.BusinessNameField]);

        // A later change in key people does not rewrite who adopted it.
        Assert.True(await new KeyPeopleData(Connections).SaveAsync(_tenantId, _userId,
            [new KeyPersonInput(KeyPersonRoles.Signer, null, "Jean Côté", null, "Président", null, null)]));
        Assert.Equal("Mélanie Roy", PolicyValues.AdoptedByName((await _policies.GetLatestAdoptionAsync(_tenantId, code))!, "fr"));
    }
}
