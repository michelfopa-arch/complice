using System.Text;
using System.Text.RegularExpressions;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Proof;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Roadmap #103, slices NH-B and NH-A: the new-hire pack's status, the dashboard line and the receipt. No database.</summary>
public class NewHirePackTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);

    private static NewHire Hire(DateOnly started, DateOnly? posterOpened = null, DateOnly? posterGiven = null, DateOnly? rightsOpened = null) => new()
    {
        EmployeeId = 1, FullName = "Léa Tremblay", StartedOn = started.ToDateTime(TimeOnly.MinValue), AddedUtc = Today.ToDateTime(TimeOnly.MinValue),
        EsaPosterOpenedOn = posterOpened?.ToDateTime(TimeOnly.MinValue), EsaPosterOn = posterGiven?.ToDateTime(TimeOnly.MinValue),
        RightsOpenedOn = rightsOpened?.ToDateTime(TimeOnly.MinValue),
    };

    [Fact]   // NH-08: "2 of 4 done" counts the rights step and one step per policy.
    public void The_pack_counts_the_rights_step_and_each_policy()
    {
        var none = NewHirePack.For(Hire(Today), "ON", signed: 0, policies: 3);
        Assert.Equal((0, 4, false), (none.Done, none.Total, none.IsComplete));

        var half = NewHirePack.For(Hire(Today, posterOpened: Today), "ON", signed: 1, policies: 3);
        Assert.Equal((2, 4), (half.Done, half.Total));

        var done = NewHirePack.For(Hire(Today, posterGiven: Today.AddDays(-1)), "ON", signed: 3, policies: 3);
        Assert.True(done.IsComplete);
        Assert.Equal(Today.AddDays(-1), done.RightsDoneOn);

        // No policy adopted: the pack holds only the rights.
        var rightsOnly = NewHirePack.For(Hire(Today, posterOpened: Today), "ON", 0, 0);
        Assert.Equal((1, 1, true), (rightsOnly.Done, rightsOnly.Total, rightsOnly.IsComplete));
    }

    [Fact]   // The rights step follows the business's province: the Ontario poster, or the CNESST page in Québec.
    public void The_rights_step_is_the_poster_in_Ontario_and_the_CNESST_page_in_Quebec()
    {
        var both = Hire(Today, posterOpened: Today.AddDays(-2), posterGiven: Today.AddDays(-3), rightsOpened: Today);
        Assert.Equal(Today.AddDays(-3), NewHirePack.RightsDone(both, "ON"));   // the earliest
        Assert.Equal(Today, NewHirePack.RightsDone(both, "QC"));
        Assert.Null(NewHirePack.RightsDone(Hire(Today, posterOpened: Today), "QC"));
        Assert.Null(NewHirePack.RightsDone(Hire(Today, rightsOpened: Today), "ON"));
    }

    [Fact]   // NH-08: the dashboard line stays until every step is done and the first day has passed.
    public void The_dashboard_line_stays_until_the_pack_is_done_and_the_first_day_has_passed()
    {
        NewHireLine Line(DateOnly started, int signed, bool rights, bool ownerDone = true)
        {
            var hire = Hire(started, rightsOpened: rights ? started : null) with { SafetyInfoOn = ownerDone ? started.ToDateTime(TimeOnly.MinValue) : null };
            return new NewHireLine(NewHireData.Tasks(hire, "QC", jobInfoApplies: false), NewHirePack.For(hire, "QC", signed, 2));
        }

        // Done before the first day: still shown (the first day has not passed), not late.
        var early = Line(Today.AddDays(5), signed: 2, rights: true);
        Assert.True(early.Pack.IsComplete);
        Assert.True(early.IsShown(Today));
        Assert.False(early.IsLate(Today));
        // Done and the first day passed: gone.
        Assert.False(Line(Today.AddDays(-1), signed: 2, rights: true).IsShown(Today));
        // Steps left after the first day: shown, in red.
        var late = Line(Today.AddDays(-1), signed: 1, rights: true);
        Assert.True(late.IsShown(Today));
        Assert.True(late.IsLate(Today));
        Assert.False(late.IsLate(Today.AddDays(-1)));   // on the first day itself, not yet late
        // Past the pack's 30 days with nothing left for the owner: gone, even with steps left.
        Assert.False(Line(Today.AddDays(-31), signed: 0, rights: false).IsShown(Today));
        // The owner's own step left (Québec health and safety information): shown as before.
        Assert.True(Line(Today.AddDays(-31), signed: 2, rights: true, ownerDone: false).IsShown(Today));
    }

    [Theory]   // NH-A: minutes at 200 words a minute, rounded up, at least one.
    [InlineData(0, 1)]
    [InlineData(200, 1)]
    [InlineData(201, 2)]
    [InlineData(1218, 7)]
    public void Reading_minutes_are_rounded_up_at_200_words_a_minute(int words, int minutes) =>
        Assert.Equal(minutes, NewHirePack.ReadingMinutes(string.Join(' ', Enumerable.Repeat("mot", words))));

    [Theory]   // NH-15: file names in the reader's language, with the policy title instead of the template code.
    [InlineData(ProofMode.Receipt, "fr", 2, "recu-lea-tremblay-20261221.pdf")]
    [InlineData(ProofMode.Receipt, "en", 2, "receipt-lea-tremblay-20261221.pdf")]
    [InlineData(ProofMode.Certificate, "fr", 1, "certificat-lea-tremblay-politique-sur-le-harcelement-au-travail-20261221.pdf")]
    [InlineData(ProofMode.Certificate, "en", 1, "signature-lea-tremblay-workplace-harassment-policy-20261221.pdf")]
    [InlineData(ProofMode.Receipt, "fr", 1, "recu-lea-tremblay-politique-sur-le-harcelement-au-travail-20261221.pdf")]
    public void Proof_files_are_named_in_the_readers_language_with_the_policy_title(ProofMode mode, string language, int count, string name)
    {
        var record = new SignatureRecord
        {
            EmployeeName = "Léa Tremblay", TemplateCode = "harassment_policy", TitleEn = "Workplace harassment policy",
            TitleFr = "Politique sur le harcèlement au travail", SignedUtc = new DateTime(2026, 12, 21, 15, 0, 0, DateTimeKind.Utc),
        };
        var signatures = Enumerable.Repeat(new ProofSignature(record, "x"), count).ToList();
        Assert.Equal(name, ProofFileName.Pdf(signatures, mode, language));
    }

    [Fact]   // NH-15: a new hire's receipt starts with a page listing every step.
    public void A_receipt_with_steps_starts_with_a_page_of_steps()
    {
        var record = new SignatureRecord
        {
            AcknowledgmentId = 1, EmployeeName = "Léa Tremblay", LegalName = "Boulangerie Lavoie", TemplateCode = "own-1", OwnPolicyId = 1,
            TitleEn = "Rules", TitleFr = "Règles", SignedUtc = new DateTime(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc), Culture = "fr",
            DocumentHash = ProofText.Hash("Règles\n"),
        };
        ProofWords words = (key, arguments) => key;
        var content = ProofDocument.Build([new ProofSignature(record, "Règles\n")], ProofMode.Receipt, words, "fr", DateTime.UtcNow);
        var plain = ProofDocument.Generate(content);
        var withSteps = ProofDocument.Generate(content with
        {
            StepsTitle = "Vos étapes d'accueil",
            Steps = [new ProofFact("Vos droits", "Faite le 16 décembre 2026"), new ProofFact("Règles", "Signée le 16 décembre 2026")],
        });
        Assert.Equal(PageCount(plain) + 1, PageCount(withSteps));
    }

    [Fact]   // The pages: the checklist, the rights step and the owner's status are wired as designed.
    public void The_pages_carry_the_checklist_the_rights_step_and_the_owner_status()
    {
        var sign = Web("Pages", "Sign.cshtml");
        Assert.Contains("_SignPackHome", sign);
        Assert.Contains("_SignPackRights", sign);
        var home = Web("Pages", "_SignPackHome.cshtml");
        foreach (var marker in new[] { "data-pack-business", "data-pack-welcome", "data-pack-first-day", "data-pack-size", "data-pack-quiz", "data-pack-start", "data-pack-done", "data-receipt-download" })
            Assert.Contains(marker, home);
        Assert.DoesNotContain("SignDoneNote", home);   // NH-15: no "ask for a copy"
        Assert.Contains("NewHireDoneEmail.NotifyAsync", Web("Pages", "Sign.cshtml.cs"));
        var person = Web("Pages", "App", "Employee.cshtml");
        Assert.Contains("data-person-name", person);
        Assert.Contains("data-pack-progress", person);
        Assert.Contains("data-pack-progress", Web("Pages", "App", "Index.cshtml"));
    }

    [Fact]   // NH-15, NH-16: no "ask for a copy"; a French link to an English page says so.
    public void The_texts_drop_ask_for_a_copy_and_say_when_a_page_is_in_English()
    {
        var en = Texts("SharedResource.resx");
        var fr = Texts("SharedResource.fr.resx");
        Assert.DoesNotContain("copy", en["SignDoneNote"]);
        Assert.DoesNotContain("copie", fr["SignDoneNote"]);
        Assert.Equal("(page en anglais)", fr["PageInEnglish"]);
        Assert.Contains("PageInEnglish", Web("Pages", "_SignPackRights.cshtml"));
        Assert.Equal("Étape {0} sur {1}", fr["PackStepOf"]);
        Assert.Equal("{0} sur {1} {0:plural:faite|faites}", fr["PackProgress"]);
    }

    private static int PageCount(byte[] pdf) => Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page(?![s\w])").Count;

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        System.Xml.Linq.XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
}

