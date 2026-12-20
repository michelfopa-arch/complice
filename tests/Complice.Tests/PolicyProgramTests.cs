using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// Legal review 2026-12-19, A1: in Ontario the policy and the program that carries it out are two obligations. Adopting
/// a policy marks only the policy; Complice has no program template, so the owner marks the program done.
/// </summary>
public class PolicyProgramTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private static readonly string[] Programs = ["ohs_program", "violence_program", "harassment_program"];

    private readonly ObligationData _obligations = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<(int UserId, int TenantId)> _made = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        foreach (var (userId, tenantId) in _made)
            await connection.ExecuteAsync("""
                UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { UserId = userId, TenantId = tenantId });
    }

    private static Dictionary<string, string> Ontario(string headcount) => new()
    {
        ["all_in_province"] = "yes", ["headcount"] = headcount, ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    private static readonly Dictionary<string, string> Quebec = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "food",
        ["unionized"] = "no", ["payroll_2m"] = "no", ["subcontractors"] = "no",
    };

    private async Task<(int UserId, int TenantId)> BusinessAsync(string jurisdiction, Dictionary<string, string> answers)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>("INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)",
            new { Email = $"program-{_made.Count}-{_suffix}@test.complice.local" });
        var created = await new BusinessData(Connections).CreateAsync(userId, jurisdiction, "Program Test", "en", answers);
        var made = (userId, created.User!.TenantId!.Value);
        _made.Add(made);
        return made;
    }

    private async Task AdoptAsync(string jurisdiction, int userId, int tenantId, string code)
    {
        var template = (await _policies.GetVersionAsync(jurisdiction, code))!;
        Assert.Equal(AdoptStatus.Adopted, (await _policies.AdoptAsync(tenantId, userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, _ => "x"), Today)).Status);
    }

    /// <summary>Version 2026.5: the program may still be to do, so the policy says who is responsible for it and never
    /// that it exists.</summary>
    [Theory]
    [InlineData("violence_policy", "We are responsible for developing and maintaining a workplace violence program", "Il nous revient d'élaborer et de maintenir un programme sur la violence au travail")]
    [InlineData("ohs_policy", "We are responsible for developing and maintaining a program that carries it out.", "Il nous revient d'élaborer et de maintenir un programme qui la met en œuvre.")]
    public async Task The_policy_text_does_not_say_that_the_program_exists(string code, string en, string fr)
    {
        var version = (await _policies.GetVersionAsync("ON", code))!;
        Assert.Contains(en, version.BodyEn);
        Assert.Contains(fr, version.BodyFr);
        foreach (var claim in new[] { "We have a workplace violence program", "A program carries it out", "We assess the risks" })
            Assert.DoesNotContain(claim, version.BodyEn);
        foreach (var claim in new[] { "applique cette politique", "Un programme l'applique", "Nous évaluons les risques" })
            Assert.DoesNotContain(claim, version.BodyFr);
    }

    /// <summary>Québec 2026.5, read against the sexual violence regulation (O.C. 741-2026, roadmap #118): the right to
    /// be accompanied (s. 8), written information to all staff (s. 3), secondary victimization (s. 10), training every
    /// 3 years from 2028 (ss. 4 to 6) and an impartial designated person with the skills (s. 9).</summary>
    [Fact]
    public async Task The_Quebec_harassment_policy_carries_the_sexual_violence_regulation()
    {
        var version = (await _policies.GetVersionAsync("QC", "harassment_policy"))!;
        Assert.Equal("2026.5", version.VersionLabel);
        foreach (var line in new[]
        {
            "You can be accompanied by a person of your choice when you make a complaint or a report",
            "We give all staff, in writing, information on the risks of sexual violence identified in our workplace",
            "such as secondary victimization",
            "By May 27, 2028 at the latest, and then at least every 3 years",
            "makes sure these persons act impartially",
        })
            Assert.Contains(line, version.BodyEn);
        foreach (var line in new[]
        {
            "Une personne de votre choix peut vous accompagner quand vous faites une plainte ou un signalement",
            "Nous remettons par écrit à tout le personnel de l'information sur les risques de violence à caractère sexuel",
            "comme la victimisation secondaire",
            "Au plus tard le 27 mai 2028, puis au moins tous les 3 ans",
            "s'assure que ces personnes agissent de façon impartiale",
        })
            Assert.Contains(line, version.BodyFr);
    }

    /// <summary>QA 2026-12-20 (M-02): the second designated person is optional in Québec, so the quiz's right answer
    /// also holds for a business that names only one: the CNESST complaint, which the policy always states.</summary>
    [Fact]
    public async Task The_Quebec_quiz_answer_holds_without_a_second_designated_person()
    {
        await using var connection = await Connections.OpenAsync();
        var right = await connection.QuerySingleAsync<(string En, string Fr)>("""
            SELECT TextEn AS En, TextFr AS Fr FROM rules.PolicyQuestionChoice
            WHERE JurisdictionCode = 'QC' AND TemplateCode = 'harassment_policy' AND QuestionCode = 'alternate' AND IsCorrect = 1
            """);
        Assert.Contains("file a complaint with the CNESST", right.En);
        Assert.Contains("porter plainte à la CNESST", right.Fr);
        var version = (await _policies.GetVersionAsync("QC", "harassment_policy"))!;
        Assert.Contains("filing a complaint with the CNESST", version.BodyEn);
    }

    /// <summary>Québec 2026.5 program and action plan (regulation O.C. 741-2026, ss. 2 and 3): the risks of sexual
    /// violence are part of the risks identified, and the risks field says so.</summary>
    [Theory]
    [InlineData("prevention_program")]
    [InlineData("prevention_action_plan")]
    public async Task The_Quebec_prevention_documents_include_the_risks_of_sexual_violence(string code)
    {
        var version = (await _policies.GetVersionAsync("QC", code))!;
        Assert.Equal("2026.5", version.VersionLabel);
        Assert.Contains("When we identify risks, we include the risks of sexual violence", version.BodyEn);
        Assert.Contains("Quand nous identifions les risques, nous incluons les risques de violence à caractère sexuel", version.BodyFr);
        var risks = version.Fields.Single(f => f.FieldCode == "risks");
        Assert.Contains("sexual violence", risks.HintEn);
        Assert.Contains("violence à caractère sexuel", risks.HintFr);
    }

    [Theory]
    [InlineData("ohs_policy", "ohs_program", null)]
    [InlineData("violence_policy", "violence_program", null)]
    [InlineData("harassment_policy", "harassment_program", 12)]
    public async Task Adopting_a_policy_leaves_its_program_to_do_until_the_owner_marks_it_done(string policy, string program, int? reviewMonths)
    {
        var (userId, tenantId) = await BusinessAsync("ON", Ontario("n6_9"));
        await AdoptAsync("ON", userId, tenantId, policy);

        var list = await _obligations.ForTenantAsync(tenantId);
        Assert.Equal(policy, Assert.Single(list, o => o.IsDone).ObligationCode);
        var line = list.Single(o => o.ObligationCode == program);
        Assert.Equal(ObligationStatus.Missing, line.Status);
        Assert.Equal(program, PolicyPrograms.StillToDo(list, policy)?.ObligationCode);
        Assert.Equal(list.ToList().FindIndex(o => o.ObligationCode == policy) + 1, list.ToList().FindIndex(o => o.ObligationCode == program));

        Assert.Equal(RecordEvidenceStatus.Recorded, await _obligations.RecordAsync(tenantId, userId, line.ObligationId, true, Today, "In the office."));
        var after = await _obligations.ForTenantAsync(tenantId);
        var done = after.Single(o => o.ObligationCode == program);
        Assert.Equal(ObligationStatus.Done, done.Status);
        Assert.Equal(reviewMonths, done.ReviewMonths);
        Assert.Equal(reviewMonths is { } months ? Today.AddMonths(months).ToDateTime(TimeOnly.MinValue) : null, done.NextReviewOn);
        Assert.Null(PolicyPrograms.StillToDo(after, policy));
        Assert.Equal(2, after.Count(o => o.IsDone));
    }

    [Theory]
    [InlineData("n1_5", false)]
    [InlineData("n6_9", true)]
    [InlineData("n10_19", true)]
    [InlineData("n20_24", true)]
    [InlineData("n25_49", true)]
    [InlineData("n50_99", true)]
    [InlineData("n100_plus", true)]
    public async Task The_health_and_safety_program_applies_from_6_workers_and_the_others_to_everyone(string headcount, bool healthAndSafety)
    {
        var codes = (await _obligations.ForAnswersAsync("ON", Ontario(headcount))).Select(o => o.ObligationCode).ToHashSet();
        Assert.Contains("violence_program", codes);
        Assert.Contains("harassment_program", codes);
        Assert.Equal(healthAndSafety, codes.Contains("ohs_program"));
        Assert.Equal(healthAndSafety, codes.Contains("ohs_policy"));
    }

    [Fact]
    public async Task The_policy_lines_no_longer_speak_of_a_program_and_the_program_lines_offer_no_template()
    {
        var all = await _obligations.PublicListAsync("ON");
        foreach (var program in Programs)
        {
            var line = all.Single(o => o.ObligationCode == program);
            Assert.True(PolicyPrograms.IsProgram(program));
            Assert.Empty(line.Templates);
            Assert.Contains("program", line.TitleEn);
            Assert.Contains("rogramme", line.TitleFr);

            var policy = all.Single(o => o.ObligationCode == program.Replace("_program", "_policy"));
            Assert.NotEmpty(policy.Templates);
            Assert.Equal(12, policy.ReviewMonths);
            Assert.All(new[] { policy.TitleEn, policy.SummaryEn, policy.TitleFr, policy.SummaryFr },
                text => Assert.DoesNotContain("program", text, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(policy.Sources[0].UrlEn, line.Sources[0].UrlEn);   // the Act
        }
    }

    [Fact]
    public async Task Quebec_has_no_such_line()
    {
        Assert.DoesNotContain(await _obligations.PublicListAsync("QC"), o => PolicyPrograms.IsProgram(o.ObligationCode));

        var (userId, tenantId) = await BusinessAsync("QC", Quebec);
        await AdoptAsync("QC", userId, tenantId, "harassment_policy");
        var list = await _obligations.ForTenantAsync(tenantId);
        Assert.True(list.Single(o => o.ObligationCode == "harassment_policy").IsDone);
        Assert.Null(PolicyPrograms.StillToDo(list, "harassment_policy"));
    }
}
