using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Support;
using Dapper;

namespace Complice.Tests;

/// <summary>The help page's contact form (roadmap #15): ops.ContactMessage_Create against the local database.</summary>
// Every class that runs ops.Retention_Purge is in this collection: they run one after another, so one purge never
// deletes rows another test is about to count.
[Collection(RetentionPurge.Collection)]
public class ContactTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly ContactData _contact = new(Connections);
    private readonly string _email = $"contact-{Guid.NewGuid():N}@example.com";
    private readonly string _support = $"support-{Guid.NewGuid():N}@example.com";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.ContactMessage WHERE Email = @Email;
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Support;
            """, new { Email = _email, Support = _support });
    }

    private ContactMessage Message(string topic = "billing") =>
        new("ON", "fr", topic, _email, "Sam", "Comment changer ma carte?", "/fr/help");

    private async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<T>(sql, new { Email = _email, Support = _support });
    }

    [Fact]
    public async Task Saves_the_message_and_notifies_the_support_address_only()
    {
        Assert.Equal(ContactOutcome.Saved, await _contact.CreateAsync(Message(), new EmailMessage(_support, "New message", "<p>x</p>", "x")));

        Assert.Equal("billing|fr|ON|Sam|N|/fr/help", await ScalarAsync<string>(
            "SELECT Topic + '|' + Culture + '|' + JurisdictionCode + '|' + Name + '|' + Status + '|' + PagePath FROM ops.ContactMessage WHERE Email = @Email"));
        Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Support"));
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Email"));
    }

    [Fact]
    public async Task One_address_sends_at_most_five_a_day()
    {
        for (var i = 0; i < 5; i++) Assert.Equal(ContactOutcome.Saved, await _contact.CreateAsync(Message(), null));
        Assert.Equal(ContactOutcome.Limited, await _contact.CreateAsync(Message(), null));
        Assert.Equal(5, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.ContactMessage WHERE Email = @Email"));
    }

    [Fact]
    public async Task Refuses_unknown_topics_and_drops_unsafe_paths()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _contact.CreateAsync(Message("spam"), null));
        await _contact.CreateAsync(Message() with { PagePath = "https://evil.example" }, null);
        Assert.Null(await ScalarAsync<string?>("SELECT PagePath FROM ops.ContactMessage WHERE Email = @Email"));
    }

    [Fact]
    public async Task Keeps_a_valid_error_reference_and_the_rule_topic()
    {
        await _contact.CreateAsync(Message("rule") with { Reference = " e-7f3a2c " }, null);
        await _contact.CreateAsync(Message() with { Reference = "not a code" }, null);
        await using var connection = await Connections.OpenAsync();
        var rows = (await connection.QueryAsync<(string Topic, string? Reference)>(
            "SELECT Topic, Reference FROM ops.ContactMessage WHERE Email = @Email ORDER BY ContactMessageId", new { Email = _email })).ToList();
        Assert.Equal([("rule", "E-7F3A2C"), ("billing", null)], rows);
    }

    [Fact]
    public async Task Messages_older_than_a_year_are_purged()
    {
        await _contact.CreateAsync(Message(), null);
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE ops.ContactMessage SET CreatedUtc = DATEADD(DAY, -366, SYSUTCDATETIME()) WHERE Email = @Email", new { Email = _email });

        Assert.True((await new RetentionData(Connections).PurgeAsync()).ContactMessages >= 1);
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.ContactMessage WHERE Email = @Email"));
    }

    [Theory]
    [InlineData("  Hello,\r\n\r\n\r\n\r\n  my code never came.  ", true, "Hello,\n\nmy code never came.")]
    [InlineData("too short", false, "too short")]
    public void Cleans_messages(string input, bool ok, string expected)
    {
        Assert.Equal(ok, ContactData.TryCleanMessage(input, out var message));
        Assert.Equal(expected, message);
    }

    [Fact]
    public void Cleans_names()
    {
        Assert.Null(ContactData.CleanName("   "));
        Assert.Equal("Sam Roy", ContactData.CleanName("  Sam   Roy "));
        Assert.Equal(ContactData.MaxNameLength, ContactData.CleanName(new string('a', 300))!.Length);
    }
}
