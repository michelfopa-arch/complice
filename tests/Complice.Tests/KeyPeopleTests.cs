using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>
/// Roadmap #87, slice B: key people named once, a bilingual positions list, every policy form prefilled from them, and
/// the time to adopt captured. Two new test businesses each time: one in Ontario, one in Québec.
/// </summary>
public class KeyPeopleTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    /// <summary>SQL Server's error when a write breaks a block predicate.</summary>
    private const int BlockPredicateError = 33504;

    private readonly KeyPeopleData _keyPeople = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userOn, _tenantOn, _userQc, _tenantQc;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        (_userOn, _tenantOn) = await BusinessAsync("on", "ON");
        (_userQc, _tenantQc) = await BusinessAsync("qc", "QC");
    }

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name, string jurisdiction)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        var answers = jurisdiction == "QC"
            ? new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
            }
            : new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
            };
        var created = await new BusinessData(Connections).CreateAsync(userId, jurisdiction, $"Key people {name}", "en", answers);
        return (userId, created.User!.TenantId!.Value);
    }

    public async Task DisposeAsync()
    {
        foreach (var (tenantId, userId) in new[] { (_tenantOn, _userOn), (_tenantQc, _userQc) }.Where(t => t.Item1 > 0))
        {
            await using var connection = await Connections.OpenAsync();
            await connection.ExecuteAsync("""
                UPDATE auth.AppUser SET TenantId = NULL WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.KeyPerson WHERE TenantId = @TenantId;
                DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
                DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM billing.Subscription WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                """, new { TenantId = tenantId });
        }
        await using var cleanup = await Connections.OpenAsync();
        await cleanup.ExecuteAsync("DECLARE @users TABLE (Id INT); INSERT @users SELECT UserId FROM auth.AppUser WHERE Email LIKE @Pattern; DELETE FROM auth.AppUser WHERE UserId IN (SELECT Id FROM @users)", new { Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private static KeyPersonInput Person(string role, string name, string? code = null, string? en = null, string? fr = null, string? contact = null) =>
        new(role, null, name, code, en, fr, contact);

    private static KeyPersonInput SameAsSigner(string role, string? contact = null) => new(role, KeyPersonRoles.Signer, null, null, null, null, contact);

    private async Task<int> AdoptAsync(int tenantId, int userId, string jurisdiction, string code, Func<TemplateField, string> answer, AdoptTiming? timing = null)
    {
        var template = (await _policies.GetVersionAsync(jurisdiction, code))!;
        var values = new Dictionary<string, string>();
        foreach (var field in template.Fields)
        {
            if (field.IsTranslatable) values[PolicyValues.Key(field.FieldCode, "en")] = answer(field);
            else values[field.FieldCode] = answer(field);
        }
        var result = await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId, values, Today, timing: timing);
        Assert.Equal(AdoptStatus.Adopted, result.Status);
        return result.AdoptedPolicyId!.Value;
    }

    [Fact]
    public async Task The_positions_list_is_bilingual_and_per_province()
    {
        var ontario = await _keyPeople.PositionsAsync("ON");
        var quebec = await _keyPeople.PositionsAsync("QC");

        Assert.True(ontario.Count >= 15, $"only {ontario.Count} positions in Ontario");
        Assert.Contains(ontario, p => p is { PositionCode: "owner", NameEn: "Owner", NameFr: "Personne propriétaire" });
        Assert.Contains(ontario, p => p is { PositionCode: "manager", NameFr: "Gestionnaire" });
        Assert.DoesNotContain(ontario, p => p.PositionCode == "privacy_officer");   // a Québec role
        Assert.Contains(quebec, p => p.PositionCode == "privacy_officer");
        Assert.All(quebec, p => Assert.False(string.IsNullOrWhiteSpace(p.NameEn) || string.IsNullOrWhiteSpace(p.NameFr)));
        Assert.Equal("Owner · Personne propriétaire", ontario.First(p => p.PositionCode == "owner").Label("en"));
        Assert.Equal("Personne propriétaire · Owner", ontario.First(p => p.PositionCode == "owner").Label("fr"));
    }

    [Fact]
    public async Task Every_position_is_gender_neutral_in_French()
    {
        await using var connection = await Connections.OpenAsync();
        var names = (await connection.QueryAsync<(string Code, string NameFr)>("SELECT PositionCode, NameFr FROM rules.Position")).ToList();
        Assert.NotEmpty(names);
        var problems = names.SelectMany(n => GenderNeutralFrenchTests.Problems($"rules.Position {n.Code}", n.NameFr)).ToList();
        Assert.True(problems.Count == 0, "Gendered French positions:\n" + string.Join("\n", problems));
        Assert.DoesNotContain(names, n => n.NameFr.Contains('·'));
    }

    [Theory]
    [InlineData("Owner · Personne propriétaire", "owner")]
    [InlineData("personne propriétaire", "owner")]
    [InlineData("  Gestionnaire  ", "manager")]
    [InlineData("Chief happiness officer", null)]
    [InlineData("", null)]
    public async Task A_typed_position_is_found_in_the_list_in_either_language(string typed, string? code) =>
        Assert.Equal(code, Position.Find(await _keyPeople.PositionsAsync("ON"), typed)?.PositionCode);

    [Fact]
    public async Task Templates_say_which_key_person_fills_each_blank()
    {
        var harassment = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        Assert.Equal((KeyPersonRoles.Signer, KeyPersonParts.Name), Map(harassment, "signed_by_name"));
        Assert.Equal((KeyPersonRoles.Signer, KeyPersonParts.Position), Map(harassment, "signed_by_title"));
        Assert.Equal((KeyPersonRoles.Complaints, KeyPersonParts.Name), Map(harassment, "report_to_name"));
        Assert.Equal((KeyPersonRoles.Alternate, KeyPersonParts.Position), Map(harassment, "alternate_title"));
        var disconnect = (await _policies.GetVersionAsync("ON", "disconnect_policy"))!;
        Assert.Equal((KeyPersonRoles.Complaints, KeyPersonParts.Name), Map(disconnect, "contact_name"));
        var privacy = (await _policies.GetVersionAsync("QC", "privacy_policy"))!;
        Assert.Equal((KeyPersonRoles.PrivacyOfficer, KeyPersonParts.Contact), Map(privacy, "officer_contact"));
        var plan = (await _policies.GetVersionAsync("QC", "prevention_action_plan"))!;
        Assert.All(plan.Fields.Where(f => f.FieldCode == "liaison_name"), f => Assert.Null(f.KeyPersonRole));   // the workers name that person

        static (string?, string?) Map(TemplateVersion t, string code) =>
            t.Fields.Where(f => f.FieldCode == code).Select(f => (f.KeyPersonRole, f.KeyPersonPart)).Single();
    }

    [Fact]
    public async Task Before_saving_the_latest_adoptions_are_suggested_and_nothing_is_written()
    {
        Assert.Empty((await _keyPeople.GetAsync(_tenantOn)).People);
        await AdoptAsync(_tenantOn, _userOn, "ON", "harassment_policy", f => f.FieldCode switch
        {
            "signed_by_name" => "Nadia Côté", "signed_by_title" => "Owner",
            "report_to_name" => "Luc Roy", "report_to_title" => "Manager",
            "alternate_name" => "Ana Diaz", "alternate_title" => "Bookkeeper",
            _ => "x",
        });

        var people = await _keyPeople.GetAsync(_tenantOn);
        Assert.False(people.IsSaved);
        Assert.All(people.People, p => Assert.True(p.IsSuggestion));
        Assert.Equal("Nadia Côté", people.Get(KeyPersonRoles.Signer)!.FullName);
        Assert.Equal("Owner", people.Get(KeyPersonRoles.Signer)!.PositionEn);
        Assert.Null(people.Get(KeyPersonRoles.Signer)!.PositionFr);
        Assert.Equal("Luc Roy", people.Get(KeyPersonRoles.Complaints)!.FullName);
        Assert.Equal("Ana Diaz", people.Get(KeyPersonRoles.Alternate)!.FullName);

        await using var connection = await Connections.OpenForTenantAsync(_tenantOn);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.KeyPerson WHERE TenantId = @T", new { T = _tenantOn }));
    }

    [Fact]
    public async Task Saved_people_read_back_with_the_list_names_and_same_as_the_signer_resolved()
    {
        Assert.True(await _keyPeople.SaveAsync(_tenantQc, _userQc,
        [
            Person(KeyPersonRoles.Signer, "Nadia Côté", code: "owner", en: "ignored", fr: "ignored"),
            SameAsSigner(KeyPersonRoles.Complaints),
            Person(KeyPersonRoles.Alternate, "Luc Roy", en: "Shift supervisor", fr: "Responsable de quart"),
            SameAsSigner(KeyPersonRoles.PrivacyOfficer, contact: "privacy@example.com"),
        ]));

        var people = await _keyPeople.GetAsync(_tenantQc);
        Assert.True(people.IsSaved);
        var signer = people.Get(KeyPersonRoles.Signer)!;
        Assert.Equal(("owner", "Owner", "Personne propriétaire"), (signer.PositionCode, signer.PositionEn, signer.PositionFr));
        var complaints = people.Get(KeyPersonRoles.Complaints)!;
        Assert.Equal((KeyPersonRoles.Signer, "Nadia Côté", "Personne propriétaire"), (complaints.SameAsRole, complaints.FullName, complaints.PositionFr));
        Assert.Equal(("Shift supervisor", "Responsable de quart"), (people.Get(KeyPersonRoles.Alternate)!.PositionEn, people.Get(KeyPersonRoles.Alternate)!.PositionFr));
        var officer = people.Get(KeyPersonRoles.PrivacyOfficer)!;
        Assert.Equal(("Nadia Côté", "privacy@example.com"), (officer.FullName, officer.Contact));

        // A role saved with no name is removed.
        Assert.True(await _keyPeople.SaveAsync(_tenantQc, _userQc, [new KeyPersonInput(KeyPersonRoles.Alternate, null, null, null, null, null, null)]));
        Assert.Null((await _keyPeople.GetAsync(_tenantQc)).Get(KeyPersonRoles.Alternate));
        Assert.NotNull((await _keyPeople.GetAsync(_tenantQc)).Get(KeyPersonRoles.Signer));
    }

    [Fact]
    public async Task Invalid_key_people_are_refused()
    {
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person("boss", "A")]));                                    // unknown role
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "A", code: "no_such_job")]));  // unknown position
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "A", code: "privacy_officer")])); // a Québec position
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.PrivacyOfficer, "A")]));             // a Québec role
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, new string('a', 101))]));    // too long
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "A"), Person(KeyPersonRoles.Signer, "B")]));
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [SameAsSigner(KeyPersonRoles.Alternate), Person(KeyPersonRoles.Signer, "A")]));
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [SameAsSigner(KeyPersonRoles.Complaints)]));                // no signer
        Assert.False(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "A", contact: "a@example.com")]));
        Assert.Empty((await _keyPeople.GetAsync(_tenantOn)).People);

        // The table's own checks hold even without the procedure.
        await using var connection = await Connections.OpenForTenantAsync(_tenantOn);
        await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "INSERT INTO tenant.KeyPerson (TenantId, RoleCode, SameAsRole, FullName, UpdatedByUserId) VALUES (@T, 'alternate', 'signer', NULL, @U)",
            new { T = _tenantOn, U = _userOn }));
        await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "INSERT INTO tenant.KeyPerson (TenantId, RoleCode, FullName, UpdatedByUserId) VALUES (@T, 'owner', N'A', @U)",
            new { T = _tenantOn, U = _userOn }));
    }

    [Fact]
    public async Task Key_people_of_one_business_stay_with_it()
    {
        Assert.True(await _keyPeople.SaveAsync(_tenantQc, _userQc, [Person(KeyPersonRoles.Signer, "Québec Owner", code: "owner")]));

        Assert.Empty((await _keyPeople.GetAsync(_tenantOn)).People);
        await using var connection = await Connections.OpenForTenantAsync(_tenantOn);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.KeyPerson WHERE TenantId = @Q", new { Q = _tenantQc }));
        Assert.Equal(0, await connection.ExecuteAsync("UPDATE tenant.KeyPerson SET FullName = N'Changed' WHERE TenantId = @Q", new { Q = _tenantQc }));

        // The procedure given the other business's id on this connection: reads nothing, writes nothing.
        var read = await connection.QueryAsync<KeyPerson>("tenant.KeyPeople_Get", new { TenantId = _tenantQc }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Empty(read);
        var save = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync("tenant.KeyPeople_Save",
            new { TenantId = _tenantQc, ActorUserId = _userOn, PeopleJson = """[{"role":"signer","fullName":"Planted"}]""" },
            commandType: System.Data.CommandType.StoredProcedure));
        Assert.Equal(50122, save.Number);   // the other business is not even found
        var insert = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(
            "INSERT INTO tenant.KeyPerson (TenantId, RoleCode, FullName, UpdatedByUserId) VALUES (@Q, 'alternate', N'Planted', @U)",
            new { Q = _tenantQc, U = _userOn }));
        Assert.Equal(BlockPredicateError, insert.Number);

        Assert.Equal("Québec Owner", (await _keyPeople.GetAsync(_tenantQc)).Get(KeyPersonRoles.Signer)!.FullName);
    }

    [Fact]
    public async Task Every_policy_form_fills_in_from_key_people_and_a_listed_position_fills_both_languages()
    {
        Assert.True(await _keyPeople.SaveAsync(_tenantOn, _userOn,
        [
            Person(KeyPersonRoles.Signer, "Nadia Côté", code: "owner"),
            SameAsSigner(KeyPersonRoles.Complaints),
            Person(KeyPersonRoles.Alternate, "Luc Roy", code: "manager"),
        ]));
        var people = await _keyPeople.GetAsync(_tenantOn);

        foreach (var code in new[] { "harassment_policy", "violence_policy", "ohs_policy", "disconnect_policy", "monitoring_policy" })
        {
            var template = (await _policies.GetVersionAsync("ON", code))!;
            var prefill = PolicyPrefill.For(template, null, people, "fr");
            Assert.Equal("Nadia Côté", prefill.Values["signed_by_name"]);
            Assert.Equal("Owner", prefill.Values["signed_by_title:en"]);
            Assert.Equal("Personne propriétaire", prefill.Values["signed_by_title:fr"]);
            Assert.Contains("signed_by_title", prefill.FromList);
            Assert.Contains("signed_by_name", prefill.FromKeyPeople);
            Assert.DoesNotContain("signed_by_name", prefill.FromList);
        }

        var harassment = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        var all = PolicyPrefill.For(harassment, null, people, "en");
        Assert.Equal(6, harassment.Fields.Count(f => f.KeyPersonRole is not null));
        Assert.All(harassment.Fields.Where(f => f.KeyPersonRole is not null), f => Assert.Contains(f.FieldCode, all.FromKeyPeople));
        Assert.Equal("Nadia Côté", all.Values["report_to_name"]);       // same person as the signer
        Assert.Equal(("Luc Roy", "Manager", "Gestionnaire"), (all.Values["alternate_name"], all.Values["alternate_title:en"], all.Values["alternate_title:fr"]));

        // A changed answer is no longer "from key people"; the others still are.
        var typed = new Dictionary<string, string?>(all.Values) { ["report_to_name"] = "Someone else" };
        var still = all.StillMatching(typed);
        Assert.DoesNotContain("report_to_name", still.FromKeyPeople);
        Assert.Contains("signed_by_name", still.FromKeyPeople);
    }

    [Fact]
    public async Task Key_people_saved_after_the_latest_adoption_win_older_ones_do_not()
    {
        var template = (await _policies.GetVersionAsync("ON", "harassment_policy"))!;
        Assert.True(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "Old Name", code: "owner")]));
        await using (var connection = await Connections.OpenForTenantAsync(_tenantOn))
            await connection.ExecuteAsync("UPDATE tenant.KeyPerson SET UpdatedUtc = DATEADD(HOUR, -1, SYSUTCDATETIME()) WHERE TenantId = @T", new { T = _tenantOn });

        var adoptedId = await AdoptAsync(_tenantOn, _userOn, "ON", "harassment_policy", f => f.FieldCode == "signed_by_name" ? "Typed In Policy" : "x");
        await using (var connection = await Connections.OpenForTenantAsync(_tenantOn))   // times are kept to the second
            await connection.ExecuteAsync("UPDATE tenant.AdoptedPolicy SET AdoptedUtc = DATEADD(MINUTE, -30, AdoptedUtc) WHERE AdoptedPolicyId = @Id", new { Id = adoptedId });
        var adopted = await _policies.GetLatestAdoptionAsync(_tenantOn, "harassment_policy");

        // Key people older than the adoption: the policy keeps the answer typed in it.
        var older = PolicyPrefill.For(template, adopted, await _keyPeople.GetAsync(_tenantOn), "en");
        Assert.Equal("Typed In Policy", older.Values["signed_by_name"]);
        Assert.DoesNotContain("signed_by_name", older.FromKeyPeople);
        Assert.False((await _policies.ListAsync(_tenantOn)).Single(p => p.TemplateCode == "harassment_policy").NamesChanged);

        // Saved after it: the key person fills the form, and the list says the names changed.
        Assert.True(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "New Name", code: "owner")]));
        var newer = PolicyPrefill.For(template, adopted, await _keyPeople.GetAsync(_tenantOn), "en");
        Assert.Equal("New Name", newer.Values["signed_by_name"]);
        Assert.Equal("x", newer.Values["report_to_name"]);   // no complaints person saved: the adoption's answer
        Assert.True((await _policies.ListAsync(_tenantOn)).Single(p => p.TemplateCode == "harassment_policy").NamesChanged);

        // Saving the same people again changes nothing.
        await AdoptAsync(_tenantOn, _userOn, "ON", "harassment_policy", f => f.FieldCode switch
        {
            "signed_by_name" => "New Name", "signed_by_title" => "Owner", _ => "x",
        });
        Assert.True(await _keyPeople.SaveAsync(_tenantOn, _userOn, [Person(KeyPersonRoles.Signer, "New Name", code: "owner")]));
        var policy = (await _policies.ListAsync(_tenantOn)).Single(p => p.TemplateCode == "harassment_policy");
        Assert.False(policy.NamesChanged);
    }

    [Fact]
    public async Task Adopting_records_when_the_form_was_opened_and_how()
    {
        var opened = DateTime.UtcNow.AddMinutes(-7);
        var id = await AdoptAsync(_tenantOn, _userOn, "ON", "harassment_policy", _ => "x", new AdoptTiming(opened));
        var future = await AdoptAsync(_tenantOn, _userOn, "ON", "harassment_policy", _ => "y", new AdoptTiming(DateTime.UtcNow.AddHours(2)));

        await using var connection = await Connections.OpenForTenantAsync(_tenantOn);
        var row = await connection.QuerySingleAsync<(DateTime? FormOpenedUtc, string? AdoptedVia)>(
            "SELECT FormOpenedUtc, AdoptedVia FROM tenant.AdoptedPolicy WHERE AdoptedPolicyId = @Id", new { Id = id });
        Assert.Equal("form", row.AdoptedVia);
        Assert.True(Math.Abs((row.FormOpenedUtc!.Value - opened).TotalSeconds) < 2);
        Assert.Null(await connection.ExecuteScalarAsync<DateTime?>(
            "SELECT FormOpenedUtc FROM tenant.AdoptedPolicy WHERE AdoptedPolicyId = @Id", new { Id = future }));   // a time in the future is left out
    }

    [Fact]
    public async Task Someone_already_working_here_is_never_a_new_hire()
    {
        var employees = new EmployeeData(Connections);
        var newHires = new NewHireData(Connections);
        var recent = Today.AddDays(-5);
        var existing = (await employees.SaveAsync(_tenantOn, null, "Already Here", null, null, "en", recent, addedAsNewHire: false)).EmployeeId!.Value;
        var hired = (await employees.SaveAsync(_tenantOn, null, "New Hire", null, null, "en", recent, addedAsNewHire: true)).EmployeeId!.Value;
        var noDate = (await employees.SaveAsync(_tenantOn, null, "No Date", null, null, "en", null, addedAsNewHire: false)).EmployeeId!.Value;
        var imported = (await employees.SaveAsync(_tenantOn, null, "Imported", null, null, "en", recent)).EmployeeId!.Value;

        var list = await newHires.ListAsync(_tenantOn);
        Assert.False(NewHireData.IsNewHire(list.Single(h => h.EmployeeId == existing)));
        Assert.True(NewHireData.IsNewHire(list.Single(h => h.EmployeeId == hired)));
        Assert.True(NewHireData.IsNewHire(list.Single(h => h.EmployeeId == imported)));   // not asked: the dates decide, as before
        Assert.DoesNotContain(list, h => h.EmployeeId == noDate);
        var open = await newHires.OpenAsync(_tenantOn, "ON", jobInfoApplies: false);
        Assert.DoesNotContain(open, s => s.Employee.EmployeeId == existing);
        // QT-04: the staff list carries the answer, so the person's page shows no new-hire box for staff added without a date.
        var staff = await employees.ListAsync(_tenantOn);
        Assert.Equal([false, true, false, null], new[] { existing, hired, noDate, imported }.Select(id => staff.Single(e => e.EmployeeId == id).AddedAsNewHire));

        // Editing keeps the answer given when the person was added.
        Assert.Equal(SaveEmployeeStatus.Saved, (await employees.SaveAsync(_tenantOn, existing, "Already Here", null, "Cook", "en", recent)).Status);
        Assert.False(NewHireData.IsNewHire((await newHires.ListAsync(_tenantOn, existing)).Single()));
    }
}

