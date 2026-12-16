using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Rules;

using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Policies the business wrote itself (roadmap #40), for a new test business each time.</summary>
public class OwnPolicyTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly PolicyData _policies = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync() => await CreateAsync("ON");

    private int _created;

    private async Task CreateAsync(string jurisdiction)
    {
        _created++;
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email($"owner{_created}") });
        var answers = jurisdiction == "QC"
            ? new Dictionary<string, string> { ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no" }
            : new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
            };
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, jurisdiction, "Own Policy Test", "en", answers)).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.OwnPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local" });
    }

    private static OwnPolicyInput English(string body, string? obligationCode = null) =>
        new("Dress code", null, body, null, obligationCode, Today);

    private static ContentHashes Hashes(string text) => new(EmployeeData.HashDocument(text), EmployeeData.HashDocument(text));

    [Theory]
    [InlineData("own-12", 12)]
    [InlineData("own-0", null)]
    [InlineData("own-x", null)]
    [InlineData("harassment_policy", null)]
    [InlineData(null, null)]
    public void A_code_names_an_own_policy_only_with_its_prefix(string? code, int? id) =>
        Assert.Equal(id, OwnPolicies.IdOf(code));

    [Fact]
    public void A_policy_in_one_language_shows_that_language_in_the_other()
    {
        var version = OwnPolicies.AsVersion(3, null, "Dress code", null, "## Rules\n- Closed shoes", null, Today.ToDateTime(TimeOnly.MinValue));

        Assert.True(version.IsOwn);
        Assert.Equal("own-3", version.TemplateCode);
        Assert.Equal(("Dress code", "## Rules\n- Closed shoes"), (version.TitleFr, version.BodyFr));
        Assert.Empty(version.Fields);
        var blocks = TemplateRenderer.Render(version.Body("fr"), new Dictionary<string, string?>(), f => f);
        Assert.Equal([BlockKind.Heading, BlockKind.ListItem], blocks.Select(b => b.Kind));
    }

    [Fact]
    public async Task Saving_adopts_the_text_and_lists_it_with_the_policies_in_force()
    {
        var saved = await _policies.SaveOwnAsync(_tenantId, _userId, null, English("Closed shoes in the warehouse."));
        Assert.Equal(OwnPolicySaveStatus.Saved, saved.Status);
        var code = OwnPolicies.Code(saved.OwnPolicyId!.Value);

        var own = Assert.Single(await _policies.ListOwnAsync(_tenantId));
        Assert.Equal(("Dress code", "Dress code"), (own.Title("en"), own.Title("fr")));
        var inForce = Assert.Single(await _policies.InForceAsync(_tenantId), p => p.IsOwn);
        Assert.Equal((code, own.AdoptedPolicyId), (inForce.TemplateCode, inForce.AdoptedPolicyId));

        var latest = (await _policies.GetLatestAdoptionAsync(_tenantId, code))!;
        Assert.Equal(("Closed shoes in the warehouse.", (int?)null), (latest.BodyEn, latest.TemplateVersionId));
        var version = (await _policies.VersionOfAsync("ON", code, latest))!;
        Assert.Equal("Closed shoes in the warehouse.", version.Body("fr"));

        // Saving again adds an adoption; the newest one is in force.
        var again = await _policies.SaveOwnAsync(_tenantId, _userId, saved.OwnPolicyId, English("Closed shoes everywhere."));
        Assert.Equal(saved.OwnPolicyId, again.OwnPolicyId);
        Assert.Equal("Closed shoes everywhere.", (await _policies.GetLatestAdoptionAsync(_tenantId, code))!.BodyEn);
        Assert.Single(await _policies.ListOwnAsync(_tenantId));

        // Templates are not affected, and an own policy counts in the first-run checklist.
        Assert.All(await _policies.ListAsync(_tenantId), p => Assert.Null(p.AdoptedPolicyId));
        var checklist = (await new ChecklistData(Connections).GetAsync(_tenantId))!;
        Assert.Equal((1, code), (checklist.PoliciesAdopted, checklist.FirstTemplateCode));
    }

    [Fact]
    public async Task Text_must_be_complete_in_one_language_and_the_date_not_in_the_future()
    {
        Assert.Equal(OwnPolicySaveStatus.TextMissing, (await _policies.SaveOwnAsync(_tenantId, _userId, null, new("Title", null, null, null, null, Today))).Status);
        Assert.Equal(OwnPolicySaveStatus.TextMissing, (await _policies.SaveOwnAsync(_tenantId, _userId, null, new("Title", "Titre", "Text", "  ", null, Today))).Status);
        Assert.Equal(OwnPolicySaveStatus.TextMissing, (await _policies.SaveOwnAsync(_tenantId, _userId, null, new(null, "Titre", "Text", null, null, Today))).Status);
        Assert.Equal(OwnPolicySaveStatus.InvalidDate, (await _policies.SaveOwnAsync(_tenantId, _userId, null, English("x") with { AdoptedOn = Today.AddDays(1) })).Status);
        Assert.Equal(OwnPolicySaveStatus.ObligationInvalid, (await _policies.SaveOwnAsync(_tenantId, _userId, null, English("x", "not_an_obligation"))).Status);
        Assert.Equal(OwnPolicySaveStatus.NotFound, (await _policies.SaveOwnAsync(_tenantId, _userId, int.MaxValue, English("x"))).Status);
        Assert.Empty(await _policies.ListOwnAsync(_tenantId));
    }

    [Fact]
    public async Task In_Quebec_the_French_version_is_required()
    {
        await DisposeAsync();
        await CreateAsync("QC");

        Assert.Equal(OwnPolicySaveStatus.TextMissing, (await _policies.SaveOwnAsync(_tenantId, _userId, null, English("Closed shoes."))).Status);
        Assert.Equal(OwnPolicySaveStatus.Saved, (await _policies.SaveOwnAsync(_tenantId, _userId, null,
            new(null, "Tenue vestimentaire", null, "Souliers fermés.", null, Today))).Status);
    }

    [Fact]
    public async Task On_the_free_plan_an_own_policy_cannot_be_saved()
    {
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId", new { TenantId = _tenantId });

        Assert.Equal(OwnPolicySaveStatus.PlanRequired, (await _policies.SaveOwnAsync(_tenantId, _userId, null, English("x"))).Status);
    }

    [Fact]
    public async Task Replacing_a_template_marks_its_obligation_done()
    {
        var saved = await _policies.SaveOwnAsync(_tenantId, _userId, null, English("Our harassment policy.", "harassment_policy"));

        Assert.Equal(OwnPolicySaveStatus.Saved, saved.Status);
        var obligation = Assert.Single(await new ObligationData(Connections).ForTenantAsync(_tenantId), o => o.ObligationCode == "harassment_policy");
        Assert.Equal(ObligationStatus.Done, obligation.Status);
        Assert.Equal("harassment_policy", Assert.Single(await _policies.ListOwnAsync(_tenantId)).ObligationCode);
    }

    [Fact]
    public async Task Employees_sign_it_by_link_and_keep_their_signature_while_the_wording_stays()
    {
        var saved = await _policies.SaveOwnAsync(_tenantId, _userId, null, English("Version one."), Hashes("one"));
        var code = OwnPolicies.Code(saved.OwnPolicyId!.Value);
        var employee = (await _employees.SaveAsync(_tenantId, null, "Ana", Email("ana"), null, "en")).EmployeeId!.Value;
        var adoptedPolicyId = (await _policies.GetLatestAdoptionAsync(_tenantId, code))!.AdoptedPolicyId;

        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(1, await _employees.RequestSignaturesAsync(_tenantId, _userId, adoptedPolicyId,
            [new SignatureRequest(employee, token, "Sign", "<p>link</p>", "link")]));
        var policy = Assert.Single((await _employees.GetSigningBundleAsync(token))!.Pending);
        Assert.Equal((code, saved.OwnPolicyId, "Version one.", true), (policy.TemplateCode, policy.OwnPolicyId, policy.BodyEn, policy.IsInForce));

        // No quiz for an own policy.
        Assert.Equal(SignStatus.Signed, await _employees.SignAsync(_tenantId, token, "Ana", "en", "Version one.", null, null, adoptedPolicyId: adoptedPolicyId));
        Assert.NotNull(Assert.Single((await _employees.SignaturesForPolicyAsync(_tenantId, code)).Employees).SignedUtc);

        // Same wording saved again: the signature still counts. New wording: a new signature is needed.
        await _policies.SaveOwnAsync(_tenantId, _userId, saved.OwnPolicyId, English("Version one."), Hashes("one"));
        Assert.NotNull(Assert.Single((await _employees.SignaturesForPolicyAsync(_tenantId, code)).Employees).SignedUtc);
        await _policies.SaveOwnAsync(_tenantId, _userId, saved.OwnPolicyId, English("Version two."), Hashes("two"));
        Assert.Null(Assert.Single((await _employees.SignaturesForPolicyAsync(_tenantId, code)).Employees).SignedUtc);
        Assert.Equal(new SignatureSummary(1, 0), await _employees.SummaryAsync(_tenantId));
    }

    [Fact]
    public async Task A_removed_policy_leaves_the_policies_in_force()
    {
        var saved = await _policies.SaveOwnAsync(_tenantId, _userId, null, English("x"));
        var id = saved.OwnPolicyId!.Value;

        Assert.True(await _policies.RemoveOwnAsync(_tenantId, _userId, id));
        Assert.False(await _policies.RemoveOwnAsync(_tenantId, _userId, id));

        Assert.Empty(await _policies.ListOwnAsync(_tenantId));
        Assert.Empty(await _policies.InForceAsync(_tenantId));
        Assert.Null(await _policies.GetLatestAdoptionAsync(_tenantId, OwnPolicies.Code(id)));
        Assert.Equal(OwnPolicySaveStatus.NotFound, (await _policies.SaveOwnAsync(_tenantId, _userId, id, English("y"))).Status);
    }

    [Fact]
    public async Task Another_business_cannot_see_or_change_it()
    {
        var saved = await _policies.SaveOwnAsync(_tenantId, _userId, null, English("x"));
        var mine = (_tenantId, _userId);

        await CreateAsync("ON");
        var other = (_tenantId, _userId);
        try
        {
            Assert.Null(await _policies.GetLatestAdoptionAsync(other._tenantId, OwnPolicies.Code(saved.OwnPolicyId!.Value)));
            Assert.False(await _policies.RemoveOwnAsync(other._tenantId, other._userId, saved.OwnPolicyId.Value));
            Assert.Equal(OwnPolicySaveStatus.NotFound, (await _policies.SaveOwnAsync(other._tenantId, other._userId, saved.OwnPolicyId, English("y"))).Status);
        }
        finally
        {
            await DisposeAsync();
            (_tenantId, _userId) = mine;
        }
        Assert.Single(await _policies.ListOwnAsync(_tenantId));
    }
}
