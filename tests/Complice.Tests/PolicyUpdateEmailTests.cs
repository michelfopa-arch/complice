using Complice.Core.Data;
using Complice.Core.Policies;
using Complice.Core.Reminders;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>
/// The policy update notice (roadmap #72), against the local database. A test business adopted two Ontario templates
/// on earlier versions (test rows dated 2001, so the current version stays the same for every other test); "today"
/// is the day the later of the two current versions was published, so both are new enough to announce.
/// </summary>
// Same collection as PolicyUpdateDatabaseTests: both add a 2001 version of the Ontario violence_policy template.
[Collection("PolicyUpdate")]
public class PolicyUpdateEmailTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly string[] Templates = ["violence_policy", "harassment_policy"];

    private readonly PolicyUpdateEmailData _notices = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly string _label = $"t{Guid.NewGuid():N}"[..20];
    private readonly string _owner = $"upd-owner-{Guid.NewGuid():N}@test.complice.local";
    private readonly string _manager = $"upd-manager-{Guid.NewGuid():N}@test.complice.local";
    private int _ownerId;
    private int _managerId;
    private int _tenantId;
    private List<int> _oldVersionIds = [];
    private DateOnly _today;
    private List<(string Code, int VersionId, DateTime PublishedOn)> _current = [];

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _ownerId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = _owner });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_ownerId, "ON", "Notice Test", "fr", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "office",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
        // A manager who turned the reminder emails off.
        _managerId = await connection.QuerySingleAsync<int>("""
            INSERT INTO auth.AppUser (Email, TenantId, Role, WeeklyReminders) OUTPUT inserted.UserId VALUES (@Email, @TenantId, 'manager', 0)
            """, new { Email = _manager, TenantId = _tenantId });

        _current = (await connection.QueryAsync<(string, int, DateTime)>("""
            SELECT t.TemplateCode, v.TemplateVersionId, v.PublishedOn
            FROM rules.Template t
            JOIN rules.fn_CurrentTemplateVersion(rules.fn_Today()) cv ON cv.TemplateId = t.TemplateId
            JOIN rules.TemplateVersion v ON v.TemplateVersionId = cv.TemplateVersionId
            WHERE t.JurisdictionCode = 'ON' AND t.TemplateCode IN @Templates
            """, new { Templates })).AsList();
        _today = DateOnly.FromDateTime(_current.Max(c => c.PublishedOn));

        _oldVersionIds = (await connection.QueryAsync<int>("""
            INSERT INTO rules.TemplateVersion (TemplateId, VersionLabel, PublishedOn, BodyEn, BodyFr)
            OUTPUT inserted.TemplateVersionId
            SELECT TemplateId, @Label, '2001-01-01', N'## Old' + NCHAR(10) + N'Old text.', N'## Ancien' + NCHAR(10) + N'Ancien texte.'
            FROM rules.Template WHERE JurisdictionCode = 'ON' AND TemplateCode IN @Templates;
            """, new { Label = _label, Templates })).AsList();
        await connection.ExecuteAsync("""
            EXEC sp_set_session_context N'TenantId', @TenantId;
            INSERT INTO tenant.AdoptedPolicy (TenantId, TemplateVersionId, ValuesJson, AdoptedOn, AdoptedByUserId)
            SELECT @TenantId, v.value, N'{}', '2001-02-01', @UserId FROM OPENJSON(@Ids) v;
            INSERT INTO tenant.Employee (TenantId, FullName) VALUES (@TenantId, N'Ana Test'), (@TenantId, N'Ben Test');
            """, new { TenantId = _tenantId, UserId = _ownerId, Ids = System.Text.Json.JsonSerializer.Serialize(_oldVersionIds) });
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress IN (@Owner, @Manager);
            DELETE FROM ops.PolicyUpdateEmail WHERE TenantId = @TenantId;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId IN (@OwnerId, @ManagerId);
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM tenant.Acknowledgment WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId IN (@OwnerId, @ManagerId);
            DELETE FROM rules.TemplateVersion WHERE TemplateVersionId IN @Old;
            """, new { Owner = _owner, Manager = _manager, OwnerId = _ownerId, ManagerId = _managerId, TenantId = _tenantId, Old = _oldVersionIds });
    }

    private static ReminderEmail Email(string to) => new(to, "Subject", "<p>x</p>", "x", "https://example.test/en/email-preferences/x");

    private Task<int?> RecordAsync(PolicyUpdateNotice notice, params string[] to) =>
        _notices.RecordAsync(_tenantId, notice.Business?.JurisdictionCode, notice.CheckedVersionIds,
            notice.Items.Select(i => i.TemplateVersionId).ToHashSet(), to.Select(Email).ToList());

    [Fact]
    public async Task Each_adopted_policy_shows_its_version_its_date_and_what_the_newer_one_changed()
    {
        var policy = Assert.Single(await _policies.ListAsync(_tenantId), p => p.TemplateCode == "violence_policy");
        Assert.Equal(_label, policy.AdoptedVersionLabel);
        Assert.Equal(new DateTime(2001, 1, 1), policy.AdoptedPublishedOn);
        Assert.True(policy.IsOutdated);
        Assert.False(string.IsNullOrWhiteSpace(policy.CurrentChangeSummary("en")));
        Assert.False(string.IsNullOrWhiteSpace(policy.CurrentChangeSummary("fr")));
        Assert.NotEqual(policy.CurrentChangeSummary("en"), policy.CurrentChangeSummary("fr"));
    }

    [Fact]
    public async Task Every_seeded_version_says_what_it_is_in_both_languages()
    {
        await using var connection = await Connections.OpenAsync();
        var missing = await connection.QueryAsync<string>("""
            SELECT t.JurisdictionCode + ' ' + t.TemplateCode + ' ' + v.VersionLabel
            FROM rules.TemplateVersion v JOIN rules.Template t ON t.TemplateId = v.TemplateId
            WHERE v.VersionLabel NOT LIKE 't%' AND (NULLIF(LTRIM(v.ChangeSummaryEn), N'') IS NULL OR NULLIF(LTRIM(v.ChangeSummaryFr), N'') IS NULL)
            """);
        Assert.Empty(missing);
    }

    [Fact]
    public async Task One_notice_groups_every_affected_policy_with_who_must_sign_again()
    {
        Assert.Contains(_tenantId, await _notices.ListDueAsync(_today));

        var notice = await _notices.NextAsync(_tenantId, _today);
        Assert.Equal(("ON", "Notice Test", "fr", true), (notice.Business!.JurisdictionCode, notice.Business.LegalName, notice.Business.PreferredCulture, notice.Business.RemindersEnabled));
        var expected = _current.Where(c => c.PublishedOn > _today.AddDays(-60).ToDateTime(TimeOnly.MinValue)).ToList();
        Assert.Equal(expected.Select(c => c.Code).Order(), notice.Items.Select(i => i.TemplateCode).Order());
        Assert.All(expected, c => Assert.Contains(c.VersionId, notice.CheckedVersionIds));
        Assert.All(notice.Items, item =>
        {
            Assert.Equal(_label, item.AdoptedVersionLabel);
            Assert.Equal(new DateTime(2001, 2, 1), item.AdoptedOn);
            Assert.False(string.IsNullOrWhiteSpace(item.ChangeSummary("fr")));
            Assert.Equal((0, 2), (item.Signed, item.ToSign));
            Assert.Equal(["Ana Test", "Ben Test"], item.ToSignNames);
        });
    }

    [Fact]
    public async Task A_signature_keeps_counting_when_the_text_in_its_language_does_not_change()
    {
        // Ana signed the old violence policy in English. The new version keeps the English text and changes the French:
        // only Ben, who never signed, is asked to sign. When the English text changes too, Ana is asked again.
        await using var connection = await Connections.OpenAsync();
        var violenceOld = await connection.QuerySingleAsync<int>("""
            SELECT v.TemplateVersionId FROM rules.TemplateVersion v JOIN rules.Template t ON t.TemplateId = v.TemplateId
            WHERE t.JurisdictionCode = 'ON' AND t.TemplateCode = 'violence_policy' AND v.TemplateVersionId IN @Old
            """, new { Old = _oldVersionIds });
        var current = _current.Single(c => c.Code == "violence_policy");
        await connection.ExecuteAsync("""
            EXEC sp_set_session_context N'TenantId', @TenantId;
            INSERT INTO tenant.Acknowledgment (TenantId, AdoptedPolicyId, EmployeeId, Culture, DocumentHash, SignedUtc, TypedName)
            SELECT @TenantId, a.AdoptedPolicyId, e.EmployeeId, 'en', 0x01, SYSUTCDATETIME(), N'Ana Test'
            FROM tenant.AdoptedPolicy a JOIN tenant.Employee e ON e.TenantId = a.TenantId AND e.FullName = N'Ana Test'
            WHERE a.TenantId = @TenantId AND a.TemplateVersionId = @Old;
            UPDATE rules.TemplateVersion SET BodyEn = (SELECT BodyEn FROM rules.TemplateVersion WHERE TemplateVersionId = @Current)
            WHERE TemplateVersionId = @Old;
            """, new { TenantId = _tenantId, Old = violenceOld, Current = current.VersionId });

        var item = Assert.Single((await _notices.NextAsync(_tenantId, _today)).Items, i => i.TemplateCode == "violence_policy");
        Assert.Equal((1, 1), (item.Signed, item.ToSign));
        Assert.Equal(["Ben Test"], item.ToSignNames);

        await connection.ExecuteAsync("UPDATE rules.TemplateVersion SET BodyEn = N'## Old' WHERE TemplateVersionId = @Old", new { Old = violenceOld });
        item = Assert.Single((await _notices.NextAsync(_tenantId, _today)).Items, i => i.TemplateCode == "violence_policy");
        Assert.Equal(["Ana Test", "Ben Test"], item.ToSignNames);
    }

    [Fact]
    public async Task The_notice_goes_once_only_to_people_who_keep_reminder_emails_on_from_the_province_address()
    {
        var notice = await _notices.NextAsync(_tenantId, _today);
        Assert.NotEmpty(notice.Items);

        // One email for the business (the owner); the manager turned reminder emails off; a stranger is never queued.
        Assert.Equal(1, await RecordAsync(notice, _owner, _manager, "stranger@example.com"));
        Assert.Null(await RecordAsync(notice, _owner));

        await using var connection = await Connections.OpenAsync();
        var queued = (await connection.QueryAsync<(string To, string? Jurisdiction, string? Unsubscribe)>(
            "SELECT ToAddress, JurisdictionCode, ListUnsubscribeUrl FROM ops.EmailOutbox WHERE ToAddress IN (@Owner, @Manager)",
            new { Owner = _owner, Manager = _manager })).AsList();
        var email = Assert.Single(queued);
        Assert.Equal((_owner, "ON"), (email.To, email.Jurisdiction));
        Assert.NotNull(email.Unsubscribe);

        // Checked: not listed or offered again.
        Assert.Empty((await _notices.NextAsync(_tenantId, _today)).CheckedVersionIds);
        Assert.DoesNotContain(_tenantId, await _notices.ListDueAsync(_today));
    }

    [Fact]
    public async Task An_owner_who_stopped_reminder_emails_gets_nothing_and_the_version_is_not_tried_again()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("UPDATE auth.AppUser SET WeeklyReminders = 0 WHERE UserId = @Id", new { Id = _ownerId });

        var notice = await _notices.NextAsync(_tenantId, _today);
        Assert.Equal(0, await RecordAsync(notice, _owner));
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Owner", new { Owner = _owner }));
        Assert.Null(await RecordAsync(notice, _owner));
    }

    [Fact]
    public async Task A_business_on_the_current_versions_is_checked_without_an_email()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            EXEC sp_set_session_context N'TenantId', @TenantId;
            INSERT INTO tenant.AdoptedPolicy (TenantId, TemplateVersionId, ValuesJson, AdoptedOn, AdoptedByUserId)
            SELECT @TenantId, v.value, N'{}', @Today, @UserId FROM OPENJSON(@Ids) v;
            """, new { TenantId = _tenantId, UserId = _ownerId, Today = _today.ToDateTime(TimeOnly.MinValue),
                       Ids = System.Text.Json.JsonSerializer.Serialize(_current.Select(c => c.VersionId)) });

        var notice = await _notices.NextAsync(_tenantId, _today);
        Assert.True(notice.IsEmpty);
        Assert.NotEmpty(notice.CheckedVersionIds);
        Assert.Equal(0, await RecordAsync(notice, _owner));
        Assert.DoesNotContain(_tenantId, await _notices.ListDueAsync(_today));
    }

    [Fact]
    public async Task Versions_older_than_60_days_are_not_announced()
    {
        var later = await _notices.NextAsync(_tenantId, _today.AddDays(61));
        Assert.DoesNotContain(later.CheckedVersionIds, id => _current.Any(c => c.VersionId == id));
        Assert.DoesNotContain(later.Items, i => _current.Any(c => c.VersionId == i.TemplateVersionId));
    }
}
