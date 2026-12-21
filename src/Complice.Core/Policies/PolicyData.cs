using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Policies;

/// <summary>A template in the business's list, with its latest adoption.</summary>
public sealed record PolicySummary
{
    public string TemplateCode { get; init; } = "";
    public string ObligationCode { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string CurrentVersionLabel { get; init; } = "";
    public DateTime CurrentPublishedOn { get; init; }
    /// <summary>A version announced for a later date, if any.</summary>
    public string? NextVersionLabel { get; init; }
    public DateTime? NextPublishedOn { get; init; }
    public bool IsRequired { get; init; }
    public int? AdoptedPolicyId { get; init; }
    public DateTime? AdoptedOn { get; init; }
    public string? AdoptedVersionLabel { get; init; }
    /// <summary>When the version the business adopted was published (roadmap #72).</summary>
    public DateTime? AdoptedPublishedOn { get; init; }
    /// <summary>What the current version changed, in plain words (shown when the adopted one is older).</summary>
    public string? CurrentChangeSummaryEn { get; init; }
    public string? CurrentChangeSummaryFr { get; init; }
    public bool IsOutdated { get; init; }
    /// <summary>Bought once (roadmap #23): new versions published up to this date are included.</summary>
    public DateTime? BoughtUpdatesUntil { get; init; }
    /// <summary>Adopting the current version now passes the plan check (always true on a paid plan or the trial).</summary>
    public bool CanAdopt { get; init; } = true;
    /// <summary>A policy the business wrote itself (roadmap #40): TemplateCode is "own-{id}", there is no version.</summary>
    public bool IsOwn { get; init; }
    /// <summary>An own policy that is a PDF (roadmap #109): what was signed is the file, not a text (QA pre-pilot m-09).</summary>
    public bool IsPdf { get; init; }
    /// <summary>Key people were saved after this policy was adopted and one of them differs from it (roadmap #87).</summary>
    public bool NamesChanged { get; init; }
    /// <summary>Round 7: the owner said their own policy in force meets this template's obligation (OwnPolicy.ObligationCode).
    /// Only their own choice, repeated: never a sign that the own policy is compliant or complete.</summary>
    public int? CoveredByOwnPolicyId { get; init; }
    public string? CoveredByTitleEn { get; init; }
    public string? CoveredByTitleFr { get; init; }

    public bool IsCovered => CoveredByOwnPolicyId is not null;
    /// <summary>Required, not adopted and not covered by an own policy: the business still has this one to do.</summary>
    public bool IsRequiredToAdopt => IsRequired && AdoptedPolicyId is null && !IsCovered;
    public string? CoveredByTitle(string culture) => IsCovered ? OwnPolicies.InLanguage(CoveredByTitleEn, CoveredByTitleFr, culture) : null;

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string? CurrentChangeSummary(string culture) => culture == "fr" ? CurrentChangeSummaryFr : CurrentChangeSummaryEn;
}

/// <param name="IsTranslatable">The answer is words to translate (a job title, a description): the business can give
/// it in English and in French. Otherwise one answer serves both languages (a name, a phone number).</param>
/// <param name="KeyPersonRole">The key person who fills this blank (<see cref="KeyPersonRoles"/>), if any (roadmap #87).</param>
/// <param name="KeyPersonPart">Which part of them: <see cref="KeyPersonParts"/>.</param>
public sealed record TemplateField(
    string FieldCode, int SortOrder, string LabelEn, string LabelFr, string? HintEn, string? HintFr,
    bool IsRequired, int MaxLength, string? DefaultValue, bool IsTranslatable = false,
    string? KeyPersonRole = null, string? KeyPersonPart = null)
{
    /// <summary>LR3-03: lets Dapper set the properties by column name when the columns differ from the constructor's
    /// (code and database briefly out of step during a deploy): an unknown column is ignored, a missing one keeps this default.</summary>
    private TemplateField() : this("", 0, "", "", null, null, false, 0, null) { }

    public string Label(string culture) => culture == "fr" ? LabelFr : LabelEn;
    public string? Hint(string culture) => culture == "fr" ? HintFr : HintEn;
}

/// <summary>A published template version: immutable text in both languages, and its blanks.</summary>
public sealed record TemplateVersion
{
    public int TemplateVersionId { get; init; }
    public string TemplateCode { get; init; } = "";
    public string ObligationCode { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string VersionLabel { get; init; } = "";
    public DateTime PublishedOn { get; init; }
    public string BodyEn { get; init; } = "";
    public string BodyFr { get; init; } = "";
    public string? ChangeSummaryEn { get; init; }
    public string? ChangeSummaryFr { get; init; }
    public IReadOnlyList<TemplateField> Fields { get; init; } = [];
    /// <summary>The text of a policy the business wrote itself (roadmap #40), not a Complice template: no version, no blanks.</summary>
    public bool IsOwn { get; init; }
    /// <summary>Roadmap #109: an own policy that is a PDF the business uploaded. The body is then a short text naming the
    /// file (for the binder and the export); employees read and sign the file itself.</summary>
    public PolicyPdf? Pdf { get; init; }

    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public string Body(string culture) => culture == "fr" ? BodyFr : BodyEn;
    public string? ChangeSummary(string culture) => culture == "fr" ? ChangeSummaryFr : ChangeSummaryEn;
}

/// <summary>A template version without its text: when it was published and why.</summary>
public sealed record TemplateVersionInfo
{
    public int TemplateVersionId { get; init; }
    public string VersionLabel { get; init; } = "";
    public DateTime PublishedOn { get; init; }
    public string? ChangeSummaryEn { get; init; }
    public string? ChangeSummaryFr { get; init; }

