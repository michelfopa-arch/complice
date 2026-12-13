namespace Complice.Core.Tenants;

/// <summary>
/// The answers to the optional "How did you hear about Complice?" question at sign-up (roadmap #57), stored on the
/// business (tenant.Tenant.HeardFrom). The same list is in CK_Tenant_HeardFrom and tenant.Tenant_Create.
/// </summary>
public static class HeardFrom
{
    public static readonly string[] Codes = ["search", "ai_assistant", "accountant", "word_of_mouth", "social", "association", "other"];

    /// <summary>The code when it is one of <see cref="Codes"/>, else null (not answered).</summary>
    public static string? Clean(string? code) => code is not null && Codes.Contains(code) ? code : null;
}
