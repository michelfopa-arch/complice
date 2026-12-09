namespace Complice.Web;

/// <summary>Reads the province code the middleware stored for this request ("ON", later "QC").</summary>
public static class RequestJurisdiction
{
    public const string ItemKey = "Complice.JurisdictionCode";

    public static string Get(HttpContext context) =>
        context.Items[ItemKey] as string ?? "ON";
}