    public string? ChangeSummary(string culture) => culture == "fr" ? ChangeSummaryFr : ChangeSummaryEn;
}

/// <summary>The policy in force: a business's latest adoption of a template.</summary>
public sealed record AdoptedPolicy
{
    public int AdoptedPolicyId { get; init; }
    /// <summary>Null for a policy the business wrote itself: its text is in TitleEn, TitleFr, BodyEn and BodyFr.</summary>
    public int? TemplateVersionId { get; init; }
    public string ValuesJson { get; init; } = "{}";
    public DateTime AdoptedOn { get; init; }
    public DateTime AdoptedUtc { get; init; }
    public string AdoptedBy { get; init; } = "";
    public string LegalName { get; init; } = "";
    public int? OwnPolicyId { get; init; }
    public string? ObligationCode { get; init; }
    public string? TitleEn { get; init; }
    public string? TitleFr { get; init; }
    public string? BodyEn { get; init; }
    public string? BodyFr { get; init; }
    /// <summary>Roadmap #108: the review the owner chose for their own policy (12, 24, or 0 for no reminder).</summary>
    public int? ReviewMonths { get; init; }
    /// <summary>Roadmap #109: the PDF of an own policy that is a file.</summary>
    public string? FileKey { get; init; }
    public string? FileName { get; init; }
    public int? FileSize { get; init; }
    public int? PageCount { get; init; }
    public byte[]? FileHash { get; init; }

    /// <summary>The PDF, when this own policy is a file (roadmap #109).</summary>
    public PolicyPdf? Pdf => PolicyPdf.Of(FileKey, FileName, PageCount, FileHash);

    public Dictionary<string, string?> Values =>
        JsonSerializer.Deserialize<Dictionary<string, string?>>(ValuesJson) ?? [];
}

public enum AdoptStatus { Adopted, FieldsMissing, InvalidDate, NotCurrent, PlanRequired }

/// <summary>Dates and text kept with a business's answers.</summary>
public static class PolicyValues
{
    /// <summary>
    /// The date the policy was first prepared (yyyy-MM-dd): kept from the earlier adoption, else the earlier
    /// adoption's date, else this adoption's date.
    /// </summary>
    public static string PreparedOn(AdoptedPolicy? previous, DateOnly adoptedOn)
    {
        if (previous?.Values.GetValueOrDefault(TemplateRenderer.PreparedOnField) is { } kept
            && DateOnly.TryParseExact(kept, "yyyy-MM-dd", out _))
            return kept;
        return (previous is null ? adoptedOn : DateOnly.FromDateTime(previous.AdoptedOn)).ToString("yyyy-MM-dd");
    }

