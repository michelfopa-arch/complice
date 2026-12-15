using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>The three trial emails (roadmap #50), for a new test business each time. Times are given as "now".</summary>
public class TrialEmailTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly TrialEmailData _trial = new(Connections);
    private readonly string _email = $"trial-{Guid.NewGuid():N}@test.complice.local";
    private readonly DateTime _start = DateTime.UtcNow;
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _email });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "QC", "Trial Test", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail", ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            DELETE FROM ops.TrialEmail WHERE TenantId = @TenantId;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Email = _email });
    }

    private Task<int?> SendAsync(string code, DateTime now) =>
        _trial.RecordAsync(_tenantId, code, "QC", [new TrialEmailMessage(_email, "Subject", "<p>x</p>", "x"), new TrialEmailMessage("stranger@example.com", "S", "h", "t")], now);

    [Fact]
    public async Task The_welcome_goes_once_to_the_owner_from_the_province_address()
    {
        Assert.Contains(_tenantId, await _trial.ListDueAsync(_start));
        var due = (await _trial.NextAsync(_tenantId, _start))!;
        Assert.Equal(("welcome", "QC", "Trial Test", "fr"), (due.EmailCode, due.JurisdictionCode, due.LegalName, due.PreferredCulture));

        Assert.Equal(1, await SendAsync("welcome", _start));   // the stranger's address is not queued
        Assert.Null(await SendAsync("welcome", _start));
        Assert.Null(await _trial.NextAsync(_tenantId, _start.AddHours(1)));

        await using var connection = await Connections.OpenAsync();
        Assert.Equal("QC", await connection.ExecuteScalarAsync<string>("SELECT JurisdictionCode FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email }));
    }

    [Fact]
    public async Task Day_7_then_the_ending_email_follow_the_trial_and_stop_after_it()
    {
        Assert.Equal("day7", (await _trial.NextAsync(_tenantId, _start.AddDays(7).AddHours(1)))!.EmailCode);
        await SendAsync("day7", _start.AddDays(7).AddHours(1));
        Assert.Null(await _trial.NextAsync(_tenantId, _start.AddDays(10)));

        var ending = (await _trial.NextAsync(_tenantId, _start.AddDays(12).AddHours(1)))!;
        Assert.Equal("ending", ending.EmailCode);
        Assert.True(Math.Abs((ending.TrialEndsUtc - _start.AddDays(14)).TotalMinutes) < 5);

        // After the trial, the business is on the free plan: no trial email.
        Assert.Null(await _trial.NextAsync(_tenantId, _start.AddDays(14).AddHours(1)));
    }

    [Fact]
    public async Task A_business_that_missed_day_7_gets_only_the_ending_email_and_the_list_stops_after_three()
    {
        Assert.Equal("ending", (await _trial.NextAsync(_tenantId, _start.AddDays(12).AddHours(1)))!.EmailCode);

        foreach (var code in TrialEmailData.Codes) await SendAsync(code, _start.AddDays(1));
        Assert.DoesNotContain(_tenantId, await _trial.ListDueAsync(_start.AddDays(1)));
        Assert.DoesNotContain(_tenantId, await _trial.ListDueAsync(_start.AddDays(16)));
    }
}