/// <summary>Roadmap #103 in the database: the rights opened in Québec, the "finished" email once, and the dashboard lines.</summary>
public class NewHirePackDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private static readonly Dictionary<string, string> Passed = new() { ["alternate"] = "b", ["online"] = "a", ["reprisal"] = "c" };

    private static readonly IReadOnlyList<OwnerNote> Notes =
    [
        new("en", "Ann has finished the new-hire pack", "<p>done</p>", "done"),
        new("fr", "Ann a terminé sa trousse d'accueil", "<p>fait</p>", "fait"),
    ];

    private readonly EmployeeData _employees = new(Connections);
    private readonly NewHireData _newHires = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;
    private int _adoptedPolicyId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Pack Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;

        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        _adoptedPolicyId = (await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today)).AdoptedPolicyId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.NewHireStep WHERE TenantId = @TenantId;
            DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private async Task<int> HireAsync(string name, DateOnly started, bool? addedAsNewHire = null) =>
        (await _employees.SaveAsync(_tenantId, null, name, Email(name.ToLowerInvariant()), null, "en", started, addedAsNewHire: addedAsNewHire)).EmployeeId!.Value;

    private async Task<string> LinkAsync(int employeeId)
    {
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(SignatureActionStatus.Done, (await _employees.CreateSigningLinkAsync(_tenantId, _userId, null, employeeId, token)).Status);
        return token;
    }

    private async Task<int> OwnerEmailsAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To AND Subject LIKE '%new-hire pack%'",
            new { To = Email("owner") });
    }

    [Fact]   // NH-08: the owners are emailed once, when the rights are opened and every policy is signed.
    public async Task The_finished_email_goes_once_when_every_step_is_done()
    {
        var ann = await HireAsync("Ann", Today.AddDays(3));
        var token = await LinkAsync(ann);
        Assert.False(await _newHires.PackFinishedAsync(_tenantId, ann, Notes));   // nothing done

        var link = (await _employees.GetSigningBundleAsync(token))!;
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(link.TenantId, token, "Ann", "en", "text", null, null, Passed, _adoptedPolicyId));
        Assert.False(await _newHires.PackFinishedAsync(_tenantId, ann, Notes));   // the rights are left
        Assert.Equal(0, await OwnerEmailsAsync());

        await _newHires.PosterOpenedAsync(_tenantId, ann);
        Assert.NotNull((await _employees.GetSigningBundleAsync(token))!.RightsDoneOn);
        Assert.True(await _newHires.PackFinishedAsync(_tenantId, ann, Notes));
        Assert.False(await _newHires.PackFinishedAsync(_tenantId, ann, Notes));   // once
        Assert.Equal(1, await OwnerEmailsAsync());
        Assert.NotNull(Assert.Single(await _newHires.ListAsync(_tenantId, ann)).PackDoneUtc);
        // Another business cannot record it.
        Assert.False(await _newHires.PackFinishedAsync(_tenantId + 1_000_000, ann, Notes));
    }

    [Fact]   // Not for staff already working here, and not for an owner whose email preference is off.
    public async Task No_finished_email_for_existing_staff_or_an_owner_who_turned_emails_off()
    {
        var old = await HireAsync("Olga", Today.AddDays(-3), addedAsNewHire: false);
        var token = await LinkAsync(old);
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, token, "Olga", "en", "text", null, null, Passed, _adoptedPolicyId));
        await _newHires.PosterOpenedAsync(_tenantId, old);
        Assert.False(await _newHires.PackFinishedAsync(_tenantId, old, Notes));

        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE auth.AppUser SET WeeklyReminders = 0 WHERE UserId = @UserId", new { UserId = _userId });
        var ann = await HireAsync("Ann", Today);
        var annToken = await LinkAsync(ann);
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, annToken, "Ann", "en", "text", null, null, Passed, _adoptedPolicyId));
        await _newHires.RecordStepAsync(_tenantId, _userId, ann, NewHireSteps.EsaPoster, Today, method: "printed");   // given on paper counts
        Assert.True(await _newHires.PackFinishedAsync(_tenantId, ann, Notes));
        Assert.Equal(0, await OwnerEmailsAsync());
    }

    [Fact]   // Québec: opening the CNESST page through the link is the rights step ('rights_open'); it is not the Ontario poster.
    public async Task In_Quebec_opening_the_rights_page_through_the_link_is_recorded_once()
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET JurisdictionCode = 'QC' WHERE TenantId = @TenantId", new { TenantId = _tenantId });
        var lea = await HireAsync("Lea", Today.AddDays(2));
        var token = await LinkAsync(lea);
        Assert.Null((await _employees.GetSigningBundleAsync(token))!.RightsDoneOn);

        await _newHires.PosterOpenedAsync(_tenantId, lea);
        await _newHires.PosterOpenedAsync(_tenantId, lea);
        var hire = Assert.Single(await _newHires.ListAsync(_tenantId, lea));
        Assert.Equal((Today, (DateTime?)null), (DateOnly.FromDateTime(hire.RightsOpenedOn!.Value), hire.EsaPosterOpenedOn));
        Assert.Equal(Today, DateOnly.FromDateTime((await _employees.GetSigningBundleAsync(token))!.RightsDoneOn!.Value));
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            Assert.Equal(1, await connection.QuerySingleAsync<int>(
                "SELECT COUNT(*) FROM tenant.NewHireStep WHERE TenantId = @T AND EmployeeId = @E AND StepCode = 'rights_open' AND RecordedByUserId IS NULL",
                new { T = _tenantId, E = lea }));
        Assert.Equal(1, NewHirePack.For(hire, "QC", 0, 1).Done);
    }

    [Fact]   // NH-08: one dashboard line per new hire with "x of y done", gone when done after the first day.
    public async Task The_dashboard_lines_follow_each_new_hire_pack()
    {
        var soon = await HireAsync("Soon", Today.AddDays(4));
        var started = await HireAsync("Started", Today.AddDays(-2));
        await HireAsync("Olga", Today.AddDays(-2), addedAsNewHire: false);

        async Task<IReadOnlyList<NewHireLine>> Lines() =>
            await _newHires.LinesAsync(_tenantId, "ON", false, await _employees.ListAsync(_tenantId), Today);

        var lines = await Lines();
        Assert.Equal([started, soon], lines.Select(l => l.Employee.EmployeeId));   // soonest first day first; not Olga
        Assert.All(lines, l => Assert.Equal((0, 2), (l.Pack.Done, l.Pack.Total)));
        Assert.True(lines[0].IsLate(Today));

        // Soon finishes before the first day: "2 of 2", still listed. Started finishes and the owner records the
        // poster: gone, since the first day has passed.
        foreach (var id in new[] { soon, started })
        {
            var token = await LinkAsync(id);
            Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, token, "Name", "en", "text", null, null, Passed, _adoptedPolicyId));
        }
        await _newHires.PosterOpenedAsync(_tenantId, soon);
        await _newHires.RecordStepAsync(_tenantId, _userId, soon, NewHireSteps.EsaPoster, Today, method: "email");
        await _newHires.RecordStepAsync(_tenantId, _userId, started, NewHireSteps.EsaPoster, Today, method: "printed");
        var after = Assert.Single(await Lines());
        Assert.Equal((soon, 2, 2), (after.Employee.EmployeeId, after.Pack.Done, after.Pack.Total));
    }
}
