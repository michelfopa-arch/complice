using System.Security.Cryptography;
using System.Text;
using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Proof;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Dapper;

namespace Complice.Tests;

/// <summary>Roadmap #39 phase 1: the parts of an imported training that need no database.</summary>
public class OwnTrainingUnitTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?feature=share&v=dQw4w9WgXcQ")]
    public void YouTube_links_play_from_youtube_nocookie(string url)
    {
        var video = VideoLink.Parse(url)!;
        Assert.Equal("youtube", video.Host);
        Assert.Equal("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", video.EmbedUrl);
    }

    [Fact]
    public void Vimeo_links_play_without_tracking_and_keep_the_unlisted_hash()
    {
        Assert.Equal("https://player.vimeo.com/video/76979871?dnt=1", VideoLink.Parse("https://vimeo.com/76979871")!.EmbedUrl);
        Assert.Equal("https://player.vimeo.com/video/76979871?dnt=1&h=abc123def",
            VideoLink.Parse("https://vimeo.com/76979871/abc123def")!.EmbedUrl);
        Assert.Equal("vimeo", VideoLink.Parse("https://player.vimeo.com/video/76979871?h=abc123def")!.Host);
    }

    [Fact]
    public void Another_site_is_a_plain_link_and_unsafe_links_are_refused()
    {
        var other = VideoLink.Parse("https://training.example.com/course/1")!;
        Assert.Equal(("other", (string?)null, false), (other.Host, other.EmbedUrl, other.IsEmbedded));

        Assert.Null(VideoLink.Parse("http://www.youtube.com/watch?v=dQw4w9WgXcQ"));
        Assert.Null(VideoLink.Parse("javascript:alert(1)"));
        Assert.Null(VideoLink.Parse("data:text/html,<script>alert(1)</script>"));
        Assert.Null(VideoLink.Parse("https://user:pass@example.com/video"));
        Assert.Null(VideoLink.Parse("https://example.com/" + new string('a', VideoLink.MaxLength)));
        Assert.Null(VideoLink.Parse(""));
        Assert.Null(VideoLink.Parse("not a link"));
    }

    [Fact]
    public void Only_a_real_pdf_up_to_10_mb_is_accepted()
    {
        var pdf = ContractPdfTests.SamplePdf(2);
        var check = TrainingPdf.Inspect(pdf);
        Assert.True(check.IsOk);
        Assert.Equal(2, check.PageCount);
        Assert.Equal(SHA256.HashData(pdf), check.Sha256);

        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 };   // a picture renamed .pdf
        Assert.Equal(TrainingPdfStatus.NotPdf, TrainingPdf.Inspect(png).Status);
        Assert.Equal(TrainingPdfStatus.Empty, TrainingPdf.Inspect([]).Status);

        var large = new byte[TrainingPdf.MaxBytes + 1];
        Encoding.ASCII.GetBytes("%PDF-1.7\n").CopyTo(large, 0);
        Assert.Equal(TrainingPdfStatus.TooLarge, TrainingPdf.Inspect(large).Status);
        Assert.Equal("OwnTrainingFileTooLarge", TrainingPdf.MessageKey(TrainingPdfStatus.TooLarge));
    }

    private static QuizDraft Draft(string q, int right = 0, params string?[] choices) =>
        new(q, choices.Length == 0 ? ["Yes", "No"] : choices, [right]);

    [Fact]
    public void The_quiz_has_up_to_5_questions_with_exactly_one_right_answer()
    {
        Assert.Equal((0, (string?)null), (OwnTrainingQuiz.Check([]).Quiz.Count, OwnTrainingQuiz.Check([]).ErrorKey));
        Assert.Equal("OwnTrainingQuizTooMany", OwnTrainingQuiz.Check(Enumerable.Range(1, 6).Select(i => Draft($"Q{i}"))).ErrorKey);
        Assert.Null(OwnTrainingQuiz.Check(Enumerable.Range(1, 5).Select(i => Draft($"Q{i}"))).ErrorKey);
        Assert.Equal("OwnTrainingQuizRight", OwnTrainingQuiz.Check([new QuizDraft("Q", ["a", "b"], [])]).ErrorKey);
        Assert.Equal("OwnTrainingQuizRight", OwnTrainingQuiz.Check([new QuizDraft("Q", ["a", "b"], [0, 1])]).ErrorKey);
        Assert.Equal("OwnTrainingQuizRight", OwnTrainingQuiz.Check([new QuizDraft("Q", ["a", "b", ""], [2])]).ErrorKey);   // a blank answer
        Assert.Equal("OwnTrainingQuizChoices", OwnTrainingQuiz.Check([Draft("Q", 0, "only one")]).ErrorKey);
        Assert.Equal("OwnTrainingQuizQuestionRequired", OwnTrainingQuiz.Check([Draft("", 0, "a", "b")]).ErrorKey);
        Assert.Equal("OwnTrainingQuizTooLong", OwnTrainingQuiz.Check([Draft(new string('q', 301))]).ErrorKey);

        // Blank answers are dropped and the right one follows: "c" is right, at index 1 once "" is gone.
        var (quiz, error) = OwnTrainingQuiz.Check([new QuizDraft(" Q ", ["a", "", "c", null], [2]), new QuizDraft("", ["", ""], [])]);
        Assert.Null(error);
        Assert.Equal(("Q", 1), (Assert.Single(quiz).Question, quiz[0].Right));
        Assert.Equal(["a", "c"], quiz[0].Choices);
        Assert.Equal(quiz, OwnTrainingQuiz.FromJson(OwnTrainingQuiz.ToJson(quiz)), new QuestionComparer());
        Assert.Equal([0], OwnTrainingQuiz.Wrong(quiz, new Dictionary<int, int> { [0] = 0 }));
        Assert.Empty(OwnTrainingQuiz.Wrong(quiz, new Dictionary<int, int> { [0] = 1 }));
    }

    [Fact]
    public void The_content_fingerprint_is_stable_and_changes_with_anything_shown()
    {
        var file = SHA256.HashData([1, 2, 3]);
        IReadOnlyList<TrainingQuestion> quiz = [new("Q", ["a", "b"], 0)];
        var hash = OwnTrainingContent.Hash("Forklift", "en", "pdf", file, null, quiz);
        Assert.Equal(hash, OwnTrainingContent.Hash("Forklift", "en", "pdf", file, null, [new("Q", ["a", "b"], 0)]));
        Assert.NotEqual(hash, OwnTrainingContent.Hash("Forklift", "en", "pdf", file, null, [new("Q", ["a", "b"], 1)]));
        Assert.NotEqual(hash, OwnTrainingContent.Hash("Forklift", "en", "pdf", file, null, []));
        Assert.NotEqual(hash, OwnTrainingContent.Hash("Forklift", "fr", "pdf", file, null, quiz));
        Assert.NotEqual(hash, OwnTrainingContent.Hash("Forklift 2", "en", "pdf", file, null, quiz));
        Assert.NotEqual(hash, OwnTrainingContent.Hash("Forklift", "en", "pdf", SHA256.HashData([1, 2, 4]), null, quiz));
    }

    [Fact]
    public void Proof_rows_are_never_updated_or_deleted_except_by_the_purge()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        while (!Directory.Exists(Path.Combine(root, "src", "Complice.Database")))
            root = Path.GetDirectoryName(root)!;
        var procedures = Directory.GetFiles(Path.Combine(root, "src", "Complice.Database"), "*.sql", SearchOption.AllDirectories);
        foreach (var file in procedures.Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
        {
            var text = File.ReadAllText(file);
            foreach (var table in new[] { "TrainingCompletion", "OwnTrainingVersion" })
            {
                var changes = System.Text.RegularExpressions.Regex.IsMatch(text, $@"(UPDATE|DELETE\s+FROM)\s+\[?tenant\]?\.\[?{table}\]?[\s;]");
                Assert.False(changes && !file.EndsWith("Tenant_Purge.sql"), $"{Path.GetFileName(file)} changes tenant.{table}");
            }
        }
    }

    private sealed class QuestionComparer : IEqualityComparer<TrainingQuestion>
    {
        public bool Equals(TrainingQuestion? x, TrainingQuestion? y) =>
            x is not null && y is not null && x.Question == y.Question && x.Right == y.Right && x.Choices.SequenceEqual(y.Choices);

        public int GetHashCode(TrainingQuestion obj) => obj.Question.GetHashCode();
    }
}

