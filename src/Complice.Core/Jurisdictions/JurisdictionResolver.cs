namespace Complice.Core.Jurisdictions;

public sealed class JurisdictionOptions
{
    public const string SectionName = "Jurisdictions";

    /// <summary>Used when the request's host is not listed in <see cref="Hosts"/>.</summary>
    public string Default { get; set; } = "ON";

    /// <summary>Host name to jurisdiction code, for example "compliceontario.ca" → "ON".</summary>
    public Dictionary<string, string> Hosts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Jurisdiction code to the site address, for example "ON" → "https://compliceontario.ca".
    /// Used to build links in emails sent without a web request (reminders).</summary>
    public Dictionary<string, string> BaseUrls { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Development only: lets "?jurisdiction=QC" override the host for testing.</summary>
    public bool AllowQueryOverride { get; set; }
}

/// <summary>Picks the province from the request's domain (AD-5).</summary>
public sealed class JurisdictionResolver(JurisdictionOptions options)
{
    public string Resolve(string host, string? queryOverride = null)
    {
        if (options.AllowQueryOverride && IsCode(queryOverride))
        {
            return queryOverride!.ToUpperInvariant();
        }

        return options.Hosts.TryGetValue(host, out var code) ? code.ToUpperInvariant() : options.Default.ToUpperInvariant();
    }

    private static bool IsCode(string? value) => value is { Length: 2 } && value.All(char.IsLetter);
}
