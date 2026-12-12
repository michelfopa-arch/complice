using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Tools;
using Dapper;

namespace Complice.Tests;

/// <summary>"Email me this result": ops.ToolEmail_Queue against the local database, with its own address.</summary>
// ops.ToolEmail_Queue deletes old rows like the purge does, so this class is in the purge collection too.
[Collection(RetentionPurge.Collection)]
public class ToolEmailTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly ToolEmailData _data = new(Connections);
    private readonly string _email = $"tool-{Guid.NewGuid():N}@example.com";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            DELETE FROM ops.ToolEmail WHERE EmailHash = @Hash;
            """, new { Email = _email, Hash = ToolEmailData.HashEmail(_email) });
    }

    private Task<ToolEmailOutcome> QueueAsync(string tool = "vacation_pay") =>
        _data.QueueAsync(tool, "ON", "en", new EmailMessage(_email, "Your result", "<p>4%</p>", "4%"));

    [Fact]
    public async Task Queues_a_sensitive_email_and_keeps_only_a_hash_of_the_address()
    {
        Assert.Equal(ToolEmailOutcome.Queued, await QueueAsync());

        await using var connection = await Connections.OpenAsync();
        Assert.True(await connection.ExecuteScalarAsync<bool>(
            "SELECT IsSensitive FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email }));
        var tool = await connection.QuerySingleAsync<string>(
            "SELECT ToolCode FROM ops.ToolEmail WHERE EmailHash = @Hash", new { Hash = ToolEmailData.HashEmail(_email) });
        Assert.Equal("vacation_pay", tool);
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('ops.ToolEmail') AND name LIKE '%Address%'"));
    }

    [Fact]
    public async Task One_address_gets_at_most_three_results_a_day()
    {
        Assert.Equal(ToolEmailOutcome.Queued, await QueueAsync());
        Assert.Equal(ToolEmailOutcome.Queued, await QueueAsync("holiday_pay"));
        Assert.Equal(ToolEmailOutcome.Queued, await QueueAsync("which_rules"));
        Assert.Equal(ToolEmailOutcome.Limited, await QueueAsync());

        await using var connection = await Connections.OpenAsync();
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email }));
    }

    [Fact]
    public async Task Refuses_unknown_tools() =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => QueueAsync("anything"));

    [Fact]
    public void The_hash_depends_on_the_address() =>
        Assert.NotEqual(ToolEmailData.HashEmail("a@example.com"), ToolEmailData.HashEmail("b@example.com"));
}