    /// <summary>Boxes longer than this are text areas and keep line breaks.</summary>
    public const int MultiLineFrom = 200;

    /// <summary>Spaces collapsed and the length capped. A big box (over 200 characters, shown as a text area) keeps its
    /// line breaks, one per line of the answer, so a list of risks or measures prints one item a line (TemplateRenderer).</summary>
    public static string Clean(string? value, int maxLength)
    {
        static string Line(string line) => System.Text.RegularExpressions.Regex.Replace(line, @"\s+", " ").Trim();
        var text = maxLength > MultiLineFrom
            ? string.Join("\n", (value ?? "").Split('\n').Select(Line).Where(l => l.Length > 0))
            : Line(value ?? "");
        return text.Length > maxLength ? text[..maxLength] : text;
    }

    // Answers to a field to translate are kept per language, as "field_code:en" and "field_code:fr".
    // A plain "field_code" is an answer for both languages: every other field, and answers saved before
    // the two boxes existed.
    public static readonly string[] Languages = ["en", "fr"];

    /// <summary>The key of a field's answer in one language, for example "signed_by_title:fr".</summary>
    public static string Key(string fieldCode, string culture) => $"{fieldCode}:{culture}";

    /// <summary>Every key a field's answers can be saved under: for both languages, then one per language.</summary>
    public static IEnumerable<string> Keys(string fieldCode) => Languages.Select(c => Key(fieldCode, c)).Prepend(fieldCode);

    /// <summary>
    /// The answer to show in <paramref name="culture"/>: the answer in that language, else the one in the other
    /// language, else the answer for both. Null when there is none.
    /// </summary>
    public static string? Answer(IReadOnlyDictionary<string, string?> values, string fieldCode, string culture)
    {
        var other = culture == "fr" ? "en" : "fr";
        // QA pre-pilot m-04: a person's title typed in English only would read « À titre de Owner de … » in the French
        // text. The French text uses a neutral French word instead; the form says the French title is missing.
        if (culture == "fr" && IsPersonTitle(fieldCode) && string.IsNullOrWhiteSpace(values.GetValueOrDefault(Key(fieldCode, "fr")))
            && !string.IsNullOrWhiteSpace(values.GetValueOrDefault(Key(fieldCode, "en"))))
            return FrenchTitleFallback;
        return new[] { Key(fieldCode, culture), Key(fieldCode, other), fieldCode }
            .Select(key => values.GetValueOrDefault(key)?.Trim())
            .FirstOrDefault(value => !string.IsNullOrEmpty(value));
    }

    /// <summary>QA pre-pilot m-04: the French text's word for a person's title given in English only. Epicene, and it
    /// fits every place a title goes (« À titre de responsable de … », « Signé par Priya Shah, responsable »).</summary>
    public const string FrenchTitleFallback = "responsable";

    /// <summary>A blank for a person's job title (signed_by_title, report_to_title, contact_title…).</summary>
    public static bool IsPersonTitle(string fieldCode) => fieldCode.EndsWith("_title", StringComparison.Ordinal);

    /// <summary>QA pre-pilot m-04: the title is given in English only, so the French text shows <see cref="FrenchTitleFallback"/>.</summary>
    public static bool FrenchTitleMissing(TemplateField field, IReadOnlyDictionary<string, string?> values) =>
        field.IsTranslatable && IsPersonTitle(field.FieldCode)
        && string.IsNullOrWhiteSpace(values.GetValueOrDefault(Key(field.FieldCode, "fr")))
        && !string.IsNullOrWhiteSpace(values.GetValueOrDefault(Key(field.FieldCode, "en")));

    /// <summary>The field where the owner types the name of the person who adopts, approves or signs the policy.</summary>
    public const string SignedByNameField = "signed_by_name";

    /// <summary>
    /// Who adopted the policy, as the "adopted on ... by ..." line shows it (QA-005): the name typed in the policy's
    /// "Adopted by (name)" box, else the account that adopted it (a policy the business wrote itself has no such box).
    /// </summary>
    /// <remarks>QA pre-pilot m-09: a policy the business wrote itself names the signer saved in key people when it was
    /// adopted (<see cref="AdoptedByNameField"/>), not the login email.</remarks>
    public static string AdoptedByName(AdoptedPolicy adopted, string culture) =>
        Answer(adopted.Values, SignedByNameField, culture)
        ?? (adopted.Values.GetValueOrDefault(AdoptedByNameField)?.Trim() is { Length: > 0 } name ? name : null)
        ?? adopted.AdoptedBy;

