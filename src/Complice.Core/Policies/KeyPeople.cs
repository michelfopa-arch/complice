using System.Data;
using System.Text.Json;
using Complice.Core.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Policies;

/// <summary>The people a business names once for its policies (roadmap #87, tenant.KeyPerson.RoleCode).</summary>
public static class KeyPersonRoles
{
    /// <summary>Adopts and signs the policies.</summary>
    public const string Signer = "signer";
    /// <summary>Receives reports and complaints; also answers questions about the Ontario disconnecting and monitoring policies.</summary>
    public const string Complaints = "complaints";
    /// <summary>The second person, if the first one is involved.</summary>
    public const string Alternate = "alternate";
    /// <summary>Québec: the person in charge of the protection of personal information.</summary>
    public const string PrivacyOfficer = "privacy_officer";

    /// <summary>The roles asked in a province, in the order the page asks them.</summary>
    public static IReadOnlyList<string> For(string jurisdictionCode) =>
        jurisdictionCode == "QC" ? [Signer, Complaints, Alternate, PrivacyOfficer] : [Signer, Complaints, Alternate];

    /// <summary>The roles that may be "the same person as the signer".</summary>
    public static bool CanBeSameAsSigner(string role) => role is Complaints or PrivacyOfficer;
}

/// <summary>Which part of a key person fills a blank (rules.TemplateField.KeyPersonPart).</summary>
public static class KeyPersonParts
{
    public const string Name = "name";
    public const string Position = "position";
    public const string Contact = "contact";
}

/// <summary>A position from the list (rules.Position), in English and Québec French.</summary>
public sealed record Position(string PositionCode, string NameEn, string NameFr)
{
    public string Name(string culture) => culture == "fr" ? NameFr : NameEn;

    /// <summary>Both names, the page's language first: "Owner · Personne propriétaire".</summary>
    public string Label(string culture) => culture == "fr" ? $"{NameFr} · {NameEn}" : $"{NameEn} · {NameFr}";

    /// <summary>
    /// The listed position a typed text names: its label in either order, or one of its names (case and spaces
    /// ignored). Null for free text.
    /// </summary>
    public static Position? Find(IEnumerable<Position> positions, string? text)
    {
        var typed = Normalize(text);
        if (typed.Length == 0) return null;
        return positions.FirstOrDefault(p =>
            new[] { p.NameEn, p.NameFr, p.Label("en"), p.Label("fr") }.Any(n => Normalize(n) == typed));
    }

    private static string Normalize(string? text) =>
        System.Text.RegularExpressions.Regex.Replace(text ?? "", @"\s+", " ").Trim().ToLowerInvariant();
}

/// <summary>One key person as saved, "same as the signer" filled in; or a suggestion from the latest adoptions.</summary>
public sealed record KeyPerson
{
    public string RoleCode { get; init; } = "";
    /// <summary>"signer" when this role is the same person as the signer; the name and position are then the signer's.</summary>
    public string? SameAsRole { get; init; }
    public string? FullName { get; init; }
    public string? PositionCode { get; init; }
    public string? PositionEn { get; init; }
    public string? PositionFr { get; init; }
    /// <summary>The privacy officer's published email address or phone number.</summary>
    public string? Contact { get; init; }
    /// <summary>When it was last saved (UTC). Null for a suggestion.</summary>
    public DateTime? UpdatedUtc { get; init; }
    /// <summary>Not saved: read from the business's latest adopted policies (tenant.KeyPeople_Get).</summary>
    public bool IsSuggestion { get; init; }

    /// <summary>The position in <paramref name="culture"/>, else in the other language.</summary>
    public string? Position(string culture) => culture == "fr" ? PositionFr ?? PositionEn : PositionEn ?? PositionFr;
}

/// <summary>A business's key people: saved ones, or suggestions until the owner saves.</summary>
public sealed record KeyPeople(IReadOnlyList<KeyPerson> People)
{
    public static readonly KeyPeople None = new([]);

    /// <summary>True once the owner saved the key people at least once.</summary>
    public bool IsSaved => People.Any(p => !p.IsSuggestion);

