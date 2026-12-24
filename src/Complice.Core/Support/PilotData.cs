using System.Data;
using Complice.Core.Data;
using Complice.Core.Email;
using Dapper;

namespace Complice.Core.Support;

public enum PilotOutcome { Saved, Limited, Busy }

/// <summary>An application to the pilot programme, as it is stored (roadmap #58).</summary>
public sealed record PilotApplication(
    string JurisdictionCode, string Culture, string BusinessName, string ContactName, string Email,
    string EmployeeBand, string Sector, string Hope, string ConsentText, string? Source = null);

/// <summary>An application as the admin page lists it.</summary>
public sealed record AdminPilotApplication
{
    public int PilotApplicationId { get; init; }
    public string JurisdictionCode { get; init; } = "";
    public string Culture { get; init; } = "";
    public string BusinessName { get; init; } = "";
    public string ContactName { get; init; } = "";
    public string Email { get; init; } = "";
    public string EmployeeBand { get; init; } = "";
    public string Sector { get; init; } = "";
    public string Hope { get; init; } = "";
    public string ConsentText { get; init; } = "";
    public string? Source { get; init; }
    public DateTime CreatedUtc { get; init; }
}

/// <summary>
/// Whether the pilot programme takes applications (Pilot:Open, true unless set to false). When the places are
/// filled, the operator sets it to false: the banner goes away and the pilot page says the places are taken.
/// </summary>
public sealed class PilotOptions
{
    public const string SectionName = "Pilot";

    public bool Open { get; set; } = true;
}

/// <summary>
/// The pilot programme's application form (roadmap #58): ops.PilotApplication, with caps per address and per site,
/// and a notice to the support address. Nothing is emailed to the address typed in the form.
/// </summary>
public sealed class PilotData(SqlConnectionFactory connections)
{
    public const int MaxBusinessNameLength = 200;
    public const int MaxContactNameLength = 100;
    public const int MinHopeLength = 10;
    public const int MaxHopeLength = 2000;

    /// <summary>Number of employees, as bands; the pilot is for 5 to 49.</summary>
    public static readonly string[] EmployeeBands = ["n1_4", "n5_19", "n20_49", "n50_plus"];

    /// <summary>The same codes as the set-up question "sector".</summary>
    public static readonly string[] Sectors = ["food", "retail", "health", "construction", "industrial", "office", "other"];

    /// <summary>Single spaces, at most <paramref name="max"/> characters; null when empty.</summary>
    public static string? CleanLine(string? input, int max)
    {
        var line = string.Join(' ', (input ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length == 0 ? null : line.Length > max ? line[..max] : line;
    }

    public const int MaxSourceLength = 40;

    /// <summary>
    /// The source label of the link the applicant followed (?src=gads-jan): lower case, letters, digits and hyphens
    /// only, at most 40 characters; null when absent or not a clean label (it is then not kept at all).
    /// </summary>
    public static string? CleanSource(string? input)
    {
        var label = (input ?? "").Trim().ToLowerInvariant();
        return label.Length is > 0 and <= MaxSourceLength && label.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-')
            ? label : null;
    }

    /// <summary>Trims each line and drops runs of blank lines; false when too short or too long.</summary>
    public static bool TryCleanHope(string? input, out string hope)
    {
        var lines = (input ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim());
        hope = System.Text.RegularExpressions.Regex.Replace(string.Join('\n', lines), "\n{3,}", "\n\n").Trim();
        return hope.Length is >= MinHopeLength and <= MaxHopeLength;
    }

    /// <param name="notice">The email to the support address, or null to store the application only.</param>
    public async Task<PilotOutcome> CreateAsync(PilotApplication application, EmailMessage? notice, CancellationToken cancellationToken = default)
    {
        if (!EmployeeBands.Contains(application.EmployeeBand)) throw new ArgumentException($"Unknown band '{application.EmployeeBand}'.", nameof(application));
        if (!Sectors.Contains(application.Sector)) throw new ArgumentException($"Unknown sector '{application.Sector}'.", nameof(application));
        await using var connection = await connections.OpenAsync(cancellationToken);
        var outcome = await connection.QuerySingleAsync<string>(new CommandDefinition("ops.PilotApplication_Create", new
        {
            application.JurisdictionCode,
            application.Culture,
            application.BusinessName,
            application.ContactName,
            application.Email,
            application.EmployeeBand,
            application.Sector,
            application.Hope,
            application.ConsentText,
            Source = CleanSource(application.Source),
            NotifyTo = notice?.To,
            notice?.Subject,
            notice?.HtmlBody,
            notice?.TextBody,
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return outcome switch
        {
            "saved" => PilotOutcome.Saved,
            "limited" => PilotOutcome.Limited,
            _ => PilotOutcome.Busy,
        };
    }

    /// <summary>The newest applications first, for the admin page.</summary>
    public async Task<IReadOnlyList<AdminPilotApplication>> ListAsync(int top = 50, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<AdminPilotApplication>(new CommandDefinition("ops.Admin_PilotApplications",
            new { Top = top }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }
}