    /// <summary>Kept by tenant.OwnPolicy_Save: the key people's signer when an own policy was adopted (QA pre-pilot m-09).</summary>
    public const string AdoptedByNameField = "adopted_by_name";

    /// <summary>True when the field has an answer in at least one language.</summary>
    public static bool HasAnswer(IReadOnlyDictionary<string, string?> values, string fieldCode) =>
        Answer(values, fieldCode, "en") is not null;

    /// <summary>The answers as the text in <paramref name="culture"/> uses them: each field code holds its answer in that language.</summary>
    public static Dictionary<string, string?> ForCulture(IReadOnlyDictionary<string, string?> values, string culture)
    {
        var resolved = new Dictionary<string, string?>(values);
        foreach (var fieldCode in values.Keys.Select(FieldCodeOf).OfType<string>().Distinct())
            resolved[fieldCode] = Answer(values, fieldCode, culture);
        return resolved;
    }

    /// <summary>The answers to save for one field from a form: one per language for a field to translate, else one.</summary>
    public static IEnumerable<KeyValuePair<string, string>> FromForm(TemplateField field, IReadOnlyDictionary<string, string?> form) =>
        field.IsTranslatable
            ? Languages.Select(culture => KeyValuePair.Create(Key(field.FieldCode, culture), Clean(form.GetValueOrDefault(Key(field.FieldCode, culture)), field.MaxLength)))
            : [KeyValuePair.Create(field.FieldCode, Clean(form.GetValueOrDefault(field.FieldCode), field.MaxLength))];

    /// <summary>
    /// The boxes of a form for one field, filled from earlier answers, else the field's default. An earlier answer
    /// saved before the two boxes existed goes in the box of <paramref name="culture"/>, the language it was likely typed in.
    /// </summary>
    public static IEnumerable<KeyValuePair<string, string?>> ToForm(TemplateField field, IReadOnlyDictionary<string, string?> previous, string culture)
    {
        static string? Filled(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
        if (!field.IsTranslatable)
        {
            yield return KeyValuePair.Create(field.FieldCode, Filled(previous.GetValueOrDefault(field.FieldCode)) ?? field.DefaultValue);
            yield break;
        }
        var anyLanguage = Languages.Any(c => Filled(previous.GetValueOrDefault(Key(field.FieldCode, c))) is not null);
        foreach (var language in Languages)
        {
            var value = Filled(previous.GetValueOrDefault(Key(field.FieldCode, language)));
            if (!anyLanguage) value = language == culture ? Filled(previous.GetValueOrDefault(field.FieldCode)) ?? field.DefaultValue : field.DefaultValue;
            yield return KeyValuePair.Create(Key(field.FieldCode, language), value);
        }
    }

    /// <summary>
    /// Roadmap #87 (slice C): a field to translate shows the box of the page's language; the other language's box is
    /// folded. It opens when it already has an answer or an error, except for a position picked from the list
    /// (<paramref name="fromList"/>), which fills both languages: that one stays folded.
    /// </summary>
    public static bool OtherLanguageOpen(TemplateField field, IReadOnlyDictionary<string, string?> values, string culture, bool hasError, bool fromList)
    {
        if (!field.IsTranslatable) return false;
        if (hasError) return true;
        var other = culture == "fr" ? "en" : "fr";
        return !fromList && !string.IsNullOrWhiteSpace(values.GetValueOrDefault(Key(field.FieldCode, other)));
    }

    /// <summary>
    /// Fields to translate that have an answer, but none written in <paramref name="culture"/>: the text in that
    /// language shows them in the other language.
    /// </summary>
    public static IReadOnlyList<TemplateField> Untranslated(IEnumerable<TemplateField> fields, IReadOnlyDictionary<string, string?> values, string culture) =>
        fields.Where(f => f.IsTranslatable && HasAnswer(values, f.FieldCode)
                          && string.IsNullOrWhiteSpace(values.GetValueOrDefault(Key(f.FieldCode, culture))))
              .ToList();

    private static string? FieldCodeOf(string key) =>
        Languages.Select(c => ":" + c).FirstOrDefault(suffix => key.EndsWith(suffix, StringComparison.Ordinal)) is { } s
            ? key[..^s.Length]
            : null;
}

/// <summary>The order of the templates on the policies page and its "Start here" (simplify review 2026-12-16, change 6;
/// round 7: a template the owner's own policy covers is not one to adopt).</summary>
public static class PolicyList
{
    /// <summary>Required policies first, then the required ones the owner's own policy covers, then the others; the
    /// templates' own order inside each group.</summary>
    public static IReadOnlyList<PolicySummary> Ordered(IEnumerable<PolicySummary> policies) =>
        policies.OrderBy(p => !p.IsRequired ? 2 : p.IsCovered && p.AdoptedPolicyId is null ? 1 : 0).ToList();

