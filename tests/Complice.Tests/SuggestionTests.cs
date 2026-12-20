using Complice.Core.Data;
using Complice.Core.Suggestions;
using Dapper;

namespace Complice.Tests;

public class SuggestionTests
{
    [Theory]
    [InlineData("  Do I pay   a sent-home\nemployee? ", "Do I pay a sent-home employee?")]
    [InlineData("Vacances ?   oui", "Vacances ? oui")]
    public void Cleans_questions(string input, string expected)
    {
        Assert.True(SuggestionData.TryClean(input, out var question));
        Assert.Equal(expected, question);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too short")]
    public void Refuses_empty_or_short_questions(string? input) => Assert.False(SuggestionData.TryClean(input, out _));

    [Fact]
    public void Refuses_questions_over_1000_characters() => Assert.False(SuggestionData.TryClean(new string('a', 1001), out _));

    [Theory]
    [InlineData("/en/guides/vacation-pay", "/en/guides/vacation-pay")]
    [InlineData("/fr/news", "/fr/news")]
    [InlineData("https://evil.example/x", null)]
    [InlineData("//evil.example/x", null)]
    [InlineData("/en/guides?x=<script>", null)]
    [InlineData("/", null)]
    [InlineData(null, null)]
    public void Keeps_only_local_paths(string? input, string? expected) => Assert.Equal(expected, SuggestionData.CleanPath(input));
}

/// <summary>ops.QuestionSuggestion_Create against the local database. Rows are marked with a unique word and removed.</summary>
public class SuggestionDatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly SuggestionData _data = new(Connections);
    private readonly string _mark = $"test-{Guid.NewGuid():N}";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("DELETE FROM ops.QuestionSuggestion WHERE Question LIKE '%' + @Mark + '%'; DELETE FROM ops.EmailOutbox WHERE ToAddress LIKE @Mark + '%'", new { Mark = _mark });
    }

    [Fact]
    public async Task Saves_the_question_with_its_page_language_and_province()
    {
        Assert.Equal(SuggestOutcome.Saved, await _data.CreateAsync("ON", "fr", $"Question {_mark}?", "/fr/guides/paie-de-vacances"));
        Assert.Equal(SuggestOutcome.Saved, await _data.CreateAsync("ON", "en", $"Other {_mark}?", "https://elsewhere.example/"));

        await using var connection = await Connections.OpenAsync();
        var rows = (await connection.QueryAsync<(string Culture, string? PagePath, string Status)>(
            "SELECT Culture, PagePath, Status FROM ops.QuestionSuggestion WHERE Question LIKE '%' + @Mark + '%' ORDER BY QuestionSuggestionId",
            new { Mark = _mark })).ToList();
        Assert.Equal([("fr", "/fr/guides/paie-de-vacances", "N"), ("en", null, "N")], rows);
    }

    [Fact]
    public async Task Support_gets_a_notice_with_the_question_until_the_hourly_limit_of_notices()
    {
        var to = $"{_mark}@test.complice.local";
        var notice = SuggestionData.Notice(to, "QC", "fr", $"Dois-je payer <b> {_mark}?", "/fr/guides", "https://complicequebec.ca/");
        Assert.StartsWith("[Complice QC] Suggested question: Dois-je payer", notice.Subject);
        Assert.Contains("&lt;b&gt;", notice.HtmlBody);
        Assert.Contains("https://complicequebec.ca/en/admin#suggestions", notice.TextBody);

        await using var connection = await Connections.OpenAsync();
        async Task<string> SaveAsync(int maxNotices) => await connection.QuerySingleAsync<string>("ops.QuestionSuggestion_Create", new
        {
            JurisdictionCode = "QC", Culture = "fr", Question = $"Avis {_mark}?", NotifyTo = to, notice.Subject, notice.HtmlBody, notice.TextBody,
            MaxPerHour = 1000000, MaxNoticesPerHour = maxNotices,
        }, commandType: System.Data.CommandType.StoredProcedure);
        Assert.Equal("saved", await SaveAsync(1000000));
        Assert.Equal("saved", await SaveAsync(0));

        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @to", new { to }));
        Assert.Equal(2, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM ops.QuestionSuggestion WHERE Question LIKE '%' + @Mark + '%'", new { Mark = _mark }));
    }

    [Fact]
    public async Task Refuses_when_the_hourly_cap_is_reached()
    {
        await using var connection = await Connections.OpenAsync();
        var outcome = await connection.QuerySingleAsync<string>("ops.QuestionSuggestion_Create",
            new { JurisdictionCode = "ON", Culture = "en", Question = $"Capped {_mark}?", MaxPerHour = 0 },
            commandType: System.Data.CommandType.StoredProcedure);
        Assert.Equal("busy", outcome);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM ops.QuestionSuggestion WHERE Question LIKE '%' + @Mark + '%'", new { Mark = _mark }));
    }
}
