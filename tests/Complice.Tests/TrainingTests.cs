using Complice.Core.Calendar;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Dapper;

namespace Complice.Tests;

/// <summary>The training rules: what is valid, expiring, expired or missing. No database.</summary>
public class TrainingStatusTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static TrainingCourse Course(string code, bool everyone, int? months = null, string obligation = "awareness_training") => new()
    {
        TrainingCode = code, ObligationCode = obligation, TitleEn = code, TitleFr = code + " fr", EveryEmployee = everyone, ValidMonths = months,
    };

    private static TrainingRecord Record(int id, int employeeId, string code, DateOnly completed, DateOnly? expires = null) => new()
    {
        TrainingRecordId = id, EmployeeId = employeeId, FullName = $"E{employeeId}", TrainingCode = code,
        CompletedOn = completed.ToDateTime(TimeOnly.MinValue), ExpiresOn = expires?.ToDateTime(TimeOnly.MinValue),
    };

    [Fact]
    public void A_record_is_valid_expiring_soon_or_expired_by_its_end_date()
    {
        Assert.Equal(TrainingState.Missing, TrainingStatus.State(null, Today));
        Assert.Equal(TrainingState.Valid, TrainingStatus.State(Record(1, 1, "a", Today.AddYears(-5)), Today));
        Assert.Equal(TrainingState.Valid, TrainingStatus.State(Record(1, 1, "a", Today, Today.AddDays(TrainingStatus.SoonDays + 1)), Today));
        Assert.Equal(TrainingState.ExpiringSoon, TrainingStatus.State(Record(1, 1, "a", Today, Today.AddDays(TrainingStatus.SoonDays)), Today));
        Assert.Equal(TrainingState.Expired, TrainingStatus.State(Record(1, 1, "a", Today.AddYears(-3), Today), Today));
    }

    [Fact]
    public void Only_trainings_whose_obligation_applies_are_listed()
    {
        var courses = new[] { Course("worker", true), Course("heights", false, 36, "working_at_heights") };
        Assert.Equal(["worker"], TrainingStatus.Applicable(courses, ["awareness_training", "first_aid"]).Select(c => c.TrainingCode));
    }

    [Fact]
    public void Everyone_appears_for_a_training_all_need_but_only_those_trained_for_the_others()
    {
        var worker = Course("worker", everyone: true);
        var firstAid = Course("first_aid", everyone: false, months: 36, obligation: "first_aid");
        var records = new[]
        {
            Record(1, 1, "worker", Today.AddMonths(-2)),
            Record(2, 2, "first_aid", Today.AddYears(-4), Today.AddYears(-1)),   // older, replaced below
            Record(3, 2, "first_aid", Today.AddYears(-3).AddDays(30), Today.AddDays(30)),
            Record(4, 9, "worker", Today.AddMonths(-1)),                          // archived employee: not listed
        };
        var employees = new[] { (1, "Ann"), (2, "Ben"), (3, "Cleo") };

        var status = TrainingStatus.For([worker, firstAid], records, employees, Today);

        var workers = status[0];
        Assert.Equal<(string, TrainingState)>(
            [("Ben", TrainingState.Missing), ("Cleo", TrainingState.Missing), ("Ann", TrainingState.Valid)],
            workers.Rows.Select(r => (r.FullName, r.State)).ToList());
        Assert.Equal((2, 0, 0), (workers.Missing, workers.ExpiringSoon, workers.Expired));

        var ben = Assert.Single(status[1].Rows);
        Assert.Equal((2, 3, TrainingState.ExpiringSoon), (ben.EmployeeId, ben.Latest!.TrainingRecordId, ben.State));
    }

    [Fact]
    public void The_reminder_lists_only_trainings_that_need_attention()
    {
        var ok = new CourseStatus(Course("a", true), [new TrainingStatusRow(Course("a", true), 1, "Ann", Record(1, 1, "a", Today), TrainingState.Valid)]);
        var missing = new CourseStatus(Course("b", true), [new TrainingStatusRow(Course("b", true), 1, "Ann", null, TrainingState.Missing)]);

        var digest = ReminderDigest.Build([], [], Today, training: [ok, missing]);

        var alert = Assert.Single(digest.Training);
        Assert.Equal(("b", 1, 0, 0), (alert.TrainingCode, alert.Missing, alert.Expired, alert.ExpiringSoon));
        Assert.False(digest.IsEmpty);
        Assert.True(ReminderDigest.Build([], [], Today, training: [ok]).IsEmpty);
    }

    [Fact]
    public void The_calendar_shows_when_each_certificate_ends()
    {
        var course = Course("first_aid", false, 36, "first_aid");
        var rows = new[]
        {
            new TrainingStatusRow(course, 1, "Ann", Record(1, 1, "first_aid", Today.AddYears(-3), Today.AddDays(-5)), TrainingState.Expired),
            new TrainingStatusRow(course, 2, "Ben", Record(2, 2, "first_aid", Today, Today.AddMonths(6)), TrainingState.Valid),
            new TrainingStatusRow(course, 3, "Cleo", Record(3, 3, "first_aid", Today, Today.AddYears(3)), TrainingState.Valid),  // too far ahead
        };
        var calendar = ComplianceCalendar.Build(Today, [], [], new Dictionary<DateOnly, IReadOnlyList<Obligation>>())
            .WithTraining(Today, [new CourseStatus(course, rows)]);

        var past = Assert.Single(calendar.Overdue);
        Assert.Equal((CalendarItemKind.TrainingExpired, "first_aid — Ann", true), (past.Kind, past.TitleEn, past.IsTraining));
        var next = Assert.Single(calendar.Upcoming);
        Assert.Equal((CalendarItemKind.TrainingExpires, Today.AddMonths(6)), (next.Kind, next.Date));
        Assert.NotEqual(past.Uid, next.Uid);
    }
}