    /// <summary>Before any template is adopted, the first one that can be adopted and that no own policy covers;
    /// null once one is adopted.</summary>
    public static string? StartHere(IEnumerable<PolicySummary> policies)
    {
        var list = policies.ToList();
        return list.Any(p => p.AdoptedPolicyId is not null) ? null
            : Ordered(list).FirstOrDefault(p => p.CanAdopt && !p.IsCovered)?.TemplateCode;
    }
}

public sealed record AdoptResult(AdoptStatus Status, int? AdoptedPolicyId = null);

/// <summary>
/// How long adopting took, to measure roadmap #87: when the form was first shown (UTC) and the way it was adopted,
/// "form" (the policy page) or "guided" (the guided pass). A measure, not evidence.
/// </summary>
public sealed record AdoptTiming(DateTime? FormOpenedUtc, string Via = AdoptTiming.Form)
{
    public const string Form = "form";
    public const string Guided = "guided";
}

/// <summary>SHA-256 of the policy text in each language, without its adoption date (see tenant.AdoptedPolicy).</summary>
public sealed record ContentHashes(byte[] En, byte[] Fr);

/// <summary>Calls the template and adoption procedures (AD-3, AD-6, AD-7).</summary>
public sealed partial class PolicyData(SqlConnectionFactory connections)
{
    private const int InvalidDateError = 50031;
    private const int FieldsMissingError = 50040;
    private const int NotCurrentError = 50041;

