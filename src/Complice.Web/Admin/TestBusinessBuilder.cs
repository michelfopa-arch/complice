using Complice.Core.Admin;
using Complice.Core.Auth;
using Complice.Core.Employees;
using Complice.Core.Jurisdictions;
using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Subcontractors;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Complice.Web.Localization;
using Complice.Web.Signing;

namespace Complice.Web.Admin;

/// <param name="Filled">False: the business exists but a step of its content failed (logged). A new reset starts over.</param>
public sealed record BuildTestResult(ResetTestStatus Status, bool Filled = false);

/// <summary>
/// The operator's test business of a province (roadmap item 116): created or reset empty by <see cref="TestBusinessData"/>,
/// then filled by the same services as the pages a customer uses, so it holds exactly what a customer's would. Every
/// name is invented and every address is at example.ca; nothing is emailed to them (tenant.Tenant.IsTest).
/// </summary>
public sealed class TestBusinessBuilder(
    TestBusinessData tests, EmployeeData employees, KeyPeopleData keyPeople, PolicyData policies, PolicyQuiz quiz, SigningRequests signing,
    TrainingData training, PosterData posters, SubcontractorData subcontractors, JurisdictionOptions jurisdictions, ILogger<TestBusinessBuilder> logger)
{
    /// <summary>Whether the province has a test business.</summary>
    public static bool IsOffered(string jurisdictionCode) => Samples.ContainsKey(jurisdictionCode);

    /// <param name="shownTenantId">The test business shown on the page (deleted and made again); null when it showed none.</param>
    public async Task<BuildTestResult> BuildAsync(string jurisdictionCode, int? shownTenantId, CancellationToken cancellationToken = default)
    {
        if (!Samples.TryGetValue(jurisdictionCode, out var sample)) return new BuildTestResult(ResetTestStatus.NotAvailable);
        var reset = await tests.ResetAsync(jurisdictionCode, sample.LegalName, sample.Culture, sample.Answers, shownTenantId, cancellationToken);
        if (reset is not { Status: ResetTestStatus.Ready, Owner: { } owner }) return new BuildTestResult(reset.Status);
        try
        {
            await FillAsync(sample, jurisdictionCode, owner, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The {Jurisdiction} test business was created but not filled.", jurisdictionCode);
            return new BuildTestResult(ResetTestStatus.Ready);
        }
        logger.LogInformation("The {Jurisdiction} test business was made ready.", jurisdictionCode);
        return new BuildTestResult(ResetTestStatus.Ready, Filled: true);
    }

    private async Task FillAsync(Sample sample, string jurisdiction, SignedInUser owner, CancellationToken cancellationToken)
    {
        var tenantId = owner.TenantId ?? throw new InvalidOperationException("The test business has no id.");
        var userId = owner.UserId;
        var today = OntarioClock.Today;
        var adoptedOn = today.AddDays(-30);

        async Task<int> PersonAsync(Person p, bool isNewHire = false)
        {
            var saved = await employees.SaveAsync(tenantId, null, p.Name, p.Email, p.Job, sample.Culture, today.AddDays(-p.StartedDaysAgo),
                cancellationToken, addedAsNewHire: isNewHire);
            Expect(saved.Status, SaveEmployeeStatus.Saved, p.Name);
            return saved.EmployeeId!.Value;
        }
        var signs = await PersonAsync(sample.Signs);
        var paper = await PersonAsync(sample.SignsOnPaper);
        await PersonAsync(sample.Pending);
        await PersonAsync(sample.NewHire, isNewHire: true);

        if (!await keyPeople.SaveAsync(tenantId, userId, sample.KeyPeople, cancellationToken))
            throw new InvalidOperationException("The key people were refused.");
        var people = await keyPeople.GetAsync(tenantId, cancellationToken);
        foreach (var code in sample.Policies)
            await AdoptAsync(sample, jurisdiction, tenantId, userId, code, people, adoptedOn, cancellationToken);

        // A link for everyone with an address (nothing is emailed): one person has signed, the others still have to.
        var requests = await signing.BuildAsync(tenantId, jurisdiction, sample.LegalName,
            (culture, token) => SiteLinks.Signing(jurisdictions, jurisdiction, culture, token), cancellationToken: cancellationToken);
        await employees.RequestSignaturesAsync(tenantId, userId, null, requests, cancellationToken);
        await SignAllAsync(sample, jurisdiction, tenantId, requests.Single(r => r.EmployeeId == signs).Token, cancellationToken);

        // The person without an address signed the combined sheet.
        var onPaper = (await employees.PendingAsync(tenantId, cancellationToken)).Where(p => p.EmployeeId == paper).Select(p => p.AdoptedPolicyId).ToList();
        var (sheet, _) = await employees.RecordPaperSheetAsync(
            tenantId, userId, new NewPaperSheet(paper, onPaper, today.AddDays(-3), sample.Culture, null), cancellationToken);
        Expect(sheet, SignatureActionStatus.Done, "paper sheet");

        // A first aid certificate (valid three years) that ends in 25 days, and in Ontario the awareness course of two people.
        Expect((await training.AddManyAsync(tenantId, userId, new NewTrainingSession([signs], "first_aid",
            today.AddDays(25).AddMonths(-36), null, sample.FirstAidProvider, null), cancellationToken)).Status, AddTrainingStatus.Added, "first aid");
        if (sample.StaffCourse is { } course)
            Expect((await training.AddManyAsync(tenantId, userId, new NewTrainingSession([signs, paper], course,
                today.AddDays(-45), null, null, null), cancellationToken)).Status, AddTrainingStatus.Added, course);

        Expect(await posters.AddAsync(tenantId, userId, new NewPosterRecord(sample.Poster, true, today.AddDays(-10), sample.PosterLocation, null),
            cancellationToken), AddPosterStatus.Added, sample.Poster);

        var contractor = await subcontractors.AddAsync(tenantId, userId, sample.Subcontractor, sample.SubcontractorEmail, null, cancellationToken);
        Expect(contractor.Status, SubcontractorResultStatus.Saved, "subcontractor");
        Expect((await subcontractors.AddDocumentAsync(tenantId, userId, new NewSubcontractorDocument(
            contractor.Id!.Value, sample.SubcontractorDocument, today.AddDays(-70), today.AddDays(20), null), cancellationToken)).Status,
            SubcontractorResultStatus.Saved, sample.SubcontractorDocument);
    }

    /// <summary>Adopts a policy as the form does: the key people's names, the sample's answers, the business name.</summary>
    private async Task AdoptAsync(Sample sample, string jurisdiction, int tenantId, int userId, string code, KeyPeople people,
        DateOnly adoptedOn, CancellationToken cancellationToken)
    {
        var template = await policies.GetVersionAsync(jurisdiction, code, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException($"The template {code} has no current version.");
        var form = PolicyPrefill.For(template, null, people, sample.Culture).Values;
        foreach (var field in template.Fields)
            if (sample.PolicyAnswers.TryGetValue(field.FieldCode, out var answer))
                form[field.IsTranslatable ? PolicyValues.Key(field.FieldCode, sample.Culture) : field.FieldCode] = answer;

        var values = template.Fields.SelectMany(f => PolicyValues.FromForm(f, form)).ToDictionary(a => a.Key, a => a.Value);
        values[TemplateRenderer.PreparedOnField] = PolicyValues.PreparedOn(null, adoptedOn);
        values[TemplateRenderer.BusinessNameField] = sample.LegalName;
        var hashes = PolicyText.ContentHashes(template, values.ToDictionary(v => v.Key, v => (string?)v.Value), sample.LegalName);
        var result = await policies.AdoptAsync(tenantId, userId, template.TemplateVersionId, values, adoptedOn, hashes, cancellationToken);
        Expect(result.Status, AdoptStatus.Adopted, code);
    }

    /// <summary>Signs everything behind a link as the signing page does: the text in the person's language, the quiz passed, the name typed.</summary>
    private async Task SignAllAsync(Sample sample, string jurisdiction, int tenantId, string token, CancellationToken cancellationToken)
    {
        var bundle = await employees.GetSigningBundleAsync(token, cancellationToken) ?? throw new InvalidOperationException("The signing link does not open.");
        foreach (var policy in bundle.Pending)
        {
            var version = await policies.GetVersionAsync(jurisdiction, policy.TemplateCode, policy.TemplateVersionId, cancellationToken)
                ?? throw new InvalidOperationException($"The adopted version of {policy.TemplateCode} is missing.");
            var text = TemplateRenderer.ToPlainText(PolicyText.Render(
                version, policy.Values, bundle.LegalName, policy.AdoptedOn, sample.Culture));
            var answers = (await quiz.ForTemplateAsync(jurisdiction, policy.TemplateCode, cancellationToken))
                .ToDictionary(q => q.QuestionCode, q => q.Choices.First(c => c.IsCorrect).ChoiceCode);
            var status = await employees.SignAsync(tenantId, token, bundle.FullName, sample.Culture, text, null, null, answers,
                policy.AdoptedPolicyId, EmployeeData.HashDocument(text), cancellationToken);
            Expect(status, SignStatus.Signed, policy.TemplateCode);
        }
    }

    private static void Expect<T>(T actual, T expected, string what) where T : struct, Enum
    {
        if (!EqualityComparer<T>.Default.Equals(actual, expected)) throw new InvalidOperationException($"{what}: {actual} instead of {expected}.");
    }

    private sealed record Person(string Name, string? Email, string Job, int StartedDaysAgo);

    /// <summary>One province's invented business, in the province's language.</summary>
    private sealed record Sample
    {
        public required string LegalName { get; init; }
        public required string Culture { get; init; }
        /// <summary>The set-up questions.</summary>
        public required Dictionary<string, string> Answers { get; init; }
        public required Person Signs { get; init; }
        public required Person SignsOnPaper { get; init; }
        public required Person Pending { get; init; }
        public required Person NewHire { get; init; }
        public required KeyPersonInput[] KeyPeople { get; init; }
        public required string[] Policies { get; init; }
        /// <summary>The policy boxes the key people do not fill, by field code.</summary>
        public required Dictionary<string, string> PolicyAnswers { get; init; }
        public required string FirstAidProvider { get; init; }
        public string? StaffCourse { get; init; }
        public required string Poster { get; init; }
        public required string PosterLocation { get; init; }
        public required string Subcontractor { get; init; }
        public required string SubcontractorEmail { get; init; }
        public required string SubcontractorDocument { get; init; }
    }

    private static KeyPersonInput Key(string role, string name, string position) => new(role, null, name, position, null, null, null);

    private static readonly Dictionary<string, Sample> Samples = new()
    {
        ["QC"] = new Sample
        {
            LegalName = "Boulangerie Essai inc.",
            Culture = "fr",
            Answers = new()
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "food",
                ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "yes",
            },
            Signs = new("Camille Fictif", "camille.fictif@example.ca", "Gestionnaire", 900),
            SignsOnPaper = new("Sacha Modèle", null, "Boulangerie", 500),
            Pending = new("Alex Inventé", "alex.invente@example.ca", "Service au comptoir", 60),
            NewHire = new("Charlie Imaginaire", "charlie.imaginaire@example.ca", "Service au comptoir", 5),
            KeyPeople =
            [
                Key(KeyPersonRoles.Signer, "Dominique Exemple", "owner"),
                Key(KeyPersonRoles.Complaints, "Camille Fictif", "manager"),
                Key(KeyPersonRoles.Alternate, "Dominique Exemple", "owner"),
                new(KeyPersonRoles.PrivacyOfficer, KeyPersonRoles.Signer, null, null, null, null, "renseignements@example.ca"),
            ],
            Policies = ["harassment_policy", "prevention_action_plan", "privacy_policy"],
            PolicyAnswers = new()
            {
                ["liaison_name"] = "Camille Fictif",
                ["risks"] = "- Planchers glissants\n- Fours et plaques chaudes\n- Sacs de farine lourds",
                ["measures"] = "- Tapis antidérapants et nettoyage immédiat des dégâts\u00a0: dès maintenant\n- Gants résistants à la chaleur près des fours\u00a0: dès maintenant\n- Chariot pour les sacs de farine\u00a0: d'ici trois mois",
                ["controls"] = "- La personne propriétaire fait le tour de la boulangerie chaque mois",
                ["ppe"] = "- Gants résistants à la chaleur\n- Chaussures antidérapantes",
                ["training"] = "- Soulever des charges de façon sécuritaire, à l'embauche\n- Utiliser les fours, à l'embauche",
                ["information_collected"] = "- Nom, adresse et téléphone du personnel\n- Numéro d'assurance sociale, pour la paie\n- Coordonnées bancaires, pour le dépôt direct",
                ["purposes"] = "- Payer le personnel\n- Produire les relevés de paie",
                ["outside_quebec"] = "Aucun",
                ["retention"] = "- Pendant l'emploi, puis le temps exigé pour les dossiers de paie",
            },
            FirstAidProvider = "Formation Exemple",
            Poster = "first_aid_signs",
            PosterLocation = "Arrière-boutique, près de la porte du personnel",
            Subcontractor = "Entretien Modèle inc.",
            SubcontractorEmail = "entretien.modele@example.ca",
            SubcontractorDocument = SubcontractorDocuments.CnesstAttestation,
        },
        ["ON"] = new Sample
        {
            LegalName = "Test Hardware Ltd.",
            Culture = "en",
            Answers = new()
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "yes",
            },
            Signs = new("Riley Example", "riley.example@example.ca", "Store manager", 900),
            SignsOnPaper = new("Casey Placeholder", null, "Stock room", 500),
            Pending = new("Morgan Madeup", "morgan.madeup@example.ca", "Cashier", 60),
            NewHire = new("Avery Invented", "avery.invented@example.ca", "Cashier", 5),
            KeyPeople =
            [
                Key(KeyPersonRoles.Signer, "Jordan Sample", "owner"),
                Key(KeyPersonRoles.Complaints, "Riley Example", "manager"),
                Key(KeyPersonRoles.Alternate, "Jordan Sample", "owner"),
            ],
            Policies = ["ohs_policy", "harassment_policy", "violence_policy"],
            PolicyAnswers = new() { ["emergency_contact"] = "911" },
            FirstAidProvider = "Sample Training",
            StaffCourse = "awareness_worker",
            Poster = "ohs_poster",
            PosterLocation = "Staff room, by the time clock",
            Subcontractor = "Placeholder Cleaning Ltd.",
            SubcontractorEmail = "placeholder.cleaning@example.ca",
            SubcontractorDocument = SubcontractorDocuments.WsibClearance,
        },
    };
}
