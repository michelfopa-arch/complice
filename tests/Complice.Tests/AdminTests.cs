using Complice.Core.Admin;
using Complice.Core.Data;
using Complice.Core.Support;
using Complice.Core.Suggestions;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>The admin page's data (roadmap #17) and the operator connection (AD-23).</summary>
public class AdminTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly AdminData _admin = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email("owner") });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", $"Admin Test 100%_{_suffix[..6]}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM ops.ContactMessage WHERE Email LIKE @Pattern;
            DELETE FROM ops.QuestionSuggestion WHERE Question LIKE '%' + @Suffix + '%';
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Pattern = $"%-{_suffix}@test.complice.local", Suffix = _suffix });
    }

    [Fact]
    public async Task Only_the_operator_connection_sees_every_business()
    {
        var business = Assert.Single(await _admin.BusinessesAsync(Email("owner")));
        Assert.Equal((_tenantId, Email("owner"), "trial", 1, 0, (DateTime?)null),
            (business.TenantId, business.OwnerEmail, business.Access, business.Users, business.Employees, business.ClosedUtc));
        Assert.True((await _admin.OverviewAsync()).Businesses >= 1);

        // The same procedure on an ordinary connection sees no business: Row-Level Security still applies.
        await using var plain = await Connections.OpenAsync();
        Assert.Empty(await plain.QueryAsync("ops.Admin_Businesses", new { Search = Email("owner") }, commandType: System.Data.CommandType.StoredProcedure));
        Assert.Equal(0, await plain.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tenant.Tenant"));
    }

    [Fact]
    public async Task Search_treats_percent_and_underscore_as_plain_text()
    {
        Assert.Single(await _admin.BusinessesAsync($"100%_{_suffix[..6]}"));
        Assert.Empty(await _admin.BusinessesAsync($"100__{_suffix[..6]}"));
    }

    [Fact]
    public async Task A_failed_email_can_be_sent_again_unless_its_content_was_cleared()
    {
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("""
                INSERT ops.EmailOutbox (ToAddress, Subject, HtmlBody, TextBody, Status, FailedAttempts, LastError) VALUES
                    (@Kept, N'Kept', N'<p>x</p>', N'x', 'F', 5, N'SMTP down'),
                    (@Cleared, N'Cleared', NULL, NULL, 'F', 5, N'SMTP down');
                """, new { Kept = Email("kept"), Cleared = Email("cleared") });

        var failed = (await _admin.FailedEmailsAsync(500)).Where(e => e.ToAddress.EndsWith(_suffix + "@test.complice.local")).ToDictionary(e => e.Subject);
        Assert.True(failed["Kept"].CanRetry);
        Assert.False(failed["Cleared"].CanRetry);

        Assert.True(await _admin.RetryEmailAsync(failed["Kept"].EmailOutboxId));
        Assert.False(await _admin.RetryEmailAsync(failed["Cleared"].EmailOutboxId));
        Assert.False(await _admin.RetryEmailAsync(failed["Kept"].EmailOutboxId));
    }

    [Fact]
    public async Task Messages_and_suggestions_change_status()
    {
        await new ContactData(Connections).CreateAsync(new ContactMessage("ON", "en", "bug", Email("visitor"), null, $"It broke {_suffix}"), null);
        var message = (await _admin.MessagesAsync(500)).Single(m => m.Email == Email("visitor"));
        Assert.Equal("N", message.Status);
        Assert.True(await _admin.SetMessageStatusAsync(message.ContactMessageId, "A"));
        Assert.False(await _admin.SetMessageStatusAsync(message.ContactMessageId, "A"));
        await Assert.ThrowsAsync<ArgumentException>(() => _admin.SetMessageStatusAsync(message.ContactMessageId, "X"));

        await new SuggestionData(Connections).CreateAsync("ON", "fr", $"Question {_suffix}", "/fr/guides");
        var suggestion = (await _admin.SuggestionsAsync(500)).Single(s => s.Question.Contains(_suffix));
        Assert.True(await _admin.SetSuggestionStatusAsync(suggestion.QuestionSuggestionId, "P", "/fr/guides/paie-de-vacances"));
        Assert.Equal("/fr/guides/paie-de-vacances", (await _admin.SuggestionsAsync(500)).Single(s => s.Question.Contains(_suffix)).PublishedPath);
        Assert.True(await _admin.SetSuggestionStatusAsync(suggestion.QuestionSuggestionId, "P", "javascript:alert(1)"));
        Assert.Null((await _admin.SuggestionsAsync(500)).Single(s => s.Question.Contains(_suffix)).PublishedPath);
    }

    [Fact]
    public void The_operator_list_ignores_case_and_spaces()
    {
        var options = new OperatorOptions { Emails = [" Owner@Example.com "] };
        Assert.True(options.IsOperator("owner@example.com"));
        Assert.False(options.IsOperator("other@example.com"));
        Assert.False(options.IsOperator(null));
        Assert.False(new OperatorOptions().IsOperator("owner@example.com"));
    }

    private static readonly Func<string, bool> MicrosoftOn = name => name == SignInMethods.Microsoft;
    private static readonly Func<string, bool> NoProvider = _ => false;

    [Fact]
    public void The_admin_page_requires_Microsoft_sign_in_by_default()
    {
        var options = new OperatorOptions { Emails = ["owner@example.com"] };
        Assert.Equal(SignInMethods.Microsoft, options.SignInMethod);
        Assert.Equal(SignInMethods.Microsoft, options.RequiredMethod(MicrosoftOn));

        Assert.True(options.MayOpenAdmin("owner@example.com", SignInMethods.Microsoft, MicrosoftOn));
        Assert.True(options.MayOpenAdmin("OWNER@example.com", "microsoft", MicrosoftOn));
        Assert.False(options.MayOpenAdmin("owner@example.com", SignInMethods.Email, MicrosoftOn));
        Assert.False(options.MayOpenAdmin("owner@example.com", SignInMethods.Google, MicrosoftOn));
        Assert.False(options.MayOpenAdmin("owner@example.com", null, MicrosoftOn));   // a cookie from before the method was kept
        Assert.False(options.MayOpenAdmin("other@example.com", SignInMethods.Microsoft, MicrosoftOn));
        Assert.False(options.RequiredMethodMissing(MicrosoftOn));
    }

    [Fact]
    public void Any_method_is_accepted_when_set_so_or_when_the_required_provider_is_not_configured()
    {
        var any = new OperatorOptions { Emails = ["owner@example.com"], SignInMethod = "any" };
        Assert.Null(any.RequiredMethod(MicrosoftOn));
        Assert.True(any.MayOpenAdmin("owner@example.com", SignInMethods.Email, MicrosoftOn));
        Assert.True(any.MayOpenAdmin("owner@example.com", null, MicrosoftOn));
        Assert.False(any.MayOpenAdmin("other@example.com", SignInMethods.Email, MicrosoftOn));
        Assert.False(any.RequiredMethodMissing(NoProvider));

        // No Microsoft sign-in on this app: the operator is not locked out, and the start-up error says so.
        var unconfigured = new OperatorOptions { Emails = ["owner@example.com"] };
        Assert.Null(unconfigured.RequiredMethod(NoProvider));
        Assert.True(unconfigured.MayOpenAdmin("owner@example.com", SignInMethods.Email, NoProvider));
        Assert.True(unconfigured.RequiredMethodMissing(NoProvider));
        Assert.False(new OperatorOptions().RequiredMethodMissing(NoProvider));   // no operator at all: nothing to say
    }

    [Fact]
    public void The_operator_sign_in_email_says_who_when_how_and_from_where()
    {
        var email = OperatorSignInAlert.Build("owner@example.com", SignInMethods.Email, new DateTime(2026, 12, 14, 15, 4, 0, DateTimeKind.Utc),
            "203.0.113.9", "Mozilla/5.0 <script>", "compliceontario.ca");
        Assert.Equal("[Complice] Operator sign-in (emailed code or link) at 2026-12-14 15:04 UTC", email.Subject);
        foreach (var part in new[] { "owner@example.com", "203.0.113.9", "compliceontario.ca", "Mozilla/5.0" })
        {
            Assert.Contains(part, email.TextBody);
            Assert.Contains(part, email.HtmlBody);
        }
        Assert.DoesNotContain("<script>", email.HtmlBody);
        Assert.Contains("Address: unknown", OperatorSignInAlert.Build("owner@example.com", SignInMethods.Microsoft, DateTime.UtcNow, null, null, null).TextBody);
    }

    [Fact]
    public async Task The_operator_sign_in_email_is_queued_once_to_each_operator_address()
    {
        var operators = new OperatorOptions { Emails = [Email("op1"), $" {Email("op1").ToUpperInvariant()} ", Email("op2"), " "] };
        var queued = await new OperatorEmails(Connections, operators).QueueAsync(
            OperatorSignInAlert.Build(Email("op1"), SignInMethods.Microsoft, DateTime.UtcNow, "203.0.113.9", "test", "localhost"));
        Assert.Equal(2, queued);

        await using var connection = await Connections.OpenAsync();
        var rows = (await connection.QueryAsync<(string ToAddress, string Subject)>(
            "SELECT ToAddress, Subject FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern", new { Pattern = $"%-{_suffix}@test.complice.local" })).ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.StartsWith("[Complice] Operator sign-in (Microsoft)", r.Subject));
        Assert.Equal(0, await new OperatorEmails(Connections, new OperatorOptions()).QueueAsync(
            OperatorSignInAlert.Build("x@example.com", SignInMethods.Email, DateTime.UtcNow, null, null, null)));
    }
}
