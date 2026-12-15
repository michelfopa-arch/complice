using Complice.Core.Data;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Business setup procedures against the local database. Each test uses its own new user.</summary>
public class BusinessDatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly BusinessData _business = new(Connections);
    private readonly string _email = $"test-{Guid.NewGuid():N}@test.complice.local";
    private int _userId;

    private static readonly Dictionary<string, string> AllAnswers = new()
    {
        ["all_in_province"] = "yes",
        ["headcount"] = "n25_49",
        ["sector"] = "retail",
        ["unionized"] = "no",
        ["ai_hiring"] = "yes",
        ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _email });
    }

    /// <summary>Removes this test's user and business. Row-Level Security needs the tenant named to delete its rows.</summary>
    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        var tenantId = await connection.QuerySingleOrDefaultAsync<int?>(
            "SELECT TenantId FROM auth.AppUser WHERE UserId = @UserId", new { UserId = _userId });
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = tenantId });
    }

    [Fact]
    public async Task Ontario_has_the_setup_questions_with_options_in_both_languages()
    {
        var questions = await _business.ListQuestionsAsync("ON");

        Assert.Equal(ProfileQuestionCodes.AllInProvince, questions[0].QuestionCode);
        Assert.Contains(questions, q => q.QuestionCode == "headcount");
        Assert.All(questions, q =>
        {
            Assert.NotEmpty(q.Options);
            Assert.False(string.IsNullOrWhiteSpace(q.TextFr));
            Assert.All(q.Options, o => Assert.False(string.IsNullOrWhiteSpace(o.LabelFr)));
        });
        Assert.Equal(AllAnswers.Keys.Order(), questions.Select(q => q.QuestionCode).Order());
    }

    [Fact]
    public async Task A_province_that_is_not_open_has_no_questions() =>
        Assert.Empty(await _business.ListQuestionsAsync("BC"));

    [Fact]
    public async Task Creating_a_business_links_the_user_and_saves_the_answers()
    {
        var result = await _business.CreateAsync(_userId, "ON", "  Boutique Test  ", "fr", AllAnswers);

        Assert.Equal(CreateBusinessStatus.Created, result.Status);
        var tenantId = Assert.IsType<int>(result.User!.TenantId);

        var profile = await _business.GetAsync(tenantId);
        Assert.NotNull(profile);
        Assert.Equal("Boutique Test", profile!.LegalName);
        Assert.Equal("fr", profile.PreferredCulture);
        Assert.Equal("Ontario", profile.JurisdictionNameFr);
        Assert.Equal(AllAnswers, profile.Answers);
        Assert.True(profile.AllEmployeesInJurisdiction);
    }

    [Fact]
    public async Task A_user_can_have_only_one_business()
    {
        await _business.CreateAsync(_userId, "ON", "First", "en", AllAnswers);

        var second = await _business.CreateAsync(_userId, "ON", "Second", "en", AllAnswers);

        Assert.Equal(CreateBusinessStatus.UserHasBusiness, second.Status);
    }

    [Fact]
    public async Task A_missing_or_invalid_answer_creates_nothing()
    {
        var missing = AllAnswers.Where(a => a.Key != "sector").ToDictionary();
        Assert.Equal(CreateBusinessStatus.Incomplete, (await _business.CreateAsync(_userId, "ON", "Test", "en", missing)).Status);

        var invalid = new Dictionary<string, string>(AllAnswers) { ["headcount"] = "lots" };
        Assert.Equal(CreateBusinessStatus.Incomplete, (await _business.CreateAsync(_userId, "ON", "Test", "en", invalid)).Status);

        Assert.Equal(CreateBusinessStatus.NameRequired, (await _business.CreateAsync(_userId, "ON", "   ", "en", AllAnswers)).Status);
        Assert.Equal(CreateBusinessStatus.JurisdictionNotOpen, (await _business.CreateAsync(_userId, "BC", "Test", "en", AllAnswers)).Status);

        await using var connection = await Connections.OpenAsync();
        Assert.Null(await connection.QuerySingleAsync<int?>("SELECT TenantId FROM auth.AppUser WHERE UserId = @UserId", new { UserId = _userId }));
    }

    [Fact]
    public async Task Saving_changes_the_name_and_answers()
    {
        var tenantId = (await _business.CreateAsync(_userId, "ON", "Old name", "en", AllAnswers)).User!.TenantId!.Value;

        var changed = new Dictionary<string, string>(AllAnswers) { ["all_in_province"] = "no", ["headcount"] = "n50_99" };
        Assert.Equal(SaveBusinessStatus.Saved, await _business.SaveAsync(tenantId, _userId, "New name", changed));

        var profile = await _business.GetAsync(tenantId);
        Assert.Equal("New name", profile!.LegalName);
        Assert.Equal("n50_99", profile.Answers["headcount"]);
        Assert.False(profile.AllEmployeesInJurisdiction);
    }

    [Fact]
    public async Task Another_tenant_cannot_read_or_change_the_business()
    {
        var tenantId = (await _business.CreateAsync(_userId, "ON", "Private", "en", AllAnswers)).User!.TenantId!.Value;

        // Tenant 1's connection asks for this tenant's rows: Row-Level Security hides them.
        await using var connection = await Connections.OpenForTenantAsync(1);
        using var results = await connection.QueryMultipleAsync(
            "tenant.TenantProfile_Get", new { TenantId = tenantId }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Empty(await results.ReadAsync());
        Assert.Empty(await results.ReadAsync());

        var refused = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => connection.ExecuteAsync(
            "tenant.TenantProfile_Save",
            new { TenantId = tenantId, ActorUserId = _userId, LegalName = "Hacked", AnswersJson = "[]" },
            commandType: System.Data.CommandType.StoredProcedure));
        Assert.Equal(50024, refused.Number);
        Assert.Equal("Private", (await _business.GetAsync(tenantId))!.LegalName);
    }
}
