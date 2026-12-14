using System.Data;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Complaints;

/// <summary>
/// The harassment complaint kit (roadmap #25). The law (OHSA s. 32.0.7) asks for an investigation appropriate in the
/// circumstances and the results, with any corrective action, in writing to the person who complained and the alleged
/// harasser. The Ministry's Code of Practice adds the timelines below; they are guidance, shown as such.
/// </summary>
public static class Complaints
{
    /// <summary>Code of Practice: the investigation should be done within 90 calendar days, unless there are extenuating circumstances.</summary>
    public const int InvestigationDays = 90;

    /// <summary>Code of Practice: the written results within 10 calendar days after the investigation ends.</summary>
    public const int ResultsDays = 10;

    /// <summary>The printable forms, in the order they are used.</summary>
    public static readonly string[] Forms = ["complaint", "interview", "results-complainant", "results-respondent", "file-checklist"];

    public static bool IsForm(string? code) => code is not null && Forms.Contains(code);

    // Québec (roadmap #70). The Act respecting labour standards (s. 81.19) asks the employer to take reasonable action
    // to stop harassment once it is aware of it and to apply its policy; it sets no deadline for the employer's
    // investigation. The numbers below come from the CNESST pages listed in the Québec complaint guide.

    /// <summary>The employer's policy keeps the documents of a harassment case for at least 2 years (CNESST, policy content).</summary>
    public const int QuebecKeepYears = 2;

    /// <summary>An employee's complaint to the CNESST: within 2 years of the last incident (LNT s. 123.7).</summary>
    public const int QuebecCnesstYears = 2;

    /// <summary>A complaint of reprisals (prohibited practice) to the CNESST: within 45 days of the sanction.</summary>
    public const int QuebecReprisalDays = 45;

    /// <summary>The Québec forms and letters, in the order they are used: Québec adds the acknowledgement of receipt.</summary>
    public static readonly string[] QuebecForms = ["complaint", "acknowledgement", "interview", "results-complainant", "results-respondent", "file-checklist"];

    /// <summary>The guide whose steps the kit shows, on each province's site.</summary>
    public static string GuideSlugFor(string jurisdiction) =>
        jurisdiction == "QC" ? "quebec-harassment-complaint-next-steps" : "harassment-complaint-next-steps";

    /// <summary>The forms of a province's kit: Ontario keeps its five, Québec has its own six.</summary>
    public static IReadOnlyList<string> FormsFor(string jurisdiction) => jurisdiction == "QC" ? QuebecForms : Forms;

    public static bool IsForm(string? code, string jurisdiction) => code is not null && FormsFor(jurisdiction).Contains(code);
}

public enum ComplaintStep { StartInvestigation, FinishInvestigation, SendResults, Done }

/// <summary>A complaint case: a reference chosen by the owner (no names) and its dates.</summary>
public sealed record ComplaintCase
{
    public int ComplaintCaseId { get; init; }
    public string Reference { get; init; } = "";
    public DateTime ReceivedOn { get; init; }
    public string? InvestigatorKind { get; init; }
    public DateTime? InvestigationStartedOn { get; init; }
    public DateTime? InvestigationEndedOn { get; init; }
    public DateTime? ResultsSentOn { get; init; }

    public bool IsOpen => ResultsSentOn is null;

    /// <summary>The Code of Practice target for ending the investigation.</summary>
    public DateOnly InvestigationTargetOn => DateOnly.FromDateTime(ReceivedOn).AddDays(Complaints.InvestigationDays);

    /// <summary>When the written results are due, once the investigation ended.</summary>
    public DateOnly? ResultsDueOn => InvestigationEndedOn is { } ended ? DateOnly.FromDateTime(ended).AddDays(Complaints.ResultsDays) : null;

    public ComplaintStep NextStep =>
        ResultsSentOn is not null ? ComplaintStep.Done
        : InvestigationEndedOn is not null ? ComplaintStep.SendResults
        : InvestigationStartedOn is not null ? ComplaintStep.FinishInvestigation
        : ComplaintStep.StartInvestigation;

