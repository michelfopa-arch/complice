using Complice.Core.Auth;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>A policy in force as the "read and sign" emails list it: its title and the minutes to read it, per language.</summary>
public sealed record PolicyToRead(int AdoptedPolicyId, string TitleEn, string TitleFr, int MinutesEn, int MinutesFr, int Order)
{
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;
    public int Minutes(string culture) => culture == "fr" ? MinutesFr : MinutesEn;
}

/// <summary>
/// A policy on one person's combined sign-off sheet (roadmap #87): its adopted text in each language and the
/// fingerprint printed beside it, which ties the paper to the exact text (the same hash as an electronic signature).
/// </summary>
public sealed record SheetPolicy(string TemplateCode, TemplateVersion Version, AdoptedPolicy Adopted)
{
    /// <summary>Characters of the fingerprint printed on the sheet.</summary>
    public const int FingerprintLength = 8;

    public int AdoptedPolicyId => Adopted.AdoptedPolicyId;
    public string Title(string culture) => Version.Title(culture);

    public IReadOnlyList<DocumentBlock> Document(string culture) =>
        PolicyText.Render(Version, Adopted.Values, Adopted.LegalName, Adopted.AdoptedOn, culture);

    /// <summary>The first characters of the SHA-256 of the text in <paramref name="culture"/>, in lower case.</summary>
    public string Fingerprint(string culture) =>
        Convert.ToHexString(EmployeeData.HashDocument(TemplateRenderer.ToPlainText(Document(culture))))[..FingerprintLength].ToLowerInvariant();
}