/// <summary>Roadmap #87, slice C: one box in the page's language, the other folded.</summary>
public class FoldedLanguageTests
{
    private static readonly TemplateField Title = new("signed_by_title", 1, "Title", "Poste", null, null, true, 100, null, IsTranslatable: true);
    private static readonly TemplateField Name = new("signed_by_name", 0, "Name", "Nom", null, null, true, 100, null);

    [Fact]
    public void The_other_language_is_folded_unless_it_has_an_answer_or_an_error()
    {
        var empty = new Dictionary<string, string?>();
        Assert.False(PolicyValues.OtherLanguageOpen(Title, empty, "en", hasError: false, fromList: false));
        Assert.True(PolicyValues.OtherLanguageOpen(Title, empty, "en", hasError: true, fromList: false));
        var french = new Dictionary<string, string?> { ["signed_by_title:fr"] = "Gérante" , ["signed_by_title:en"] = "" };
        Assert.True(PolicyValues.OtherLanguageOpen(Title, french, "en", false, false));
        Assert.False(PolicyValues.OtherLanguageOpen(Title, french, "fr", false, false));   // French is the page's language
        Assert.False(PolicyValues.OtherLanguageOpen(Title, french, "en", false, fromList: true));   // from the list: stays folded
        Assert.False(PolicyValues.OtherLanguageOpen(Name, french, "en", true, false));   // one box only
    }

    [Fact]
    public void A_value_in_the_folded_language_is_kept_on_adopt()
    {
        var form = new Dictionary<string, string?> { ["signed_by_title:en"] = "", ["signed_by_title:fr"] = "Personne propriétaire" };
        var saved = PolicyValues.FromForm(Title, form).ToDictionary();
        Assert.Equal("Personne propriétaire", saved["signed_by_title:fr"]);
        Assert.Equal("Personne propriétaire", PolicyValues.Answer(saved!, "signed_by_title", "en"));   // one language is enough
    }

    private static string Web(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine([dir!.FullName, "src", "Complice.Web", .. parts]));
    }

    [Fact]
    public void The_policy_field_shows_one_box_and_folds_the_other()
    {
        var partial = Web("Pages", "App", "_PolicyField.cshtml");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(partial, "<details "));
        Assert.Contains("open=\"@open\"", partial);
        Assert.Contains("PolicyValues.OtherLanguageOpen(", partial);
        Assert.Contains("AddFrenchWording", partial);
        Assert.Contains("AddEnglishWording", partial);
        Assert.DoesNotContain("foreach (var box in boxes)", partial);
    }
}
