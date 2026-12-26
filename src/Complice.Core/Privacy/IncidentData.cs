using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Privacy;

/// <summary>
/// The confidentiality incident register of Québec's private-sector privacy law, as amended by Law 25 (roadmap #32).
/// The business keeps every incident in it; when one presents a risk of serious injury, it notifies the Commission
/// d'accès à l'information and the people concerned promptly.
/// </summary>
public static class Incidents
{
    /// <summary>How long an entry stays in the register: 5 years after the business learned of the incident.</summary>
    public const int KeepYears = 5;
}

/// <summary>One entry: a reference chosen by the owner (no names), what happened and what was done.</summary>
public sealed record PrivacyIncident
{
    public int PrivacyIncidentId { get; init; }
    public string Reference { get; init; } = "";
    public DateTime? OccurredOn { get; init; }
    public DateTime DiscoveredOn { get; init; }
    public string Circumstances { get; init; } = "";
    public string InformationKinds { get; init; } = "";
    public int? PeopleCount { get; init; }
    public bool? SeriousRisk { get; init; }
    public DateTime? CaiNotifiedOn { get; init; }
    public DateTime? PeopleNotifiedOn { get; init; }
    public string? Measures { get; init; }

    /// <summary>What led the owner to the answer on the risk. Null on entries recorded before the field existed.</summary>
    public string? RiskReasons { get; init; }

    /// <summary>Whether public notices were given, and why, in the owner's words.</summary>
    public string? PublicNotice { get; init; }

    /// <summary>A risk of serious injury and the Commission or the people concerned not notified yet.</summary>
    public bool NotificationsMissing => SeriousRisk == true && (CaiNotifiedOn is null || PeopleNotifiedOn is null);

    /// <summary>The risk has not been assessed yet.</summary>
    public bool RiskToAssess => SeriousRisk is null;

    /// <summary>The first day the entry may leave the register.</summary>
    public DateOnly KeepUntil => DateOnly.FromDateTime(DiscoveredOn).AddYears(Incidents.KeepYears);
}

/// <summary>What the owner enters.</summary>
public sealed record PrivacyIncidentInput(
    string Reference, DateOnly? OccurredOn, DateOnly DiscoveredOn, string Circumstances, string InformationKinds,
    int? PeopleCount, bool? SeriousRisk, DateOnly? CaiNotifiedOn, DateOnly? PeopleNotifiedOn, string? Measures,
    string? RiskReasons = null, string? PublicNotice = null);

public enum SaveIncidentStatus { Saved, OwnerRequired, ReferenceRequired, DetailsRequired, DatesInvalid, NotFound }

public sealed record SaveIncidentResult(SaveIncidentStatus Status, int? PrivacyIncidentId = null);

/// <summary>Calls the register's procedures. Every call runs on the business's connection.</summary>
public sealed class IncidentData(SqlConnectionFactory connections)
{
    private const int OwnerRequiredError = 50080;
    private const int ReferenceRequiredError = 50102;
    private const int DatesInvalidError = 50104;
    private const int NotFoundError = 50105;
    private const int DetailsRequiredError = 50106;

    /// <summary>Empty for anyone but the owner.</summary>
    public async Task<IReadOnlyList<PrivacyIncident>> ListAsync(int tenantId, int actorUserId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<PrivacyIncident>(new CommandDefinition("tenant.PrivacyIncident_List",
            new { TenantId = tenantId, ActorUserId = actorUserId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Records an incident (<paramref name="privacyIncidentId"/> null) or updates it.</summary>
    public async Task<SaveIncidentResult> SaveAsync(
        int tenantId, int actorUserId, int? privacyIncidentId, PrivacyIncidentInput input, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.PrivacyIncident_Save", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, PrivacyIncidentId = privacyIncidentId,
                input.Reference, OccurredOn = Date(input.OccurredOn), DiscoveredOn = Date(input.DiscoveredOn),
                input.Circumstances, input.InformationKinds, input.PeopleCount, input.SeriousRisk,
                CaiNotifiedOn = Date(input.CaiNotifiedOn), PeopleNotifiedOn = Date(input.PeopleNotifiedOn), input.Measures,
                input.RiskReasons, input.PublicNotice,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SaveIncidentResult(SaveIncidentStatus.Saved, id);
        }
        catch (SqlException ex) when (ex.Number is OwnerRequiredError or ReferenceRequiredError or DatesInvalidError or NotFoundError or DetailsRequiredError)
        {
            return new SaveIncidentResult(ex.Number switch
            {
                OwnerRequiredError => SaveIncidentStatus.OwnerRequired,
                ReferenceRequiredError => SaveIncidentStatus.ReferenceRequired,
                DatesInvalidError => SaveIncidentStatus.DatesInvalid,
                DetailsRequiredError => SaveIncidentStatus.DetailsRequired,
                _ => SaveIncidentStatus.NotFound,
            });
        }
    }

    /// <summary>False when there was no such entry, or the actor is not the owner.</summary>
    public async Task<bool> DeleteAsync(int tenantId, int actorUserId, int privacyIncidentId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            return await connection.QuerySingleAsync<bool>(new CommandDefinition("tenant.PrivacyIncident_Delete",
                new { TenantId = tenantId, ActorUserId = actorUserId, PrivacyIncidentId = privacyIncidentId },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (ex.Number == OwnerRequiredError)
        {
            return false;
        }
    }

    private static DateTime? Date(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);
}
