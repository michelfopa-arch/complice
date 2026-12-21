using System.Data;
using System.Xml.Linq;
using Complice.Core.Data;
using Complice.Core.Deploys;
using Dapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace Complice.Tests;

/// <summary>The "update in progress" notice of a deploy (roadmap #115): on, off, expired, ended by the new app only, and a database that fails.</summary>
public class DeployNoticeTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");
    private static readonly string Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private readonly Clock _clock = new();

    public Task InitializeAsync() => Sql("DELETE FROM ops.DeployNotice");
    public Task DisposeAsync() => Sql("DELETE FROM ops.DeployNotice");

    private DeployNotice Notice(SqlConnectionFactory? connections = null) => new(connections ?? Connections, NullLogger<DeployNotice>.Instance, _clock);

    [Fact]
    public async Task Off_when_no_deploy_is_running() => Assert.False(await Notice().IsActiveAsync());

    [Fact]
    public async Task On_once_raised_for_fifteen_minutes_and_raising_again_starts_over()
    {
        await Sql("EXEC ops.DeployNotice_Start");
        Assert.True(await Notice().IsActiveAsync());
        Assert.Equal(900, await Scalar("SELECT DATEDIFF(SECOND, StartedUtc, ExpiresUtc) FROM ops.DeployNotice"));

        await Sql("UPDATE ops.DeployNotice SET StartedUtc = DATEADD(MINUTE, -20, StartedUtc), ExpiresUtc = DATEADD(MINUTE, -20, ExpiresUtc)");
        await Sql("EXEC ops.DeployNotice_Start");
        Assert.Equal(1, await Scalar("SELECT COUNT(*) FROM ops.DeployNotice"));
        Assert.True(await Notice().IsActiveAsync());
    }

    [Fact]
    public async Task An_expired_notice_counts_as_off()
    {
        await Sql("EXEC ops.DeployNotice_Start");
        await Sql("UPDATE ops.DeployNotice SET StartedUtc = DATEADD(MINUTE, -16, StartedUtc), ExpiresUtc = DATEADD(MINUTE, -16, ExpiresUtc)");
        Assert.False(await Notice().IsActiveAsync());
        Assert.Equal(0, await Scalar("EXEC ops.DeployNotice_Get"));
    }

    [Fact]
    public async Task The_answer_is_kept_for_a_few_seconds_then_read_again()
    {
        var notice = Notice();
        Assert.False(await notice.IsActiveAsync());
        await Sql("EXEC ops.DeployNotice_Start");
        Assert.False(await notice.IsActiveAsync());   // from memory, no query
        _clock.Now += DeployNotice.CacheFor;
        Assert.True(await notice.IsActiveAsync());
        Assert.InRange(DeployNotice.CacheFor.TotalSeconds, 15, 20);
    }

    [Fact]
    public async Task Only_an_app_started_after_the_notice_ends_it()
    {
        await Sql("EXEC ops.DeployNotice_Start");
        await Sql("UPDATE ops.DeployNotice SET StartedUtc = DATEADD(MINUTE, -2, StartedUtc)");
        var notice = Notice();
        Assert.True(await notice.IsActiveAsync());

        Assert.False(await notice.ClearAfterStartAsync(TimeSpan.FromHours(30 * 24)));   // the old app
        Assert.Equal(1, await Scalar("SELECT COUNT(*) FROM ops.DeployNotice"));

        Assert.True(await notice.ClearAfterStartAsync(TimeSpan.FromSeconds(30)));       // the new one
        Assert.False(await notice.IsActiveAsync());                                     // at once, not after the cache
        Assert.False(await notice.ClearAfterStartAsync(TimeSpan.FromSeconds(30)));      // nothing left: no error
    }

    [Fact]
    public async Task A_database_error_never_breaks_a_page()
    {
        var broken = new SqlConnectionFactory(@"Server=127.0.0.1,1;Database=None;User ID=x;Password=x;Connect Timeout=1;TrustServerCertificate=True");
        var notice = Notice(broken);
        Assert.False(await notice.IsActiveAsync());
        Assert.False(await notice.IsActiveAsync());
        await Assert.ThrowsAnyAsync<Exception>(() => notice.ClearAfterStartAsync(TimeSpan.Zero));   // the worker catches it and tries again
    }

    [Fact]
    public async Task A_database_error_during_a_deploy_keeps_the_banner_until_it_expires()
    {
        await Sql("EXEC ops.DeployNotice_Start");
        var notice = Notice();
        Assert.True(await notice.IsActiveAsync());
        // Schema changes are held by this transaction, so the read waits and times out.
        await using (var connection = await Connections.OpenAsync())
        {
            await using var transaction = await connection.BeginTransactionAsync();
            await connection.ExecuteAsync("ALTER TABLE ops.DeployNotice ADD TestOnly INT NULL", transaction: transaction);
            _clock.Now += DeployNotice.CacheFor;
            Assert.True(await notice.IsActiveAsync());    // unreadable: the last known answer
            _clock.Now += TimeSpan.FromMinutes(15);
            Assert.False(await notice.IsActiveAsync());   // still unreadable, but past the fifteen minutes
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public void Every_page_has_the_banner_and_its_script_in_both_languages()
    {
        var layout = File.ReadAllText(Path.Combine(Root, "src", "Complice.Web", "Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("id=\"deploy-banner\" role=\"status\"", layout);
        Assert.Contains("~/js/deploy-notice.js", layout);
        Assert.Equal("Update in progress: the site may be unavailable for a moment.", Text("SharedResource.resx", "DeployBannerText"));
        Assert.Equal("Mise à jour en cours\u00a0: le site pourrait être indisponible un court instant.", Text("SharedResource.fr.resx", "DeployBannerText"));
        var script = File.ReadAllText(Path.Combine(Root, "src", "Complice.Web", "wwwroot", "js", "deploy-notice.js"));
        Assert.DoesNotContain("localStorage", script);      // nothing typed or signed is stored in the browser
        Assert.DoesNotContain("sessionStorage", script);
    }

    [Fact]
    public void The_deploy_raises_the_notice_after_the_schema_and_before_the_firewall_closes()
    {
        var workflow = File.ReadAllText(Path.Combine(Root, ".github", "workflows", "deploy.yml"));
        string[] order = ["- name: Publish the database", "- name: Announce the update", "- name: Remove the SQL firewall rule", "- name: Leave people a minute", "- name: Deploy the web app"];
        var positions = order.Select(s => workflow.IndexOf(s, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    private static string? Text(string file, string key) =>
        XDocument.Load(Path.Combine(Root, "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .Single(d => (string?)d.Attribute("name") == key).Element("value")?.Value;

    private static async Task Sql(string sql)
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync(sql);
    }

    [Fact]
    public void The_deploy_waits_for_the_new_commit_on_health_commit()
    {
        // False failure 2026-12-20: the deploy tracker said the site did not start while it had. The workflow writes
        // commit.txt into the package, the app answers /health/commit with it, and the wait accepts only that commit.
        var workflow = File.ReadAllText(Path.Combine(Root, ".github", "workflows", "deploy.yml"));
        Assert.Contains("> \"$RUNNER_TEMP/publish/commit.txt\"", workflow);
        Assert.Contains("\"$(curl -s --max-time 20 \"$url/commit\")\" = \"$sha\"", workflow);
        var program = File.ReadAllText(Path.Combine(Root, "src", "Complice.Web", "Program.cs"));
        Assert.Contains("app.MapGet(\"/health/commit\"", program);
        Assert.Contains("\"commit.txt\"", program);
    }

    private static async Task<int> Scalar(string sql)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>(sql);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
