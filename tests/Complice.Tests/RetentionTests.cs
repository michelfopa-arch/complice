using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Tests;

/// <summary>ops.Retention_Purge against the local database: old personal data goes, recent data and confirmed subscribers stay.</summary>
// Every class that runs ops.Retention_Purge is in this collection: they run one after another, so one purge never
// deletes rows another test is about to count.
[Collection(RetentionPurge.Collection)]
public class RetentionTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly string _tag = Guid.NewGuid().ToString("N");
    private string Email(string kind) => $"retention-{kind}-{_tag}@example.com";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Like; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM news.Subscriber WHERE Email LIKE @Like;
            DELETE FROM ops.ToolEmail WHERE ToolCode = @Tool;
            """, new { Like = $"retention-%-{_tag}@example.com", Tool = Tool });
    }

    private string Tool => "rt" + _tag[..20];

    [Fact]
    public async Task Purge_deletes_only_what_is_past_its_retention_period()
    {
        await using (var connection = await Connections.OpenAsync())
        {
            await connection.ExecuteAsync("""
                -- The waiting email is scheduled a year ahead so that a running app's email sender, which shares this
                    -- database, cannot send it during the test (it would then be an old sent email, rightly purged).
                    INSERT ops.EmailOutbox (ToAddress, Subject, Status, CreatedUtc, NextAttemptUtc) VALUES
                    (@OldSent, N'x', 'S', DATEADD(DAY, -91, SYSUTCDATETIME()), SYSUTCDATETIME()),
                    (@OldFailed, N'x', 'F', DATEADD(DAY, -91, SYSUTCDATETIME()), SYSUTCDATETIME()),
                    (@OldPending, N'x', 'P', DATEADD(DAY, -91, SYSUTCDATETIME()), DATEADD(YEAR, 1, SYSUTCDATETIME())),
                    (@RecentSent, N'x', 'S', DATEADD(DAY, -10, SYSUTCDATETIME()), SYSUTCDATETIME());
                INSERT news.Subscriber (Email, JurisdictionCode, Culture, Status, ConsentText, RequestedUtc) VALUES
                    (@OldRequest, 'ON', 'en', 'P', N'consent', DATEADD(DAY, -31, SYSUTCDATETIME())),
                    (@RecentRequest, 'ON', 'en', 'P', N'consent', DATEADD(DAY, -5, SYSUTCDATETIME())),
                    (@OldConfirmed, 'ON', 'en', 'C', N'consent', DATEADD(DAY, -400, SYSUTCDATETIME()));
                INSERT ops.ToolEmail (EmailHash, ToolCode, JurisdictionCode, Culture, CreatedUtc) VALUES
                    (0x01, @Tool, 'ON', 'en', DATEADD(DAY, -31, SYSUTCDATETIME())),
                    (0x02, @Tool, 'ON', 'en', DATEADD(DAY, -2, SYSUTCDATETIME()));
                """, new
            {
                OldSent = Email("oldsent"), OldFailed = Email("oldfailed"), OldPending = Email("oldpending"), RecentSent = Email("recentsent"),
                OldRequest = Email("oldrequest"), RecentRequest = Email("recentrequest"), OldConfirmed = Email("oldconfirmed"), Tool,
            });
        }

        var result = await new RetentionData(Connections).PurgeAsync();
        Assert.True(result.Emails >= 2);
        Assert.True(result.NewsletterRequests >= 1);
        Assert.True(result.ToolEmails >= 1);

        await using var check = await Connections.OpenAsync();
        var outbox = (await check.QueryAsync<string>("SELECT ToAddress FROM ops.EmailOutbox WHERE ToAddress LIKE @Like",
            new { Like = $"retention-%-{_tag}@example.com" })).ToHashSet();
        Assert.Equal(new HashSet<string> { Email("oldpending"), Email("recentsent") }, outbox);

        var subscribers = (await check.QueryAsync<string>("SELECT Email FROM news.Subscriber WHERE Email LIKE @Like",
            new { Like = $"retention-%-{_tag}@example.com" })).ToHashSet();
        Assert.Equal(new HashSet<string> { Email("recentrequest"), Email("oldconfirmed") }, subscribers);

        Assert.Equal(1, await check.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.ToolEmail WHERE ToolCode = @Tool", new { Tool }));
    }

    [Fact]
    public async Task Purge_can_run_twice()
    {
        var data = new RetentionData(Connections);
        await data.PurgeAsync();
        var second = await data.PurgeAsync();
        Assert.Equal(0, second.ToolEmails + second.NewsletterRequests);
    }
}