/// <summary>What a certificate upload may be.</summary>
public class ProofFileTests
{
    [Fact]
    public void The_type_comes_from_the_first_bytes_not_the_name()
    {
        Assert.Equal((ProofCheck.Ok, ".pdf", "application/pdf"), ProofFile.Inspect(100, "%PDF-1.7"u8));
        Assert.Equal(ProofCheck.Ok, ProofFile.Inspect(100, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }).Check);
        Assert.Equal(".jpg", ProofFile.Inspect(100, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }).Extension);
        Assert.Equal(ProofCheck.WrongType, ProofFile.Inspect(100, "MZ\x90\0"u8).Check);
        Assert.Equal(ProofCheck.TooLarge, ProofFile.Inspect(ProofFile.MaxBytes + 1, "%PDF-1.7"u8).Check);
        Assert.Equal(ProofCheck.Empty, ProofFile.Inspect(0, []).Check);
    }

    [Fact]
    public void The_name_shown_drops_folders_and_keeps_a_sensible_length()
    {
        Assert.Equal("first aid.pdf", ProofFile.DisplayName(@"C:\Users\x\first aid.pdf", ".pdf"));
        Assert.Equal("file.pdf", ProofFile.DisplayName("../", ".pdf"));
        Assert.Equal(200, ProofFile.DisplayName(new string('a', 300) + ".pdf", ".pdf").Length);
        var key = ProofFile.NewKey(Guid.NewGuid(), "training", ".pdf");
        Assert.Matches("^tenants/[0-9a-f]{32}/training/[0-9a-f]{32}\\.pdf$", key);
    }
}