/// <summary>
/// Builds the per-person "read and sign" emails (roadmap #87): one email and one link per person, listing what they
/// have to sign (tenant.fn_PendingSignatures). The tokens stay here; only their hashes reach the database.
/// </summary>
public sealed class SigningRequests(EmployeeData employees, PolicyData policies, PolicyQuiz quiz, NewHireData newHires, IStringLocalizer<SharedResource> t,
    Complice.Core.Training.OwnTrainingData? ownTrainings = null)
{
    /// <summary>The policies in force, in the list's order, with their title and reading time in each language.</summary>
    public async Task<IReadOnlyDictionary<int, PolicyToRead>> PoliciesAsync(int tenantId, string jurisdictionCode, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<int, PolicyToRead>();
        var order = 0;
        foreach (var summary in await policies.InForceAsync(tenantId, cancellationToken))
        {
            if (summary.AdoptedPolicyId is not { } id) continue;
            var adopted = await policies.GetLatestAdoptionAsync(tenantId, summary.TemplateCode, cancellationToken);
            if (adopted is null) continue;
            var version = await policies.VersionOfAsync(jurisdictionCode, summary.TemplateCode, adopted, cancellationToken);
            if (version is null) continue;
            var questions = version.IsOwn ? 0 : (await quiz.ForTemplateAsync(jurisdictionCode, summary.TemplateCode, cancellationToken)).Count;
            int MinutesIn(string culture) => SigningBundleEmail.Minutes(
                SigningBundleEmail.Words(TemplateRenderer.ToPlainText(PolicyText.Render(version, adopted.Values, adopted.LegalName, adopted.AdoptedOn, culture))),
                questions);
            result[id] = new PolicyToRead(id, version.Title("en"), version.Title("fr"), MinutesIn("en"), MinutesIn("fr"), order++);
        }
        return result;
    }

    /// <summary>
    /// The policies in force with their adopted text, in the list's order, for one person's combined sign-off sheet
    /// (roadmap #87). <paramref name="only"/>: keep these adopted policies (the ones the person has to sign).
    /// </summary>
    public async Task<IReadOnlyList<SheetPolicy>> SheetPoliciesAsync(
        int tenantId, string jurisdictionCode, IReadOnlyCollection<int> only, CancellationToken cancellationToken = default)
    {
        var result = new List<SheetPolicy>();
        foreach (var summary in await policies.InForceAsync(tenantId, cancellationToken))
        {
            if (summary.AdoptedPolicyId is not { } id || !only.Contains(id)) continue;
            var adopted = await policies.GetLatestAdoptionAsync(tenantId, summary.TemplateCode, cancellationToken);
            if (adopted is null || adopted.AdoptedPolicyId != id) continue;
            var version = await policies.VersionOfAsync(jurisdictionCode, summary.TemplateCode, adopted, cancellationToken);
            if (version is not null) result.Add(new SheetPolicy(summary.TemplateCode, version, adopted));
        }
        return result;
    }

    /// <summary>
    /// One email per active person with an email address and something to sign; with <paramref name="onlyForPolicy"/>,
    /// only the people who have that policy to sign (their email still lists everything they have to sign).
    /// <paramref name="linkFor"/> makes the address of the signing page from the employee's language and the token.
    /// <paramref name="onlyPeople"/>: only these employees (the people checked on "Signatures by person").
    /// <paramref name="kind"/>: a request from the owner, an automatic reminder or a renewed link (slice G).
    /// Simplify review 2026-12-16 (change 3): the owner's request to a new hire whose link opens on their rights
    /// (<see cref="SigningBundle.ShowsRights"/>) is their new-hire pack email, the only way a pack is sent.
    /// </summary>
    public async Task<IReadOnlyList<SignatureRequest>> BuildAsync(
        int tenantId, string jurisdictionCode, string businessName, Func<string, string, string> linkFor, int? onlyForPolicy = null,
        CancellationToken cancellationToken = default, IReadOnlySet<int>? onlyPeople = null, SigningEmailKind kind = SigningEmailKind.Request)
    {
        var people = (await employees.ListAsync(tenantId, cancellationToken: cancellationToken))
            .Where(e => e.Email is not null).ToDictionary(e => e.EmployeeId);
        var pending = await employees.PendingAsync(tenantId, cancellationToken);
        // Roadmap #39: the same email lists the trainings the person has to take (not for one policy's button).
        var trainings = onlyForPolicy is null && ownTrainings is not null
            ? (await ownTrainings.PendingAsync(tenantId, cancellationToken)).ToLookup(p => p.EmployeeId)
            : Enumerable.Empty<Complice.Core.Training.PendingTraining>().ToLookup(p => p.EmployeeId);
        if (!pending.Any(p => people.ContainsKey(p.EmployeeId)) && !trainings.Any(g => people.ContainsKey(g.Key))) return [];
        var toRead = await PoliciesAsync(tenantId, jurisdictionCode, cancellationToken);
        var today = OntarioClock.Today;
        var packFor = kind == SigningEmailKind.Request
            ? (await newHires.ListAsync(tenantId, null, cancellationToken))
                .Where(h => NewHireData.IsNewHire(h) && today <= DateOnly.FromDateTime(h.StartedOn).AddDays(NewHireData.EsaPosterDays))
                .ToDictionary(h => h.EmployeeId)
            : [];

        var requests = new List<SignatureRequest>();
        var byPerson = pending.ToLookup(p => p.EmployeeId);
        foreach (var personId in pending.Select(p => p.EmployeeId).Concat(trainings.Select(g => g.Key)).Distinct())
        {
            var person = byPerson[personId];
            if (!people.TryGetValue(personId, out var employee)) continue;
            if (onlyPeople is not null && !onlyPeople.Contains(personId)) continue;
            if (onlyForPolicy is { } only && person.All(p => p.AdoptedPolicyId != only)) continue;
            var list = person.Select(p => toRead.GetValueOrDefault(p.AdoptedPolicyId)).OfType<PolicyToRead>().OrderBy(p => p.Order).ToList();
            var toTake = trainings[personId].ToList();
            if (list.Count == 0 && toTake.Count == 0) continue;

            var language = employee.PreferredCulture;
            var token = LoginCodes.GenerateLinkToken();
            var titles = list.Select(p => p.Title(language))
                .Concat(toTake.Select(x => TrainingTitle(language, x.Title))).ToList();
            var minutes = list.Sum(p => p.Minutes(language)) + toTake.Sum(x => x.Minutes);
            var isPack = packFor.TryGetValue(employee.EmployeeId, out var hire);
            var (subject, html, text) = isPack
                ? NewHirePackEmail.Build(t, language, jurisdictionCode, businessName, employee.FullName, titles, linkFor(language, token),
                    DateOnly.FromDateTime(hire!.StartedOn))
                : SigningBundleEmail.Build(t, language, jurisdictionCode, businessName, employee.FullName,
                    titles, minutes, linkFor(language, token), kind, withTraining: toTake.Count > 0);
            requests.Add(new SignatureRequest(employee.EmployeeId, token, subject, html, text, isPack));
        }
        return requests;
    }

    /// <summary>"Training: Forklift safety" / « Formation : Sécurité des chariots élévateurs », as the emails list it.</summary>
    private string TrainingTitle(string language, string title)
    {
        var (culture, uiCulture) = (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture);
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try { return t["OwnTrainingEmailItem", title].Value; }
        finally { (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture) = (culture, uiCulture); }
    }
}
