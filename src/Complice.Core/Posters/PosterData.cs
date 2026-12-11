using System.Data;
using Complice.Core.Data;
using Complice.Core.Rules;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Posters;

/// <summary>Something a law asks the business to post (rules.Poster).</summary>
public sealed record Poster
{
    public string PosterCode { get; init; } = "";
    public string ObligationCode { get; init; } = "";
    /// <summary>An obligation that must also apply for the poster to be listed.</summary>
    public string? AlsoNeedsObligationCode { get; init; }
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string HintEn { get; init; } = "";
    public string HintFr { get; init; } = "";
    public string? SourceUrlEn { get; init; }
    public string? SourceUrlFr { get; init; }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Hint(string culture) => culture == "fr" ? HintFr : HintEn;
    public string? SourceUrl(string culture) => culture == "fr" ? SourceUrlFr ?? SourceUrlEn : SourceUrlEn;
}

/// <summary>One thing recorded about a poster: up since a date (where, with a photo) or taken down.</summary>
public sealed record PosterRecord
{
    public int PosterRecordId { get; init; }
    public string PosterCode { get; init; } = "";
    public bool IsPosted { get; init; }
    public DateTime? PostedOn { get; init; }
    public string? Location { get; init; }
    /// <summary>The photo's file name, when one was uploaded.</summary>
    public string? FileName { get; init; }
    public DateTime RecordedUtc { get; init; }
    public string RecordedBy { get; init; } = "";

    public bool HasPhoto => FileName is not null;
}

public sealed record PosterFile(string FileKey, string FileName, string ContentType);

/// <param name="PostedOn">Required when <paramref name="IsPosted"/>; ignored otherwise.</param>
public sealed record NewPosterRecord(string PosterCode, bool IsPosted, DateOnly? PostedOn, string? Location, PosterFile? Photo);

public enum AddPosterStatus { Added, InvalidDate, Invalid, PlanRequired }

/// <summary>A poster that applies to the business, with its latest record (null: never recorded).</summary>
public sealed record PosterRow(Poster Poster, PosterRecord? Latest)
{
    public bool IsPosted => Latest is { IsPosted: true };
}

/// <summary>The posters that apply to one business and where each stands.</summary>
public sealed record PosterSnapshot(IReadOnlyList<PosterRow> Rows)
{
    public int Posted => Rows.Count(r => r.IsPosted);
    public int Missing => Rows.Count - Posted;
}

/// <summary>Calls the poster procedures. Records are kept per business and never changed (AD-4, AD-7).</summary>
public sealed class PosterData(SqlConnectionFactory connections, ObligationData obligations)
{
    private const int InvalidDateError = 50031;
    private const int InvalidError = 50072;

    public async Task<IReadOnlyList<Poster>> PostersAsync(string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<Poster>(new CommandDefinition("rules.Poster_List",
            new { JurisdictionCode = jurisdictionCode }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Everything recorded, newest first.</summary>
    public async Task<IReadOnlyList<PosterRecord>> RecordsAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PosterRecord>(new CommandDefinition("tenant.PosterRecord_List",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>The posters whose obligations apply to the business, each with its latest record.</summary>
    public async Task<PosterSnapshot> ForTenantAsync(int tenantId, string jurisdictionCode, DateOnly today, CancellationToken cancellationToken = default)
    {
        var applicable = (await obligations.ForTenantAsync(tenantId, today, cancellationToken)).Select(o => o.ObligationCode);
        return Snapshot(await PostersAsync(jurisdictionCode, cancellationToken), applicable, await RecordsAsync(tenantId, cancellationToken));
    }

    /// <summary>The rules only: which posters apply, and the latest record of each.</summary>
    public static PosterSnapshot Snapshot(IEnumerable<Poster> posters, IEnumerable<string> obligationCodes, IEnumerable<PosterRecord> records)
    {
        var codes = obligationCodes.ToHashSet(StringComparer.Ordinal);
        var latest = records.GroupBy(r => r.PosterCode).ToDictionary(g => g.Key, g => g.MaxBy(r => r.PosterRecordId)!);
        return new PosterSnapshot(posters
            .Where(p => codes.Contains(p.ObligationCode) && (p.AlsoNeedsObligationCode is null || codes.Contains(p.AlsoNeedsObligationCode)))
            .Select(p => new PosterRow(p, latest.GetValueOrDefault(p.PosterCode)))
            .ToList());
    }

    public async Task<AddPosterStatus> AddAsync(int tenantId, int actorUserId, NewPosterRecord record, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.PosterRecord_Add", new
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                record.PosterCode,
                record.IsPosted,
                PostedOn = record.PostedOn?.ToDateTime(TimeOnly.MinValue),
                record.Location,
                record.Photo?.FileKey,
                record.Photo?.FileName,
                record.Photo?.ContentType,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return AddPosterStatus.Added;
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or InvalidError || Billing.BillingData.IsPlanRequired(ex))
        {
            return ex.Number switch
            {
                InvalidDateError => AddPosterStatus.InvalidDate,
                InvalidError => AddPosterStatus.Invalid,
                _ => AddPosterStatus.PlanRequired,
            };
        }
    }

    public async Task<PosterFile?> GetFileAsync(int tenantId, int posterRecordId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<PosterFile>(new CommandDefinition("tenant.PosterRecord_GetFile",
            new { TenantId = tenantId, PosterRecordId = posterRecordId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
