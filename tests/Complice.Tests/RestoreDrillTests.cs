using System.Data;
using Complice.Core.Data;
using Dapper;

namespace Complice.Tests;

/// <summary>The markers scripts/azure-restore-drill.ps1 -ProveRpo writes and then looks for in the restored copy.</summary>
public class RestoreDrillTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private sealed record MarkerRow(Guid Marker, DateTime WrittenUtc);

    [Fact]
    public async Task A_marker_is_written_with_the_server_time_and_found_again()
    {
        var marker = Guid.NewGuid();
        await using var connection = await Connections.OpenAsync();
        var before = await connection.ExecuteScalarAsync<DateTime>("SELECT SYSUTCDATETIME()");

        var written = await connection.QuerySingleAsync<MarkerRow>("ops.DrillMarker_Write", new { Marker = marker },
            commandType: CommandType.StoredProcedure);
        Assert.Equal(marker, written.Marker);
        Assert.InRange(written.WrittenUtc, before.AddSeconds(-1), before.AddMinutes(1));

        var found = await connection.QuerySingleOrDefaultAsync<MarkerRow>("ops.DrillMarker_Find", new { Marker = marker },
            commandType: CommandType.StoredProcedure);
        Assert.Equal(written, found);

        var missing = await connection.QuerySingleOrDefaultAsync<MarkerRow>("ops.DrillMarker_Find", new { Marker = Guid.NewGuid() },
            commandType: CommandType.StoredProcedure);
        Assert.Null(missing);

        await connection.ExecuteAsync("DELETE FROM ops.DrillMarker WHERE Marker = @Marker", new { Marker = marker });
    }

    [Fact]
    public async Task Markers_older_than_90_days_go_when_a_new_one_is_written()
    {
        var old = Guid.NewGuid();
        var marker = Guid.NewGuid();
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("INSERT INTO ops.DrillMarker (Marker, WrittenUtc) VALUES (@Old, DATEADD(DAY, -91, SYSUTCDATETIME()))",
            new { Old = old });

        await connection.ExecuteAsync("ops.DrillMarker_Write", new { Marker = marker }, commandType: CommandType.StoredProcedure);

        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.DrillMarker WHERE Marker = @Old", new { Old = old }));
        await connection.ExecuteAsync("DELETE FROM ops.DrillMarker WHERE Marker = @Marker", new { Marker = marker });
    }
}