    /// <summary>The date the next step is aimed at; null when the case is done.</summary>
    public DateOnly? NextDueOn => NextStep switch
    {
        ComplaintStep.Done => null,
        ComplaintStep.SendResults => ResultsDueOn,
        _ => InvestigationTargetOn,
    };

    /// <summary>Québec: the earliest day the closed file may be destroyed, 2 years after the conclusions were sent.</summary>
    public DateOnly? KeepUntilQuebec => ResultsSentOn is { } sent ? DateOnly.FromDateTime(sent).AddYears(Complaints.QuebecKeepYears) : null;

    public bool IsLate(DateOnly today) => NextDueOn is { } due && due < today;
}

/// <summary>What the owner enters for a case.</summary>
public sealed record ComplaintCaseInput(
    string Reference, DateOnly ReceivedOn, string? InvestigatorKind,
    DateOnly? InvestigationStartedOn, DateOnly? InvestigationEndedOn, DateOnly? ResultsSentOn);

public enum SaveCaseStatus { Saved, OwnerRequired, PlanRequired, DatesInvalid, ReferenceRequired, NotFound }

public sealed record SaveCaseResult(SaveCaseStatus Status, int? ComplaintCaseId = null);

/// <summary>Calls the complaint case procedures (roadmap #25). Every call runs on the business's connection.</summary>
public sealed class ComplaintData(SqlConnectionFactory connections)
{
    private const int PlanRequiredError = 50060;
    private const int OwnerRequiredError = 50080;
    private const int DatesInvalidError = 50101;
    private const int ReferenceRequiredError = 50102;
    private const int NotFoundError = 50103;

    /// <summary>Empty for anyone but the owner.</summary>
    public async Task<IReadOnlyList<ComplaintCase>> ListAsync(int tenantId, int actorUserId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<ComplaintCase>(new CommandDefinition("tenant.ComplaintCase_List",
            new { TenantId = tenantId, ActorUserId = actorUserId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Open cases, for the owner's weekly reminder.</summary>
    public async Task<IReadOnlyList<ComplaintCase>> ListOpenAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<ComplaintCase>(new CommandDefinition("tenant.ComplaintCase_ListOpen",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Opens a case (<paramref name="complaintCaseId"/> null) or updates its dates.</summary>
    public async Task<SaveCaseResult> SaveAsync(
        int tenantId, int actorUserId, int? complaintCaseId, ComplaintCaseInput input, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.ComplaintCase_Save", new
            {
                TenantId = tenantId, ActorUserId = actorUserId, ComplaintCaseId = complaintCaseId,
                input.Reference, ReceivedOn = Date(input.ReceivedOn), input.InvestigatorKind,
                InvestigationStartedOn = Date(input.InvestigationStartedOn), InvestigationEndedOn = Date(input.InvestigationEndedOn),
                ResultsSentOn = Date(input.ResultsSentOn),
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new SaveCaseResult(SaveCaseStatus.Saved, id);
        }
        catch (SqlException ex) when (ex.Number is PlanRequiredError or OwnerRequiredError or DatesInvalidError or ReferenceRequiredError or NotFoundError)
        {
            return new SaveCaseResult(ex.Number switch
            {
                PlanRequiredError => SaveCaseStatus.PlanRequired,
                OwnerRequiredError => SaveCaseStatus.OwnerRequired,
                DatesInvalidError => SaveCaseStatus.DatesInvalid,
                ReferenceRequiredError => SaveCaseStatus.ReferenceRequired,
                _ => SaveCaseStatus.NotFound,
            });
        }
    }

    /// <summary>False when there was no such case, or the actor is not the owner.</summary>
    public async Task<bool> DeleteAsync(int tenantId, int actorUserId, int complaintCaseId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            return await connection.QuerySingleAsync<bool>(new CommandDefinition("tenant.ComplaintCase_Delete",
                new { TenantId = tenantId, ActorUserId = actorUserId, ComplaintCaseId = complaintCaseId },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (ex.Number == OwnerRequiredError)
        {
            return false;
        }
    }

    private static DateTime? Date(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);
}