    public KeyPerson? Get(string role) => People.FirstOrDefault(p => p.RoleCode == role);
}

/// <summary>What the owner typed for one role. A role with no name and no "same as" is removed.</summary>
public sealed record KeyPersonInput(
    string Role, string? SameAs, string? FullName, string? PositionCode, string? PositionEn, string? PositionFr, string? Contact);

/// <summary>Reads and saves key people and the positions list (roadmap #87).</summary>
public sealed class KeyPeopleData(SqlConnectionFactory connections)
{
    private const int InvalidError = 50122;

    public async Task<IReadOnlyList<Position>> PositionsAsync(string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<Position>(new CommandDefinition("rules.Position_List",
            new { JurisdictionCode = jurisdictionCode }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>The saved key people, else suggestions from the latest adoptions (nothing is written).</summary>
    public async Task<KeyPeople> GetAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        var rows = (await connection.QueryAsync<KeyPerson>(new CommandDefinition("tenant.KeyPeople_Get",
            new { TenantId = tenantId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
        return new KeyPeople(rows);
    }

    /// <summary>Saves the roles given. False when the database refuses them (unknown role or position, too long).</summary>
    public async Task<bool> SaveAsync(int tenantId, int actorUserId, IEnumerable<KeyPersonInput> people, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(people.Select(p => new
        {
            role = p.Role, sameAs = p.SameAs, fullName = p.FullName, positionCode = p.PositionCode,
            positionEn = p.PositionEn, positionFr = p.PositionFr, contact = p.Contact,
        }));
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition("tenant.KeyPeople_Save",
                new { TenantId = tenantId, ActorUserId = actorUserId, PeopleJson = json },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return true;
        }
        catch (SqlException ex) when (ex.Number == InvalidError)
        {
            return false;
        }
    }
}

/// <summary>
/// QT18-04: "Same person as above" on a policy form. In a small business the person who receives complaints is often
/// the one who adopts the policy: one tap copies the name and job title typed for the complaints person (above) into
/// the "Adopted by" blanks. Only for a form where the complaints person's name comes before the signer's name.
/// </summary>
public static class SamePersonAsAbove
{
    /// <summary>The form keys to copy, from the complaints person to the signer. Empty when the form has no such pair.</summary>
    public static IReadOnlyList<(string From, string To)> KeyPairs(IReadOnlyList<TemplateField> fields)
    {
        int Index(TemplateField field) => fields.ToList().IndexOf(field);
        var pairs = new List<(string, string)>();
        var hasName = false;
        foreach (var to in fields.Where(f => f.KeyPersonRole == KeyPersonRoles.Signer))
        {
            var from = fields.FirstOrDefault(f => f.KeyPersonRole == KeyPersonRoles.Complaints && f.KeyPersonPart == to.KeyPersonPart);
            if (from is null || Index(from) > Index(to)) continue;
            hasName |= to.KeyPersonPart == KeyPersonParts.Name;
            if (to.IsTranslatable)
                pairs.AddRange(PolicyValues.Languages.Select(language =>
                    (from.IsTranslatable ? PolicyValues.Key(from.FieldCode, language) : from.FieldCode, PolicyValues.Key(to.FieldCode, language))));
            else pairs.Add((from.IsTranslatable ? PolicyValues.Key(from.FieldCode, "en") : from.FieldCode, to.FieldCode));
        }
        return hasName ? pairs : [];
    }

    /// <summary>The blank that shows the "Same person as above" button: the signer's name. Null when the form has none.</summary>
    public static string? ButtonField(IReadOnlyList<TemplateField> fields) =>
        KeyPairs(fields).Count == 0 ? null
            : fields.First(f => f.KeyPersonRole == KeyPersonRoles.Signer && f.KeyPersonPart == KeyPersonParts.Name).FieldCode;

    /// <summary>Copies the complaints person's answers into the signer's blanks (the button without JavaScript).</summary>
    public static void Copy(IReadOnlyList<TemplateField> fields, IDictionary<string, string?> values)
    {
        foreach (var (from, to) in KeyPairs(fields))
            values[to] = values.TryGetValue(from, out var value) ? value : null;
    }
}

/// <summary>The answers a policy form opens with, and which ones came from key people (roadmap #87).</summary>
/// <param name="FromKeyPeople">Field codes filled from key people (saved or suggested).</param>
/// <param name="FromList">Field codes of a position picked from the list: both languages are filled.</param>
public sealed record PolicyPrefill(
    Dictionary<string, string?> Values, IReadOnlySet<string> FromKeyPeople, IReadOnlySet<string> FromList)
{
    /// <summary>
    /// The prefill rule of the design (docs/design/fast-adoption-and-signing.md): for a field with a key person, the key
    /// person if they were saved after the latest adoption of this template (or suggested, when the template was never
    /// adopted), else the latest adoption's answer; for any other field, the latest adoption's answer; else the default.
    /// </summary>
    public static PolicyPrefill For(TemplateVersion template, AdoptedPolicy? latest, KeyPeople people, string culture)
    {
        var values = template.Fields.SelectMany(f => PolicyValues.ToForm(f, latest?.Values ?? [], culture)).ToDictionary();
        var fromKeyPeople = new HashSet<string>();
        var fromList = new HashSet<string>();
        foreach (var field in template.Fields)
        {
            if (field.KeyPersonRole is not { } role || people.Get(role) is not { } person) continue;
            var use = person.IsSuggestion
                ? latest is null
                : latest is null || person.UpdatedUtc > latest.AdoptedUtc;
            if (!use) continue;

            var filled = Fill(field, person, values);
            if (!filled) continue;
            fromKeyPeople.Add(field.FieldCode);
            if (field.KeyPersonPart == KeyPersonParts.Position && person.PositionCode is not null && field.IsTranslatable)
                fromList.Add(field.FieldCode);
        }
        return new PolicyPrefill(values, fromKeyPeople, fromList);
    }

    /// <summary>
    /// The prefill sources still true for the answers now in the form: a field the owner changed is no longer "from key
    /// people". Used after a post (preview, refused adoption), where only the typed answers come back.
    /// </summary>
    public PolicyPrefill StillMatching(IReadOnlyDictionary<string, string?> form)
    {
        bool Same(string code) => Values.Where(kv => kv.Key == code || kv.Key.StartsWith(code + ":", StringComparison.Ordinal))
            .All(kv => (kv.Value ?? "").Trim() == (form.GetValueOrDefault(kv.Key) ?? "").Trim());
        return this with
        {
            FromKeyPeople = FromKeyPeople.Where(Same).ToHashSet(),
            FromList = FromList.Where(Same).ToHashSet(),
        };
    }

    private static bool Fill(TemplateField field, KeyPerson person, Dictionary<string, string?> values)
    {
        switch (field.KeyPersonPart)
        {
            case KeyPersonParts.Name when !string.IsNullOrWhiteSpace(person.FullName):
                SetBoth(field, values, person.FullName, person.FullName);
                return true;
            case KeyPersonParts.Contact when !string.IsNullOrWhiteSpace(person.Contact):
                SetBoth(field, values, person.Contact, person.Contact);
                return true;
            case KeyPersonParts.Position when person.PositionEn is not null || person.PositionFr is not null:
                if (field.IsTranslatable)
                {
                    values[PolicyValues.Key(field.FieldCode, "en")] = person.PositionEn;
                    values[PolicyValues.Key(field.FieldCode, "fr")] = person.PositionFr;
                }
                else values[field.FieldCode] = person.PositionEn ?? person.PositionFr;
                return true;
            default:
                return false;
        }
    }

    private static void SetBoth(TemplateField field, Dictionary<string, string?> values, string? en, string? fr)
    {
        if (field.IsTranslatable)
        {
            values[PolicyValues.Key(field.FieldCode, "en")] = en;
            values[PolicyValues.Key(field.FieldCode, "fr")] = fr;
        }
        else values[field.FieldCode] = en;
    }
}
