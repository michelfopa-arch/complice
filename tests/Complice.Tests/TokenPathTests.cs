using System.Diagnostics;
using Complice.Core.Data;
using Complice.Core.Monitoring;
using Complice.Core.Security;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Tests;

/// <summary>Link tokens never stay in a kept address: telemetry, the error log and the error email (TokenPaths).</summary>
[Collection(RetentionPurge.Collection)]
public class TokenPathTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private const string Token = "q3Vx_8-ZfP0aLmN2bC4dE6gH8jK0nP2rT4vX6zA8cE0";

    [Theory]
    [InlineData("/en/sign/" + Token, "/en/sign/{token}")]
    [InlineData("/fr/sign/" + Token + "?handler=Sign", "/fr/sign/{token}?handler=Sign")]
    [InlineData("/fr/sign/" + Token + "?handler=Renew", "/fr/sign/{token}?handler=Renew")]
    [InlineData("/fr/email-preferences/" + Token, "/fr/email-preferences/{token}")]
    [InlineData("/calendar/" + Token + ".ics", "/calendar/{token}.ics")]
    [InlineData("/calendar/" + Token + ".ics?lang=fr", "/calendar/{token}.ics?lang=fr")]
    [InlineData("/en/news/confirm/" + Token, "/en/news/confirm/{token}")]
    [InlineData("/FR/News/Unsubscribe/" + Token, "/FR/News/Unsubscribe/{token}")]
    [InlineData("/fr/closed-download/" + Token + "?handler=File", "/fr/closed-download/{token}?handler=File")]
    [InlineData("https://complicequebec.ca/fr/sign/" + Token, "https://complicequebec.ca/fr/sign/{token}")]
    [InlineData("GET /en/sign/" + Token + " failed, then /calendar/" + Token + ".ics", "GET /en/sign/{token} failed, then /calendar/{token}.ics")]
    public void The_token_of_each_link_address_is_masked(string text, string masked)
    {
        Assert.Equal(masked, TokenPaths.Mask(text));
        Assert.Equal(masked, TokenPaths.Mask(masked));   // twice changes nothing
    }

    [Theory]
    [InlineData("/en/app/employees")]
    [InlineData("/fr/sign")]
    [InlineData("/en/news")]
    [InlineData("/en/sign/{token}")]
    [InlineData("/calendar/{token}.ics")]
    [InlineData("{lang}/sign/{token}")]
    [InlineData("")]
    public void Other_addresses_are_kept(string text) => Assert.Equal(text, TokenPaths.Mask(text));

    [Fact]
    public void Null_stays_null() => Assert.Null(TokenPaths.Mask((string?)null));

    [Fact]
    public void The_error_log_entry_keeps_no_token()
    {
        var entry = ErrorLogEntry.From("Complice.Web.Pages.SignModel", "state", new InvalidOperationException($"Failed on /en/sign/{Token}"),
            "Unhandled error", $"/en/sign/{Token}", DateTime.UtcNow);
        Assert.Equal("/en/sign/{token}", entry.RequestPath);
        Assert.DoesNotContain(Token, entry.Message);
        Assert.DoesNotContain(Token, entry.Detail);
    }

    [Fact]
    public void Request_telemetry_keeps_no_token()
    {
        using var activity = new Activity("Microsoft.AspNetCore.Hosting.HttpRequestIn");
        activity.DisplayName = $"GET /fr/news/unsubscribe/{Token}";
        activity.SetTag("url.path", $"/fr/news/unsubscribe/{Token}");
        activity.SetTag("url.full", $"https://complicequebec.ca/calendar/{Token}.ics");
        activity.SetTag("http.route", "{culture}/news/unsubscribe/{token}");
        activity.SetTag("http.request.method", "GET");

        TokenPaths.Mask(activity);

        Assert.Equal("GET /fr/news/unsubscribe/{token}", activity.DisplayName);
        Assert.Equal("/fr/news/unsubscribe/{token}", activity.GetTagItem("url.path"));
        Assert.Equal("https://complicequebec.ca/calendar/{token}.ics", activity.GetTagItem("url.full"));
        Assert.Equal("{culture}/news/unsubscribe/{token}", activity.GetTagItem("http.route"));
        Assert.Equal("GET", activity.GetTagItem("http.request.method"));
    }

    [Fact]
    public async Task The_deployment_step_masks_saved_error_addresses_and_can_run_again()
    {
        var script = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "Seed", "MaskTokenPaths.sql"));
        Assert.Contains("MaskTokenPaths.sql", File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "Seed", "Script.PostDeployment.sql")));
        string[] paths =
        [
            $"/en/sign/{Token}", $"/fr/email-preferences/{Token}", $"/en/news/confirm/{Token}", $"/fr/news/unsubscribe/{Token}",
            $"/calendar/{Token}.ics", "/en/app/employees", null!,
        ];
        string?[] expected =
        [
            "/en/sign/{token}", "/fr/email-preferences/{token}", "/en/news/confirm/{token}", "/fr/news/unsubscribe/{token}",
            "/calendar/{token}.ics", "/en/app/employees", null,
        ];

        await using var connection = (SqlConnection)await Connections.OpenAsync();
        await using var tx = connection.BeginTransaction();
        var ids = new List<int>();
        foreach (var path in paths)
        {
            ids.Add(await connection.ExecuteScalarAsync<int>("""
                INSERT INTO ops.AppError (Fingerprint, Source, Message, RequestPath, [Count], FirstSeenUtc, LastSeenUtc)
                OUTPUT inserted.AppErrorId
                VALUES (CRYPT_GEN_RANDOM(32), N'TokenPathTests', N'test', @Path, 1, SYSUTCDATETIME(), SYSUTCDATETIME());
                """, new { Path = path }, tx));
        }

        await connection.ExecuteAsync(script, transaction: tx);

        var saved = (await connection.QueryAsync<(int Id, string? Path)>(
            "SELECT AppErrorId, RequestPath FROM ops.AppError WHERE AppErrorId IN @Ids", new { Ids = ids }, tx)).ToDictionary(r => r.Id, r => r.Path);
        Assert.Equal(expected, ids.Select(id => saved[id]));
        var changedTheSecondTime = await connection.ExecuteAsync(script, transaction: tx);
        Assert.Equal(0, changedTheSecondTime);
        await tx.RollbackAsync();
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }
}