/// <summary>Training records in the database, for a new test business each time.</summary>
public class TrainingDataTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly EmployeeData _employees = new(Connections);
    private readonly TrainingData _training = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"owner-{_suffix}@test.complice.local" });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Training Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.TrainingRecord WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId });
    }

    private async Task<int> EmployeeAsync(string name) =>
        (await _employees.SaveAsync(_tenantId, null, name, null, null, "en")).EmployeeId!.Value;

    private Task<AddTrainingResult> AddAsync(int employeeId, string code, DateOnly completed, DateOnly? expires = null, TrainingFile? file = null) =>
        _training.AddAsync(_tenantId, _userId, new NewTrainingRecord(employeeId, code, completed, expires, "Red Cross", file));

    [Fact]
    public async Task Ontario_has_the_four_trainings()
    {
        var codes = (await _training.CoursesAsync("ON")).Select(c => c.TrainingCode).ToList();
        Assert.Equal(["awareness_worker", "awareness_supervisor", "first_aid", "working_at_heights"], codes);
    }

    [Fact]
    public async Task A_record_gets_the_usual_validity_and_its_certificate_reads_only_for_its_business()
    {
        var ann = await EmployeeAsync("Ann");
        var file = new TrainingFile($"tenants/{Guid.NewGuid():N}/training/x.pdf", "first aid.pdf", "application/pdf");
        var added = await AddAsync(ann, "first_aid", Today.AddMonths(-1), file: file);
        Assert.Equal(AddTrainingStatus.Added, added.Status);

        var record = Assert.Single(await _training.RecordsAsync(_tenantId, ann));
        Assert.Equal(Today.AddMonths(-1).AddMonths(36), DateOnly.FromDateTime(record.ExpiresOn!.Value));
        Assert.Equal(("Ann", "first aid.pdf", "Red Cross"), (record.FullName, record.FileName, record.Provider));

        Assert.Equal(file, await _training.GetFileAsync(_tenantId, added.TrainingRecordId!.Value));
        Assert.Null(await _training.GetFileAsync(_tenantId + 1_000_000, added.TrainingRecordId!.Value));
        Assert.Empty(await _training.RecordsAsync(_tenantId + 1_000_000));
    }

    [Fact]
    public async Task Bad_dates_unknown_trainings_and_archived_employees_are_refused()
    {
        var ann = await EmployeeAsync("Ann");
        Assert.Equal(AddTrainingStatus.InvalidDate, (await AddAsync(ann, "first_aid", Today.AddDays(1))).Status);
        Assert.Equal(AddTrainingStatus.InvalidExpiry, (await AddAsync(ann, "first_aid", Today, Today)).Status);
        Assert.Equal(AddTrainingStatus.Invalid, (await AddAsync(ann, "juggling", Today)).Status);

        await _employees.SetArchivedAsync(_tenantId, ann, true);
        Assert.Equal(AddTrainingStatus.Invalid, (await AddAsync(ann, "first_aid", Today)).Status);
    }

    [Fact]
    public async Task A_removed_record_disappears_and_cannot_be_removed_twice()
    {
        var ann = await EmployeeAsync("Ann");
        var id = (await AddAsync(ann, "awareness_worker", Today)).TrainingRecordId!.Value;
        Assert.Null((await _training.RecordsAsync(_tenantId)).Single().ExpiresOn);

        Assert.True(await _training.RemoveAsync(_tenantId, _userId, id));
        Assert.False(await _training.RemoveAsync(_tenantId, _userId, id));
        Assert.Empty(await _training.RecordsAsync(_tenantId));
        Assert.Null(await _training.GetFileAsync(_tenantId, id));
    }

    [Fact]
    public async Task The_overview_lists_the_trainings_that_apply_and_who_is_missing()
    {
        var ann = await EmployeeAsync("Ann");
        await EmployeeAsync("Ben");
        await AddAsync(ann, "awareness_worker", Today);

        var overview = new TrainingOverview(_training, new ObligationData(Connections), _employees);
        var snapshot = await overview.ForTenantAsync(_tenantId, "ON", Today);

        Assert.Equal(["awareness_worker", "awareness_supervisor", "first_aid"], snapshot.Courses.Select(c => c.Course.TrainingCode));
        Assert.Equal(1, snapshot.Missing);   // Ben, for the worker awareness training
        Assert.True(snapshot.NeedsAttention);
    }

    private Task<AddTrainingSessionResult> AddManyAsync(int[] employeeIds, string code, DateOnly completed, DateOnly? expires = null,
        TrainingFile? file = null, int? tenantId = null) =>
        _training.AddManyAsync(tenantId ?? _tenantId, _userId, new NewTrainingSession(employeeIds, code, completed, expires, " St John ", file));

    [Fact]
    public async Task One_save_records_everyone_who_attended_with_the_course_validity_and_one_journal_entry_each()
    {
        var ann = await EmployeeAsync("Ann");
        var ben = await EmployeeAsync("Ben");
        var cleo = await EmployeeAsync("Cleo");
        await EmployeeAsync("Dan");   // not ticked
        var completed = Today.AddDays(-10);
        var file = new TrainingFile($"tenants/{Guid.NewGuid():N}/training/class.pdf", "class list.pdf", "application/pdf");

        var added = await AddManyAsync([ann, ben, cleo, ben], "first_aid", completed, file: file);

        Assert.Equal(AddTrainingStatus.Added, added.Status);
        Assert.Equal(3, added.TrainingRecordIds.Count);   // Ben ticked twice counts once
        var records = (await _training.RecordsAsync(_tenantId)).OrderBy(r => r.FullName).ToList();
        Assert.Equal(["Ann", "Ben", "Cleo"], records.Select(r => r.FullName));
        Assert.All(records, r =>
        {
            Assert.Equal(completed, DateOnly.FromDateTime(r.CompletedOn));
            Assert.Equal(completed.AddMonths(36), DateOnly.FromDateTime(r.ExpiresOn!.Value));
            Assert.Equal(("St John", "class list.pdf"), (r.Provider, r.FileName));
        });

        var proof = new Complice.Core.Proof.ProofData(Connections);
        var entries = (await proof.LoadAsync(_tenantId)).Entries.Where(e => e.Action == "training.recorded").ToList();
        Assert.Equal(added.TrainingRecordIds, entries.Select(e => e.SubjectId!.Value));
        Assert.Equal([ann, ben, cleo], entries.Select(e => e.EmployeeId!.Value).Order());
        Assert.All(entries, e => Assert.Equal(("owner", "training_record", $"first_aid {completed:yyyy-MM-dd}"), (e.ActorKind, e.SubjectKind, e.Detail)));

        Assert.True(await _training.RemoveAsync(_tenantId, _userId, added.TrainingRecordIds[0]));
        var removed = Assert.Single((await proof.LoadAsync(_tenantId)).Entries, e => e.Action == "training.removed");
        Assert.Equal(added.TrainingRecordIds[0], removed.SubjectId);
        Assert.True((await proof.VerifyAsync(_tenantId)).Intact);
    }

    [Fact]
    public async Task A_typed_expiry_wins_and_a_course_without_validity_has_none()
    {
        var ann = await EmployeeAsync("Ann");
        var ben = await EmployeeAsync("Ben");
        Assert.Equal(AddTrainingStatus.Added, (await AddManyAsync([ann, ben], "first_aid", Today, Today.AddYears(2))).Status);
        Assert.Equal(AddTrainingStatus.Added, (await AddManyAsync([ann, ben], "awareness_worker", Today)).Status);

        var records = await _training.RecordsAsync(_tenantId);
        Assert.All(records.Where(r => r.TrainingCode == "first_aid"), r => Assert.Equal(Today.AddYears(2), DateOnly.FromDateTime(r.ExpiresOn!.Value)));
        Assert.All(records.Where(r => r.TrainingCode == "awareness_worker"), r => Assert.Null(r.ExpiresOn));
        Assert.Equal(4, records.Count);
    }

    [Fact]
    public async Task One_person_who_cannot_be_recorded_stops_the_whole_save()
    {
        var ann = await EmployeeAsync("Ann");
        var ben = await EmployeeAsync("Ben");
        await _employees.SetArchivedAsync(_tenantId, ben, true);

        Assert.Equal(AddTrainingStatus.Invalid, (await AddManyAsync([ann, ben], "first_aid", Today)).Status);
        Assert.Equal(AddTrainingStatus.Invalid, (await AddManyAsync([], "first_aid", Today)).Status);
        Assert.Equal(AddTrainingStatus.Invalid, (await AddManyAsync([ann], "juggling", Today)).Status);
        Assert.Equal(AddTrainingStatus.InvalidDate, (await AddManyAsync([ann], "first_aid", Today.AddDays(1))).Status);
        Assert.Equal(AddTrainingStatus.InvalidExpiry, (await AddManyAsync([ann], "first_aid", Today, Today)).Status);

        Assert.Empty(await _training.RecordsAsync(_tenantId));
        Assert.DoesNotContain((await new Complice.Core.Proof.ProofData(Connections).LoadAsync(_tenantId)).Entries, e => e.Action == "training.recorded");
    }

    [Fact]
    public async Task A_business_cannot_record_training_for_another_business_staff()
    {
        var ann = await EmployeeAsync("Ann");
        await using (var connection = await Connections.OpenAsync())
        {
            var otherUser = await connection.QuerySingleAsync<int>(
                "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"other-{_suffix}@test.complice.local" });
            var otherTenant = (await new BusinessData(Connections).CreateAsync(otherUser, "ON", "Other Test", "en", new Dictionary<string, string>
            {
                ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
                ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
            })).User!.TenantId!.Value;
            try
            {
                var bea = (await _employees.SaveAsync(otherTenant, null, "Bea", null, null, "en")).EmployeeId!.Value;

                // Ann's business names Bea; Bea's business names Ann: both refused, nothing written on either side.
                Assert.Equal(AddTrainingStatus.Invalid, (await AddManyAsync([ann, bea], "first_aid", Today)).Status);
                Assert.Equal(AddTrainingStatus.Invalid, (await _training.AddManyAsync(otherTenant, otherUser,
                    new NewTrainingSession([bea, ann], "first_aid", Today, null, null, null))).Status);
                Assert.Empty(await _training.RecordsAsync(_tenantId));
                Assert.Empty(await _training.RecordsAsync(otherTenant));

                Assert.Equal(AddTrainingStatus.Added, (await _training.AddManyAsync(otherTenant, otherUser,
                    new NewTrainingSession([bea], "first_aid", Today, null, null, null))).Status);
                Assert.Empty(await _training.RecordsAsync(_tenantId));
                Assert.Single(await _training.RecordsAsync(otherTenant));
            }
            finally
            {
                await connection.ExecuteAsync("""
                    UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
                    EXEC sp_set_session_context N'TenantId', @TenantId;
                    DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
                    DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
                    DELETE FROM tenant.TrainingRecord WHERE TenantId = @TenantId;
                    DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
                    DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
                    DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
                    DELETE FROM auth.AppUser WHERE UserId = @UserId;
                    """, new { UserId = otherUser, TenantId = otherTenant });
            }
        }
    }

    [Fact]
    public async Task After_the_trial_recording_training_needs_a_paid_plan()
    {
        var ann = await EmployeeAsync("Ann");
        await using (var connection = await Connections.OpenForTenantAsync(_tenantId))
            await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -15, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
                new { TenantId = _tenantId });

        Assert.Equal(AddTrainingStatus.PlanRequired, (await AddAsync(ann, "first_aid", Today)).Status);
        Assert.Equal(AddTrainingStatus.PlanRequired, (await AddManyAsync([ann], "first_aid", Today)).Status);
    }
}
