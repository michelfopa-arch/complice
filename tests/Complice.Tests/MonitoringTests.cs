using System.Data;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Monitoring;
using Complice.Core.Policies;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace Complice.Tests;

/// <summary>Usage counts and the error log with its alert email (roadmap #19).</summary>
// Every class that runs ops.Retention_Purge is in this collection: they run one after another, so one purge never
// deletes rows another test is about to count.
[Collection(RetentionPurge.Collection)]
public class MonitoringTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly string _suffix = Guid.NewGuid().ToString("N");

    // ---- Usage counts -------------------------------------------------------------------------------------------

    /// <summary>Today's count, read with locks held until the transaction ends, so parallel tests cannot change it meanwhile.</summary>
    private static Task<int> CountAsync(SqlConnection connection, SqlTransaction tx, string eventCode, string detail = "") =>
        connection.ExecuteScalarAsync<int>("""
            SELECT ISNULL(SUM([Count]), 0) FROM ops.UsageDaily WITH (UPDLOCK, HOLDLOCK)
            WHERE [Day] = rules.fn_Today() AND JurisdictionCode = 'ON' AND EventCode = @EventCode AND Detail = @Detail
            """, new { EventCode = eventCode, Detail = detail }, tx);

    private static Task ProcAsync(SqlConnection connection, SqlTransaction tx, string name, object parameters) =>
        connection.ExecuteAsync(name, parameters, tx, commandType: CommandType.StoredProcedure);

    [Fact]
    public async Task Counts_add_up_per_day_event_and_detail()
    {
        var code = $"test.{_suffix[..20]}";
        await using var connection = (SqlConnection)await Connections.OpenAsync();
        await using var tx = connection.BeginTransaction();

        await ProcAsync(connection, tx, "ops.Usage_Count", new { EventCode = code, JurisdictionCode = "ON", Detail = "a" });
        await ProcAsync(connection, tx, "ops.Usage_Count", new { EventCode = code, JurisdictionCode = "ON", Detail = "a", Count = 2 });
        await ProcAsync(connection, tx, "ops.Usage_Count", new { EventCode = code, JurisdictionCode = "ON", Detail = (string?)null });
        var today = await connection.ExecuteScalarAsync<DateTime>("SELECT CAST(rules.fn_Today() AS DATETIME2)", transaction: tx);
        var json = $$"""
            [{"day":"{{today:yyyy-MM-dd}}","j":"ON","e":"{{code}}","d":"a","n":4},
             {"day":"{{today:yyyy-MM-dd}}","j":"ON","e":"{{code}}","d":"b","n":1},
             {"day":"{{today:yyyy-MM-dd}}","j":"ON","e":"{{code}}","d":"b","n":1},
             {"day":"{{today.AddDays(-10):yyyy-MM-dd}}","j":"ON","e":"{{code}}","d":"b","n":5},
             {"day":"{{today:yyyy-MM-dd}}","j":"ON","e":"{{code}}","d":"c","n":0}]
            """;
        await ProcAsync(connection, tx, "ops.Usage_AddBatch", new { ItemsJson = json });

        Assert.Equal((7, 2, 1, 0), (await CountAsync(connection, tx, code, "a"), await CountAsync(connection, tx, code, "b"),
            await CountAsync(connection, tx, code), await CountAsync(connection, tx, code, "c")));

        var rows = (await connection.QueryAsync<UsageRow>("ops.Admin_Usage", transaction: tx, commandType: CommandType.StoredProcedure))
            .Where(r => r.EventCode == code).ToDictionary(r => r.Detail);
        Assert.Equal(new UsageRow(code, "b", 2, 2, 7, 7), rows["b"]);
        Assert.Equal(new UsageRow(code, "a", 7, 7, 7, 7), rows["a"]);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task Creating_a_business_adopting_and_subscribing_are_counted_in_their_procedures()
    {
        var template = (await new PolicyData(Connections).GetVersionAsync("ON", "harassment_policy"))!;
        var values = System.Text.Json.JsonSerializer.Serialize(template.Fields.ToDictionary(f => f.FieldCode, _ => "x"));
        await using var connection = (SqlConnection)await Connections.OpenAsync();
        await using var tx = connection.BeginTransaction();
        var before = (Created: await CountAsync(connection, tx, "account.created"),
                      Adopted: await CountAsync(connection, tx, "policy.adopted", "harassment_policy"),
                      Updated: await CountAsync(connection, tx, "policy.updated", "harassment_policy"),
                      Started: await CountAsync(connection, tx, "subscription.started", "plus"),
                      Canceled: await CountAsync(connection, tx, "subscription.canceled", "plus"));

        var userId = await connection.QuerySingleAsync<int>("INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)",
            new { Email = $"usage-{_suffix}@test.complice.local" }, tx);
        int tenantId = (await connection.QuerySingleAsync("tenant.Tenant_Create", new
        {
            UserId = userId, JurisdictionCode = "ON", LegalName = "Usage Test", PreferredCulture = "en",
            AnswersJson = """[{"q":"all_in_province","o":"yes"},{"q":"headcount","o":"n6_9"},{"q":"sector","o":"retail"},{"q":"unionized","o":"no"},{"q":"ai_hiring","o":"no"},{"q":"vehicles_equipment","o":"no"},{"q":"subcontractors","o":"no"}]""",
        }, tx, commandType: CommandType.StoredProcedure)).TenantId;
        await connection.ExecuteAsync("EXEC sp_set_session_context N'TenantId', @TenantId", new { TenantId = tenantId }, tx);

        // The second adoption changes an answer: the same answers again at once are a double click, not an update (LR3-01).
        foreach (var answers in new[] { values, values.Replace("\"x\"", "\"y\"") })
            await ProcAsync(connection, tx, "tenant.Policy_Adopt", new
            {
                TenantId = tenantId, ActorUserId = userId, template.TemplateVersionId, ValuesJson = answers,
                AdoptedOn = await connection.ExecuteScalarAsync<DateTime>("SELECT CAST(rules.fn_Today() AS DATETIME2)", transaction: tx),
            });

        var at = DateTime.UtcNow.AddMinutes(-10);
        foreach (var (n, status) in new[] { (1, "active"), (2, "past_due"), (3, "active"), (4, "canceled"), (5, "canceled") })
            await ProcAsync(connection, tx, "billing.StripeEvent_Apply", new
            {
                EventId = $"evt_{_suffix}_{n}", EventType = "customer.subscription.updated", EventCreatedUtc = at.AddMinutes(n),
                TenantId = tenantId, StripeCustomerId = $"cus_{_suffix}", StripeSubscriptionId = $"sub_{_suffix}",
                PlanCode = "plus", Status = status, CurrentPeriodEndUtc = at.AddDays(30), CancelAtPeriodEnd = false,
            });

        Assert.Equal((before.Created + 1, before.Adopted + 1, before.Updated + 1, before.Started + 1, before.Canceled + 1),
            (await CountAsync(connection, tx, "account.created"),
             await CountAsync(connection, tx, "policy.adopted", "harassment_policy"),
             await CountAsync(connection, tx, "policy.updated", "harassment_policy"),
             await CountAsync(connection, tx, "subscription.started", "plus"),
             await CountAsync(connection, tx, "subscription.canceled", "plus")));
        await tx.RollbackAsync();
    }

    [Fact]
    public void The_counter_keeps_counts_until_drained_and_takes_back_what_could_not_be_saved()
    {
        var counter = new UsageCounter();
        counter.Count(UsageCounter.ToolUsed, "ON", "holiday_pay");
        counter.Count(UsageCounter.ToolUsed, "ON", "holiday_pay");
        counter.Count(UsageCounter.ToolUsed, "ON", "vacation_pay");
        var first = counter.Drain();
        Assert.Equal(3, first.Sum(i => i.Count));
        Assert.Equal(2, first.Single(i => i.Detail == "holiday_pay").Count);
        Assert.Empty(counter.Drain());

        counter.Restore(first);
        counter.Count(UsageCounter.ToolUsed, "ON", "holiday_pay");
        Assert.Equal(3, counter.Drain().Single(i => i.Detail == "holiday_pay").Count);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0 Safari/537.36", false)]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", true)]
    [InlineData("Mozilla/5.0 (compatible; bingbot/2.0)", true)]
    [InlineData("curl/8.5.0", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    public void Robots_are_not_counted(string? userAgent, bool robot) => Assert.Equal(robot, UsageCounter.IsRobot(userAgent));

    // ---- Error log ----------------------------------------------------------------------------------------------

    [Fact]
    public void The_same_error_with_other_values_is_one_kind_of_error()
    {
        var a = ErrorLogEntry.From("Complice.Web.X", Values("Order {Id} failed", ("Id", 12)), null, "Order 12 failed", "/en/app", DateTime.UtcNow);
        var b = ErrorLogEntry.From("Complice.Web.X", Values("Order {Id} failed", ("Id", 99)), null, "Order 99 failed", "/en/app", DateTime.UtcNow);
        var other = ErrorLogEntry.From("Complice.Web.Y", Values("Order {Id} failed", ("Id", 12)), null, "Order 12 failed", null, DateTime.UtcNow);
        Assert.Equal(a.Fingerprint, b.Fingerprint);
        Assert.NotEqual(a.Fingerprint, other.Fingerprint);

        // Without a template, numbers are left out of the comparison.
        var c = ErrorLogEntry.From("S", "plain", null, "Timeout after 30 s on 4", null, DateTime.UtcNow);
        var d = ErrorLogEntry.From("S", "plain", null, "Timeout after 31 s on 5", null, DateTime.UtcNow);
        Assert.Equal(c.Fingerprint, d.Fingerprint);
    }

    [Fact]
    public void An_exception_adds_its_type_its_message_and_the_stack()
    {
        Exception thrown;
        try { throw new InvalidOperationException("outer", new TimeoutException("The database did not answer")); }
        catch (Exception ex) { thrown = ex; }

        var entry = ErrorLogEntry.From("Complice.Web.Pages.App.IndexModel", Values("Page failed"), thrown, "Page failed", "/en/app", DateTime.UtcNow);
        Assert.Equal("System.TimeoutException", entry.ExceptionType);
        Assert.Equal("Page failed The database did not answer", entry.Message);
        Assert.Contains("InvalidOperationException: outer", entry.Detail);
        Assert.Equal("/en/app", entry.RequestPath);
    }

    [Fact]
    public void Errors_logged_anywhere_reach_the_queue_but_warnings_do_not()
    {
        var queue = new ErrorQueue();
        using var factory = LoggerFactory.Create(b => b.AddProvider(new ErrorLogProvider(queue)));
        var logger = factory.CreateLogger("Complice.Test");
        logger.LogWarning("Only a warning");
        logger.LogError(new InvalidOperationException("boom"), "Job {Name} failed", "retention");
        using (logger.BeginScope(new Dictionary<string, object?> { ["RequestPath"] = "/fr/aide" }))
            logger.LogCritical("Down");

        var entries = queue.Drain();
        Assert.Equal(2, entries.Count);
        Assert.Equal(("Complice.Test", "System.InvalidOperationException", "Job retention failed boom", "Job {Name} failed"),
            (entries[0].Source, entries[0].ExceptionType, entries[0].Message, entries[0].Template));
        Assert.Equal("/fr/aide", entries[1].RequestPath);
    }

    [Fact]
    public void A_full_queue_drops_new_errors_instead_of_growing()
    {
        var queue = new ErrorQueue();
        for (var i = 0; i < ErrorQueue.Capacity + 50; i++)
            queue.Add(new ErrorEntry("S", null, $"m{i}", null, null, null, null, DateTime.UtcNow));
        Assert.Equal(ErrorQueue.Capacity, queue.Drain(int.MaxValue).Count);
    }

    [Fact]
    public async Task Errors_are_grouped_alerted_once_an_hour_and_reopen_after_being_fixed()
    {
        var data = new MonitoringData(Connections);
        var source = $"Complice.Test.{_suffix}";
        ErrorEntry Entry(int id) => ErrorLogEntry.From(source, Values("Thing {Id} broke", ("Id", id)), null, $"Thing {id} broke <b>", $"/en/x/{id}", DateTime.UtcNow);
        try
        {
            await data.RecordErrorsAsync([Entry(1), Entry(2)]);
            await data.RecordErrorsAsync([Entry(3)]);
            var row = (await data.ErrorsAsync(500)).Single(e => e.Source == source);
            Assert.Equal((3, "Thing 3 broke <b>", "/en/x/3", true), (row.Count, row.Message, row.RequestPath, row.IsOpen));

            var due = (await data.ErrorsToAlertAsync()).Where(e => e.Source == source).ToList();
            Assert.True(Assert.Single(due).IsNew);
            var to = new[] { $"op1-{_suffix}@test.complice.local", $"op2-{_suffix}@test.complice.local", "not-an-address" };
            Assert.Equal(2, await data.QueueAlertAsync(to, [row.AppErrorId], ErrorAlertEmail.Build(due, "https://example.test/en/admin#errors")));
            Assert.DoesNotContain(await data.ErrorsToAlertAsync(), e => e.Source == source);

            // Seen again within the hour: no new email. After the hour: one more.
            await data.RecordErrorsAsync([Entry(4)]);
            Assert.DoesNotContain(await data.ErrorsToAlertAsync(), e => e.Source == source);
            await ExecAsync("UPDATE ops.AppError SET AlertedUtc = DATEADD(MINUTE, -61, AlertedUtc), LastSeenUtc = SYSUTCDATETIME() WHERE AppErrorId = @Id", row.AppErrorId);
            Assert.False(Assert.Single(await data.ErrorsToAlertAsync(), e => e.Source == source).IsNew);

            // Marked fixed: closed and silent until it happens again.
            await ExecAsync("UPDATE ops.AppError SET LastSeenUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE AppErrorId = @Id", row.AppErrorId);
            Assert.True(await data.ResolveErrorAsync(row.AppErrorId));
            Assert.False(await data.ResolveErrorAsync(row.AppErrorId));
            Assert.False((await data.ErrorsAsync(500)).Single(e => e.Source == source).IsOpen);
            Assert.DoesNotContain(await data.ErrorsToAlertAsync(), e => e.Source == source);
            await ExecAsync("UPDATE ops.AppError SET ResolvedUtc = DATEADD(MINUTE, -2, ResolvedUtc), AlertedUtc = DATEADD(MINUTE, -120, AlertedUtc) WHERE AppErrorId = @Id", row.AppErrorId);
            await data.RecordErrorsAsync([Entry(5)]);
            Assert.True((await data.ErrorsAsync(500)).Single(e => e.Source == source).IsOpen);
            Assert.Single(await data.ErrorsToAlertAsync(), e => e.Source == source);

            await using var connection = await Connections.OpenAsync();
            var queued = (await connection.QueryAsync<(string ToAddress, string Subject, string HtmlBody)>(
                "SELECT ToAddress, Subject, HtmlBody FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern ORDER BY ToAddress",
                new { Pattern = $"%-{_suffix}@test.complice.local" })).ToList();
            Assert.Equal(2, queued.Count);
            Assert.Equal("[Complice] Error: Thing 3 broke <b>", queued[0].Subject);
            Assert.Contains("Thing 3 broke &lt;b&gt;", queued[0].HtmlBody);
            Assert.Contains("https://example.test/en/admin#errors", queued[0].HtmlBody);
        }
        finally
        {
            await ExecAsync("""
                DELETE FROM ops.AppError WHERE Source = @Source;
                DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
                """, 0, new { Source = source, Pattern = $"%-{_suffix}@test.complice.local" });
        }
    }

    [Fact]
    public async Task Errors_not_seen_for_30_days_are_deleted()
    {
        var source = $"Complice.Test.{_suffix}";
        await ExecAsync("""
            INSERT ops.AppError (Fingerprint, Source, Message, Count, FirstSeenUtc, LastSeenUtc) VALUES
                (HASHBYTES('SHA2_256', @Source + 'old'), @Source, N'old', 1, DATEADD(DAY, -100, SYSUTCDATETIME()), DATEADD(DAY, -31, SYSUTCDATETIME())),
                (HASHBYTES('SHA2_256', @Source + 'recent'), @Source, N'recent', 1, DATEADD(DAY, -100, SYSUTCDATETIME()), DATEADD(DAY, -29, SYSUTCDATETIME()));
            """, 0, new { Source = source });
        try
        {
            // RetentionTests may run the same purge at the same time, so only the end state is checked, not the count.
            await new RetentionData(Connections).PurgeAsync();
            await using var connection = await Connections.OpenAsync();
            Assert.Equal(["recent"], await connection.QueryAsync<string>("SELECT Message FROM ops.AppError WHERE Source = @Source", new { Source = source }));
        }
        finally
        {
            await ExecAsync("DELETE FROM ops.AppError WHERE Source = @Source", 0, new { Source = source });
        }
    }

    [Fact]
    public void The_alert_email_lists_each_error_and_says_how_often()
    {
        var now = new DateTime(2027, 1, 15, 14, 30, 0);
        var email = ErrorAlertEmail.Build(
        [
            new AppErrorRow { AppErrorId = 1, Source = "A", ExceptionType = "System.TimeoutException", Message = "Slow", Count = 3, FirstSeenUtc = now, LastSeenUtc = now, IsNew = true },
            new AppErrorRow { AppErrorId = 2, Source = "B", Message = "Back again", Count = 40, FirstSeenUtc = now.AddDays(-2), LastSeenUtc = now, RequestPath = "/en/app" },
        ], null);
        Assert.Equal("[Complice] 2 errors, latest: Slow", email.Subject);
        Assert.Contains("[New] Slow", email.TextBody);
        Assert.Contains("[Again] Back again", email.TextBody);
        Assert.Contains("40 times, first 2027-01-13 14:30 UTC", email.TextBody);
        Assert.Contains("3 times, first", email.TextBody);
        Assert.DoesNotContain("Details and the stack trace", email.TextBody);
    }

    private static IReadOnlyList<KeyValuePair<string, object?>> Values(string template, params (string Key, object? Value)[] values) =>
        [.. values.Select(v => new KeyValuePair<string, object?>(v.Key, v.Value)), new("{OriginalFormat}", template)];

    [Fact]
    public void The_reference_is_short_stable_and_names_the_innermost_exception()
    {
        Exception thrown;
        try { throw new InvalidOperationException("outer", new TimeoutException("inner")); }
        catch (Exception ex) { thrown = ex; }

        var code = ErrorReference.Of(thrown);
        Assert.Matches("^E-[0-9A-F]{6}$", code);
        Assert.Equal(code, ErrorReference.Of(thrown));
        Assert.Equal(code, ErrorReference.Of(thrown.InnerException));
        Assert.NotEqual(code, ErrorReference.Code("System.TimeoutException", "Other.Place"));
        Assert.Null(ErrorReference.Of(null));

        // The error page and the error log give the same code for one crash.
        var entry = ErrorLogEntry.From("Complice.Web.X", Values("Page failed"), thrown, "Page failed", "/en/app", DateTime.UtcNow);
        Assert.Equal(code, entry.Reference);
    }

    [Theory]
    [InlineData(" e-7f3a2c ", "E-7F3A2C")]
    [InlineData("E-7F3A2C", "E-7F3A2C")]
    [InlineData("E-7F3A2", null)]
    [InlineData("X-7F3A2C", null)]
    [InlineData("E-7G3A2C", null)]
    [InlineData(null, null)]
    public void A_typed_reference_is_cleaned_or_dropped(string? input, string? expected) =>
        Assert.Equal(expected, ErrorReference.Normalize(input));

    [Fact]
    public async Task The_admin_page_finds_an_error_by_its_reference()
    {
        var data = new MonitoringData(Connections);
        var source = $"Complice.Test.Ref.{_suffix}";
        Exception thrown;
        try { throw new FormatException($"bad {_suffix}"); }
        catch (Exception ex) { thrown = ex; }
        var entry = ErrorLogEntry.From(source, Values("Bad input"), thrown, "Bad input", "/en/app", DateTime.UtcNow);
        try
        {
            await data.RecordErrorsAsync([entry]);
            var found = await data.ErrorsAsync(500, default, entry.Reference);
            Assert.Contains(found, e => e.Source == source && e.Reference == entry.Reference);
            Assert.All(found, e => Assert.Equal(entry.Reference, e.Reference));
            Assert.DoesNotContain(await data.ErrorsAsync(500, default, "E-000000"), e => e.Source == source);
        }
        finally
        {
            await ExecAsync("DELETE FROM ops.AppError WHERE Source = @Source", 0, new { Source = source });
        }
    }

    private static Task ExecAsync(string sql, int id) => ExecAsync(sql, id, new { Id = id });

    private static async Task ExecAsync(string sql, int _, object parameters)
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync(sql, parameters);
    }
}