    public async Task<IReadOnlyList<PolicySummary>> ListAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = await connection.QueryAsync<PolicySummary>(new CommandDefinition(
            "tenant.Policy_List", new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>A template version with its fields; the current version when <paramref name="templateVersionId"/> is null.</summary>
    public async Task<TemplateVersion?> GetVersionAsync(
        string jurisdictionCode, string templateCode, int? templateVersionId = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "rules.TemplateVersion_Get",
            new { JurisdictionCode = jurisdictionCode, TemplateCode = templateCode, TemplateVersionId = templateVersionId },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        var version = await results.ReadSingleOrDefaultAsync<TemplateVersion>();
        var fields = (await results.ReadAsync<TemplateField>()).AsList();
        return version is null ? null : version with { Fields = fields };
    }

    /// <summary>Every version of a template, oldest first, including any announced for a later date.</summary>
    public async Task<IReadOnlyList<TemplateVersionInfo>> HistoryAsync(
        string jurisdictionCode, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<TemplateVersionInfo>(new CommandDefinition(
            "rules.TemplateVersion_History", new { JurisdictionCode = jurisdictionCode, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    /// <summary>
    /// The versions a business skips by moving from <paramref name="adoptedVersionId"/> to <paramref name="currentVersionId"/>,
    /// oldest first, so each reason for the change can be shown.
    /// </summary>
    public static IReadOnlyList<TemplateVersionInfo> Between(
        IReadOnlyList<TemplateVersionInfo> history, int adoptedVersionId, int currentVersionId)
    {
        var start = history.ToList().FindIndex(v => v.TemplateVersionId == adoptedVersionId);
        var end = history.ToList().FindIndex(v => v.TemplateVersionId == currentVersionId);
        return start < 0 || end <= start ? [] : history.Skip(start + 1).Take(end - start).ToList();
    }

    public async Task<AdoptedPolicy?> GetLatestAdoptionAsync(int tenantId, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<AdoptedPolicy>(new CommandDefinition(
            "tenant.AdoptedPolicy_GetLatest", new { TenantId = tenantId, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Roadmap #87, slice E: saves what the owner typed in a policy's form, not adopted yet. Empty answers are left
    /// out; nothing is saved past 32,000 characters (the form's limits keep a real draft far below).</summary>
    public async Task SaveDraftAsync(int tenantId, int userId, string templateCode, IReadOnlyDictionary<string, string?> values,
        DateOnly? adoptedOn, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(values.Where(v => !string.IsNullOrWhiteSpace(v.Value)).ToDictionary(v => v.Key, v => v.Value));
        if (json.Length > 32000) return;
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("tenant.PolicyDraft_Save", new
        {
            TenantId = tenantId, UserId = userId, TemplateCode = templateCode, ValuesJson = json,
            AdoptedOn = adoptedOn?.ToDateTime(TimeOnly.MinValue),
        }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>The draft of a policy's form, or null.</summary>
    public async Task<PolicyDraft?> GetDraftAsync(int tenantId, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<PolicyDraftRow>(new CommandDefinition(
            "tenant.PolicyDraft_Get", new { TenantId = tenantId, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        if (row is not { } draft) return null;
        var values = JsonSerializer.Deserialize<Dictionary<string, string?>>(draft.ValuesJson) ?? [];
        return new PolicyDraft(values, draft.AdoptedOn is { } on ? DateOnly.FromDateTime(on) : null, DateTime.SpecifyKind(draft.UpdatedUtc, DateTimeKind.Utc));
    }

    /// <summary>"Start over": the draft goes.</summary>
    public async Task RemoveDraftAsync(int tenantId, string templateCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("tenant.PolicyDraft_Remove", new { TenantId = tenantId, TemplateCode = templateCode },
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    /// <summary>Adopts a template version. Also marks its obligation done on <paramref name="adoptedOn"/> when it applies.</summary>
    /// <param name="hashes">The wording in each language: employees who signed the same wording before keep their signature.</param>
    public async Task<AdoptResult> AdoptAsync(
        int tenantId, int actorUserId, int templateVersionId, IReadOnlyDictionary<string, string> values, DateOnly adoptedOn,
        ContentHashes? hashes = null, CancellationToken cancellationToken = default, AdoptTiming? timing = null)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            var id = await connection.QuerySingleAsync<int>(new CommandDefinition("tenant.Policy_Adopt", new
            {
                FormOpenedUtc = timing?.FormOpenedUtc,
                AdoptedVia = timing?.Via,
                TenantId = tenantId,
                ActorUserId = actorUserId,
                TemplateVersionId = templateVersionId,
                ValuesJson = JsonSerializer.Serialize(values),
                AdoptedOn = adoptedOn.ToDateTime(TimeOnly.MinValue),
                ContentHashEn = hashes?.En,
                ContentHashFr = hashes?.Fr,
            }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return new AdoptResult(AdoptStatus.Adopted, id);
        }
        catch (SqlException ex) when (ex.Number is InvalidDateError or FieldsMissingError or NotCurrentError or Billing.BillingData.PlanRequiredError)
        {
            return new AdoptResult(ex.Number switch
            {
                InvalidDateError => AdoptStatus.InvalidDate,
                FieldsMissingError => AdoptStatus.FieldsMissing,
                Billing.BillingData.PlanRequiredError => AdoptStatus.PlanRequired,
                _ => AdoptStatus.NotCurrent,
            });
        }
    }
}

/// <summary>Roadmap #87, slice E: what the owner typed in a policy's form and has not adopted yet.</summary>
public sealed record PolicyDraft(IReadOnlyDictionary<string, string?> Values, DateOnly? AdoptedOn, DateTime UpdatedUtc);

internal sealed record PolicyDraftRow(string ValuesJson, DateTime? AdoptedOn, DateTime UpdatedUtc);
