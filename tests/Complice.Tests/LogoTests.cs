using Complice.Core.Data;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>What a logo file may be (roadmap #33). No database.</summary>
public class LogoFileTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];

    [Fact]
    public void Takes_a_png_or_a_jpeg_of_at_most_one_megabyte()
    {
        Assert.Equal((LogoCheck.Ok, ".png", "image/png"), LogoFile.Inspect(2048, Png));
        Assert.Equal((LogoCheck.Ok, ".jpg", "image/jpeg"), LogoFile.Inspect(LogoFile.MaxBytes, Jpeg));
        Assert.Equal(LogoCheck.TooLarge, LogoFile.Inspect(LogoFile.MaxBytes + 1, Png).Check);
        Assert.Equal(LogoCheck.Empty, LogoFile.Inspect(0, Png).Check);
    }

    [Fact]
    public void Refuses_a_pdf_an_svg_or_a_renamed_file()
    {
        Assert.Equal(LogoCheck.WrongType, LogoFile.Inspect(100, "%PDF-1.7"u8).Check);
        Assert.Equal(LogoCheck.WrongType, LogoFile.Inspect(100, "<svg xml"u8).Check);
        Assert.Equal(LogoCheck.WrongType, LogoFile.Inspect(100, "GIF89a.."u8).Check);
    }
}

/// <summary>Saving, replacing and removing the logo in the database, for a new test business each time.</summary>
public class LogoDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly BusinessData _business = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly List<int> _tenants = [];

    public Task InitializeAsync() => Task.CompletedTask;

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"{name}-{_suffix}@test.complice.local" });
        _users.Add(userId);
        var tenantId = (await _business.CreateAsync(userId, "ON", $"Logo Test {name}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        _tenants.Add(tenantId);
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.AppUser SET TenantId = NULL WHERE UserId IN @Users", new { Users = _users });
        foreach (var tenantId in _tenants)
        {
            await connection.ExecuteAsync("""
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                EXEC sp_set_session_context N'TenantId', NULL;
                """, new { TenantId = tenantId });
        }
        await connection.ExecuteAsync("DELETE FROM auth.AppUser WHERE UserId IN @Users", new { Users = _users });
    }

    [Fact]
    public async Task Sets_replaces_and_removes_the_logo_and_returns_the_file_it_replaced()
    {
        var (userId, tenantId) = await BusinessAsync("owner");

        Assert.Equal((true, null), await _business.SaveLogoAsync(tenantId, userId, "tenants/x/logo/a.png", "image/png"));
        var profile = (await _business.GetAsync(tenantId))!;
        Assert.Equal(("tenants/x/logo/a.png", "image/png"), (profile.LogoFileKey, profile.LogoContentType));

        Assert.Equal((true, "tenants/x/logo/a.png"), await _business.SaveLogoAsync(tenantId, userId, "tenants/x/logo/b.jpg", "image/jpeg"));
        Assert.Equal((true, "tenants/x/logo/b.jpg"), await _business.SaveLogoAsync(tenantId, userId, null, null));
        profile = (await _business.GetAsync(tenantId))!;
        Assert.Null(profile.LogoFileKey);
        Assert.Null(profile.LogoContentType);
    }

    [Fact]
    public async Task Another_business_cannot_set_the_logo()
    {
        var (_, tenantId) = await BusinessAsync("mine");
        var (otherUser, _) = await BusinessAsync("other");

        Assert.False((await _business.SaveLogoAsync(tenantId, otherUser, "tenants/x/logo/a.png", "image/png")).Saved);
        Assert.Null((await _business.GetAsync(tenantId))!.LogoFileKey);
    }
}