/// <summary>Roadmap #39 phase 1: import, send, take through the person's link, proof, record, isolation, export.</summary>
public class OwnTrainingTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly OwnTrainingData _trainings = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly TrainingData _records = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<(int UserId, int TenantId)> _businesses = [];

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public Task InitializeAsync() => Task.CompletedTask;

    private async Task<(int UserId, int TenantId)> BusinessAsync(string name)
    {
        await using var connection = await Connections.OpenAsync();
        var userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = Email(name) });
        var tenantId = (await new BusinessData(Connections).CreateAsync(userId, "ON", $"Own Training {name}", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        _businesses.Add((userId, tenantId));
        return (userId, tenantId);
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern;
            """, new { Pattern = $"%-{_suffix}@test.complice.local" });
        foreach (var (userId, tenantId) in _businesses)
            await connection.ExecuteAsync("""
                UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
                EXEC sp_set_session_context N'TenantId', @TenantId;
                DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                DELETE FROM tenant.TrainingRecord WHERE TenantId = @TenantId;
                DELETE FROM tenant.TrainingCompletion WHERE TenantId = @TenantId;
                DELETE FROM tenant.TrainingAssignment WHERE TenantId = @TenantId;
                DELETE FROM tenant.OwnTrainingVersion WHERE TenantId = @TenantId;
                DELETE FROM tenant.OwnTraining WHERE TenantId = @TenantId;
                DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
                DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
                DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
                DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                DELETE FROM auth.AppUser WHERE UserId = @UserId;
                """, new { UserId = userId, TenantId = tenantId });
    }

    private static OwnTrainingInput Pdf(string title, int pages = 1, IReadOnlyList<TrainingQuestion>? quiz = null, int? months = 12)
    {
        var bytes = ContractPdfTests.SamplePdf(pages);
        var check = TrainingPdf.Inspect(bytes);
        return new OwnTrainingInput(title, "en", months, "pdf",
            new OwnTrainingFile($"tenants/test/training-files/{Guid.NewGuid():N}.pdf", "forklift.pdf", check.Sha256!, bytes.Length, check.PageCount),
            null, quiz ?? [new TrainingQuestion("Who may drive the forklift?", ["Anyone", "Trained people"], 1)]);
    }

    private async Task<string> LinkAsync(int tenantId, int userId, int employeeId)
    {
        var token = LoginCodes.GenerateLinkToken();
        var (status, _) = await _employees.CreateSigningLinkAsync(tenantId, userId, null, employeeId, token);
        Assert.Equal(SignatureActionStatus.Done, status);
        return token;
    }

    /// <summary>The latest version's PDF, as the page keeps it when no new file is uploaded.</summary>
    private async Task<OwnTrainingFile> CurrentFileAsync(int tenantId, int trainingId)
    {
        var t = (await _trainings.GetAsync(tenantId, trainingId))!.Value.Training;
        return new OwnTrainingFile(t.FileKey!, t.FileName!, t.FileSha256!, t.FileBytes!.Value, t.PageCount);
    }

    private async Task<int> PersonAsync(int tenantId, string name) =>
        (await _employees.SaveAsync(tenantId, null, name, Email(name.ToLowerInvariant()), null, "en")).EmployeeId!.Value;

    [Fact]
    public async Task A_person_takes_the_training_through_their_link_and_it_becomes_a_record_with_proof()
    {
        var (userId, tenantId) = await BusinessAsync("a");
        var dana = await PersonAsync(tenantId, "Dana");
        var saved = await _trainings.SaveAsync(tenantId, userId, null, Pdf("Forklift safety"));
        Assert.Equal(OwnTrainingSaveStatus.Saved, saved.Status);
        var trainingId = saved.OwnTrainingId!.Value;
        var versionId = saved.VersionId!.Value;

        // Saving the same content again makes no new version.
        var same = await _trainings.SaveAsync(tenantId, userId, trainingId, Pdf("Forklift safety") with { File = await CurrentFileAsync(tenantId, trainingId) });
        Assert.Equal((versionId, false), (same.VersionId!.Value, same.Changed));

        // Before it is sent there is nothing for a link to show.
        Assert.Equal(SignatureActionStatus.AlreadySigned,
            (await _employees.CreateSigningLinkAsync(tenantId, userId, null, dana, LoginCodes.GenerateLinkToken())).Status);

        Assert.Equal([dana], await _trainings.AssignAsync(tenantId, userId, trainingId, [dana]));
        Assert.Empty((await _trainings.AssignAsync(tenantId, userId, trainingId, [dana]))!);   // already sent
        Assert.Contains(await _trainings.PendingAsync(tenantId), p => p.EmployeeId == dana && p.OwnTrainingId == trainingId);

        var token = await LinkAsync(tenantId, userId, dana);
        var bundle = (await _employees.GetSigningBundleAsync(token))!;
        var shown = Assert.Single(bundle.Trainings);
        Assert.Equal((versionId, true, false), (shown.OwnTrainingVersionId, shown.IsPending, shown.Opened));

        // The person must open the content first, then answer right; a wrong try records the first try's score.
        Assert.Equal(TrainingCompletionStatus.NotOpened, await _trainings.CompleteAsync(tenantId, token, versionId, "Dana", "en", [1], "typed", null, null));
        var opened = (await _trainings.OpenAsync(tenantId, token, versionId))!;
        Assert.Equal(("pdf", "forklift.pdf"), (opened.Kind, opened.FileName));
        Assert.Equal(TrainingCompletionStatus.Wrong, await _trainings.CompleteAsync(tenantId, token, versionId, "Dana", "en", [0], "typed", null, null));
        Assert.Equal(TrainingCompletionStatus.NameRequired, await _trainings.CompleteAsync(tenantId, token, versionId, " ", "en", [1], "typed", null, null));
        Assert.Equal(TrainingCompletionStatus.Done,
            await _trainings.CompleteAsync(tenantId, token, versionId, "Dana", "en", [1], "typed", "203.0.113.9", "test-agent"));

        var record = Assert.Single(await _records.RecordsAsync(tenantId, dana));
        Assert.Equal(OwnTrainings.Code(trainingId), record.TrainingCode);
        Assert.True(record.ThroughLink);
        Assert.Equal(Today.ToDateTime(TimeOnly.MinValue), record.CompletedOn);
        Assert.Equal(Today.AddMonths(12).ToDateTime(TimeOnly.MinValue), record.ExpiresOn);
        Assert.Equal("Own Training a", record.Provider);

        var (_, people) = (await _trainings.GetAsync(tenantId, trainingId))!.Value;
        var person = Assert.Single(people);
        Assert.True(person.IsDone);
        Assert.Equal(("Dana", "0/1", versionId), (person.TypedName, person.FirstTryScore, person.CompletedVersionId!.Value));

        await using (var connection = await Connections.OpenForTenantAsync(tenantId))
        {
            var proof = await connection.QuerySingleAsync<(byte[] ContentHash, string IpAddress, DateTime? OpenedUtc)>(
                "SELECT ContentHash, IpAddress, OpenedUtc FROM tenant.TrainingCompletion WHERE TenantId = @TenantId", new { TenantId = tenantId });
            Assert.Equal(Pdf("Forklift safety").ContentHash.Length, proof.ContentHash.Length);
            Assert.Equal("203.0.113.9", proof.IpAddress);
            Assert.NotNull(proof.OpenedUtc);
            var detail = await connection.QuerySingleAsync<string>(
                "SELECT Detail FROM tenant.ActivityLog WHERE TenantId = @TenantId AND Action = 'training.completed'", new { TenantId = tenantId });
            Assert.Contains(Convert.ToHexString(proof.ContentHash).ToLowerInvariant(), detail, StringComparison.OrdinalIgnoreCase);
            Assert.Contains($"v{versionId}", detail);
        }

        // Nothing left to do: the link is used up; doing it again records nothing.
        Assert.Equal(TrainingCompletionStatus.LinkInvalid, await _trainings.CompleteAsync(tenantId, token, versionId, "Dana", "en", [1], "typed", null, null));
        Assert.DoesNotContain(await _trainings.PendingAsync(tenantId), p => p.EmployeeId == dana);
        Assert.True((await new ProofData(Connections).VerifyAsync(tenantId)).Intact);
    }

    [Fact]
    public async Task A_change_makes_a_new_version_for_those_still_to_take_it_and_done_people_keep_theirs()
    {
        var (userId, tenantId) = await BusinessAsync("b");
        var done = await PersonAsync(tenantId, "Done");
        var waiting = await PersonAsync(tenantId, "Waiting");
        var first = await _trainings.SaveAsync(tenantId, userId, null, Pdf("Lockout", quiz: []));
        var trainingId = first.OwnTrainingId!.Value;
        await _trainings.AssignAsync(tenantId, userId, trainingId, [done, waiting]);

        var doneToken = await LinkAsync(tenantId, userId, done);
        await _trainings.OpenAsync(tenantId, doneToken, first.VersionId!.Value);
        Assert.Equal(TrainingCompletionStatus.Done, await _trainings.CompleteAsync(tenantId, doneToken, first.VersionId.Value, "Done", "en", [], "typed", null, null));

        var waitingToken = await LinkAsync(tenantId, userId, waiting);
        await _trainings.OpenAsync(tenantId, waitingToken, first.VersionId.Value);

        var second = await _trainings.SaveAsync(tenantId, userId, trainingId, Pdf("Lockout, 2027", quiz: []));
        Assert.True(second.Changed);
        Assert.NotEqual(first.VersionId, second.VersionId);

        // The page showed the old version: nothing recorded; the person takes the new one.
        Assert.Equal(TrainingCompletionStatus.Changed, await _trainings.CompleteAsync(tenantId, waitingToken, first.VersionId.Value, "Waiting", "en", [], "typed", null, null));
        Assert.Equal(TrainingCompletionStatus.NotOpened, await _trainings.CompleteAsync(tenantId, waitingToken, second.VersionId!.Value, "Waiting", "en", [], "typed", null, null));
        await _trainings.OpenAsync(tenantId, waitingToken, second.VersionId.Value);
        Assert.Equal(TrainingCompletionStatus.Done, await _trainings.CompleteAsync(tenantId, waitingToken, second.VersionId.Value, "Waiting", "en", [], "typed", null, null));

        var (_, people) = (await _trainings.GetAsync(tenantId, trainingId))!.Value;
        Assert.Equal(first.VersionId, people.Single(p => p.EmployeeId == done).CompletedVersionId);
        Assert.Equal(second.VersionId, people.Single(p => p.EmployeeId == waiting).CompletedVersionId);

        // Changing only the validity makes no new version.
        var months = await _trainings.SaveAsync(tenantId, userId, trainingId,
            Pdf("Lockout, 2027", quiz: [], months: 24) with { File = await CurrentFileAsync(tenantId, trainingId) });
        Assert.Equal((second.VersionId, false), (months.VersionId, months.Changed));
        Assert.Equal(24, (await _trainings.GetAsync(tenantId, trainingId))!.Value.Training.ValidMonths);

        // Removing it keeps the proof and the records.
        Assert.True(await _trainings.RemoveAsync(tenantId, userId, trainingId));
        Assert.Null(await _trainings.GetAsync(tenantId, trainingId));
        Assert.Equal(2, (await _records.RecordsAsync(tenantId)).Count(r => r.TrainingCode == OwnTrainings.Code(trainingId)));
        await using var connection = await Connections.OpenForTenantAsync(tenantId);
        Assert.Equal(2, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.TrainingCompletion WHERE TenantId = @TenantId", new { TenantId = tenantId }));
        Assert.Equal(2, await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM tenant.OwnTrainingVersion WHERE TenantId = @TenantId", new { TenantId = tenantId }));
    }

    [Fact]
    public async Task A_link_stays_usable_while_a_training_is_pending_and_in_person_records_accept_only_this_business_trainings()
    {
        var (userId, tenantId) = await BusinessAsync("c");
        var (otherUserId, otherTenantId) = await BusinessAsync("d");
        var person = await PersonAsync(tenantId, "Robin");
        var mine = (await _trainings.SaveAsync(tenantId, userId, null, Pdf("WHMIS refresher"))).OwnTrainingId!.Value;
        var theirs = (await _trainings.SaveAsync(otherTenantId, otherUserId, null, Pdf("Other business"))).OwnTrainingId!.Value;

        // With only a training to take (no policy), the person's link can still be made.
        await _trainings.AssignAsync(tenantId, userId, mine, [person]);
        var token = await LinkAsync(tenantId, userId, person);
        Assert.Single((await _employees.GetSigningBundleAsync(token))!.Trainings);

        Assert.Equal(AddTrainingStatus.Added, (await _records.AddManyAsync(tenantId, userId,
            new NewTrainingSession([person], OwnTrainings.Code(mine), Today, null, "In person", null))).Status);
        Assert.Equal(AddTrainingStatus.Invalid, (await _records.AddManyAsync(tenantId, userId,
            new NewTrainingSession([person], OwnTrainings.Code(theirs), Today, null, "In person", null))).Status);

        // An in-person record does not count as taken through the link: the training is still pending.
        Assert.Contains(await _trainings.PendingAsync(tenantId), p => p.OwnTrainingId == mine);

        // Another business sees nothing of it.
        Assert.Null(await _trainings.GetAsync(otherTenantId, mine));
        Assert.DoesNotContain(await _trainings.ListAsync(otherTenantId), t => t.OwnTrainingId == mine);
        var version = (await _trainings.GetAsync(tenantId, mine))!.Value.Training.OwnTrainingVersionId;
        Assert.Null(await _trainings.GetFileAsync(otherTenantId, version));
        Assert.NotNull(await _trainings.GetFileAsync(tenantId, version));
        Assert.Null(await _trainings.AssignAsync(otherTenantId, otherUserId, mine, [person]));
        Assert.Null(await _trainings.OpenAsync(otherTenantId, token, version));
        Assert.Equal(TrainingCompletionStatus.LinkInvalid,
            await _trainings.CompleteAsync(otherTenantId, token, version, "Robin", "en", [1], "typed", null, null));
        await using (var connection = await Connections.OpenForTenantAsync(otherTenantId))
            Assert.Equal(0, await connection.QuerySingleAsync<int>(
                "SELECT COUNT(*) FROM tenant.OwnTraining WHERE OwnTrainingId = @Id", new { Id = mine }));   // RLS hides it
    }

    [Fact]
    public async Task The_export_lists_the_four_new_tables_and_the_free_plan_cannot_send()
    {
        var (userId, tenantId) = await BusinessAsync("e");
        var person = await PersonAsync(tenantId, "Sam");
        var trainingId = (await _trainings.SaveAsync(tenantId, userId, null, Pdf("Ladders"))).OwnTrainingId!.Value;

        var tables = await new AccountData(Connections).ExportBusinessAsync(tenantId);
        foreach (var name in new[] { "own-trainings", "own-training-versions", "training-assignments", "training-completions" })
            Assert.Contains(tables, t => t.Name == name);
        Assert.Single(tables.Single(t => t.Name == "own-trainings").Rows);

        await using (var connection = await Connections.OpenForTenantAsync(tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId", new { TenantId = tenantId });
        await Assert.ThrowsAsync<Core.Billing.PlanRequiredException>(() => _trainings.AssignAsync(tenantId, userId, trainingId, [person]));
        Assert.Equal(OwnTrainingSaveStatus.PlanRequired, (await _trainings.SaveAsync(tenantId, userId, null, Pdf("Another"))).Status);
    }
}
