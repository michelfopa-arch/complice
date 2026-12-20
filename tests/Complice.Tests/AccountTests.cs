using Complice.Core.Account;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Account controls (roadmap #13): email change, delete, close and purge, export. A new test business each time.</summary>
public class AccountTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly Dictionary<string, string> Answers = new()
    {
        ["all_in_province"] = "yes", ["headcount"] = "n6_9", ["sector"] = "retail",
        ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
    };

    private readonly AccountData _account = new(Connections);
    private readonly AuthData _auth = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private readonly List<int> _users = [];
    private readonly string _files = Path.Combine(Path.GetTempPath(), "complice-account-tests-" + Guid.NewGuid().ToString("N"));
    private int _ownerId;
    private int _tenantId;

    private string Email(string name) => $"{name}-{_suffix}@test.complice.local";

    public async Task InitializeAsync()
    {
        _ownerId = await UserAsync("owner");
        _tenantId = (await new BusinessData(Connections).CreateAsync(_ownerId, "ON", "Account Test Inc.", "en", Answers)).User!.TenantId!.Value;
    }

    private async Task<int> UserAsync(string name, int? managerOf = null)
    {
        await using var connection = await Connections.OpenAsync();
        var id = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email, TenantId, Role) OUTPUT inserted.UserId VALUES (@Email, @TenantId, @Role)",
            new { Email = Email(name), TenantId = managerOf, Role = managerOf is null ? "owner" : "manager" });
        _users.Add(id);
        return id;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            IF EXISTS (SELECT 1 FROM ops.TenantClosure WHERE TenantId = @TenantId AND PurgedUtc IS NULL)
                UPDATE ops.TenantClosure SET PurgeAfterUtc = DATEADD(DAY, -1, SYSUTCDATETIME()) WHERE TenantId = @TenantId;
            ELSE IF NOT EXISTS (SELECT 1 FROM ops.TenantClosure WHERE TenantId = @TenantId)
                INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@TenantId, NEWID(), DATEADD(DAY, -1, SYSUTCDATETIME()));
            EXEC sp_set_session_context N'TenantId', @TenantId;
            EXEC tenant.Tenant_Purge @TenantId = @TenantId;
            DELETE FROM ops.TenantClosure WHERE TenantId = @TenantId;
            """, new { TenantId = _tenantId });
        await using var plain = await Connections.OpenAsync();
        await plain.ExecuteAsync("""
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Pattern; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM auth.LoginCode WHERE Email LIKE @Pattern;
            DELETE FROM auth.EmailChange WHERE UserId IN @Users;
            DELETE FROM auth.AppUser WHERE UserId IN @Users;
            """, new { Pattern = $"%-{_suffix}@test.complice.local", Users = _users });
        if (Directory.Exists(_files)) Directory.Delete(_files, recursive: true);
    }

    private static EmailMessage Message(string to) => new(to, "Subject", "<p>Body</p>", "Body");

    private async Task<T> ScalarAsync<T>(string sql, object? parameters = null)
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<T>(sql, parameters);
    }

    [Fact]
    public async Task Email_change_needs_the_link_then_moves_the_account_and_tells_the_old_address()
    {
        var token = LoginCodes.GenerateLinkToken();
        Assert.Equal(EmailChangeRequestStatus.Sent, await _account.RequestEmailChangeAsync(_ownerId, Email("new"), token, "fr", Message(Email("new"))));
        Assert.True(await ScalarAsync<bool>("SELECT IsSensitive FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("new") }));
        Assert.Equal(Email("owner"), (await _auth.GetUserAsync(_ownerId))!.Email);

        var preview = await _account.FindEmailChangeAsync(token);
        Assert.Equal((_ownerId, Email("owner"), Email("new"), "fr"), (preview!.UserId, preview.OldEmail, preview.NewEmail, preview.Culture));

        var before = (await _auth.GetUserAsync(_ownerId))!.SessionVersion;
        var (status, userId) = await _account.ConfirmEmailChangeAsync(token, Message(Email("owner")));
        Assert.Equal((EmailChangeConfirmStatus.Changed, (int?)_ownerId), (status, userId));
        var changed = (await _auth.GetUserAsync(_ownerId))!;
        Assert.Equal(Email("new"), changed.Email);
        // Every session made before the change ends at its next recheck.
        Assert.Equal(before + 1, changed.SessionVersion);
        Assert.False(changed.AcceptsSession(before));
        Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @To", new { To = Email("owner") }));

        Assert.Equal(EmailChangeConfirmStatus.Invalid, (await _account.ConfirmEmailChangeAsync(token, Message(Email("owner")))).Status);
        Assert.Null(await _account.FindEmailChangeAsync(token));
    }

    [Fact]
    public async Task Email_change_to_an_address_with_an_account_changes_nothing()
    {
        await UserAsync("taken");
        var token = LoginCodes.GenerateLinkToken();
        await _account.RequestEmailChangeAsync(_ownerId, Email("taken"), token, "en", Message(Email("taken")));
        Assert.Equal(EmailChangeConfirmStatus.InUse, (await _account.ConfirmEmailChangeAsync(token, Message(Email("owner")))).Status);
        Assert.Equal(Email("owner"), (await _auth.GetUserAsync(_ownerId))!.Email);
    }

    [Fact]
    public async Task Email_change_requests_are_limited_and_a_new_one_cancels_the_old()
    {
        Assert.Equal(EmailChangeRequestStatus.Same, await _account.RequestEmailChangeAsync(_ownerId, Email("owner"), "x", "en", Message(Email("owner"))));
        var first = LoginCodes.GenerateLinkToken();
        Assert.Equal(EmailChangeRequestStatus.Sent, await _account.RequestEmailChangeAsync(_ownerId, Email("a"), first, "en", Message(Email("a"))));
        Assert.Equal(EmailChangeRequestStatus.Sent, await _account.RequestEmailChangeAsync(_ownerId, Email("b"), LoginCodes.GenerateLinkToken(), "en", Message(Email("b"))));
        Assert.Null(await _account.FindEmailChangeAsync(first));
        Assert.Equal(EmailChangeRequestStatus.Sent, await _account.RequestEmailChangeAsync(_ownerId, Email("c"), LoginCodes.GenerateLinkToken(), "en", Message(Email("c"))));
        Assert.Equal(EmailChangeRequestStatus.Limited, await _account.RequestEmailChangeAsync(_ownerId, Email("d"), LoginCodes.GenerateLinkToken(), "en", Message(Email("d"))));
    }

    [Fact]
    public async Task A_manager_deletes_their_account_but_an_owner_must_close_the_business()
    {
        var managerId = await UserAsync("manager", managerOf: _tenantId);
        Assert.Equal(DeleteUserStatus.CloseBusinessFirst, await _account.DeleteUserAsync(_ownerId));
        Assert.Equal(DeleteUserStatus.Deleted, await _account.DeleteUserAsync(managerId));

        Assert.Null(await _auth.GetUserAsync(managerId));
        var email = await ScalarAsync<string>("SELECT Email FROM auth.AppUser WHERE UserId = @Id", new { Id = managerId });
        Assert.EndsWith("@deleted.invalid", email);
        Assert.Equal(DeleteUserStatus.NotFound, await _account.DeleteUserAsync(managerId));
        Assert.NotNull(await _auth.GetUserAsync(_ownerId));
    }

    [Fact]
    public async Task Closing_needs_the_owner_and_the_exact_name()
    {
        var managerId = await UserAsync("manager", managerOf: _tenantId);
        Assert.Equal(CloseBusinessStatus.OwnerRequired, await _account.CloseBusinessAsync(_tenantId, managerId, "Account Test Inc."));
        Assert.Equal(CloseBusinessStatus.NameMismatch, await _account.CloseBusinessAsync(_tenantId, _ownerId, "Account Test"));
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.TenantClosure WHERE TenantId = @Id", new { Id = _tenantId }));
        Assert.Equal(_tenantId, (await _auth.GetUserAsync(_ownerId))!.TenantId);
    }

    [Fact]
    public async Task Closing_ends_access_at_once_and_the_purge_deletes_rows_and_files_only_when_due()
    {
        var managerId = await UserAsync("manager", managerOf: _tenantId);
        var publicId = (await new BusinessData(Connections).GetAsync(_tenantId))!.PublicId;
        var store = new LocalFileStore(_files);
        await store.SaveAsync($"tenants/{publicId:N}/training/proof.pdf", new MemoryStream([1, 2, 3]), "application/pdf");

        Assert.Equal(CloseBusinessStatus.Closed, await _account.CloseBusinessAsync(_tenantId, _ownerId, "  Account Test Inc. "));

        Assert.Null(await _auth.GetUserAsync(_ownerId));
        var manager = await _auth.GetUserAsync(managerId);
        Assert.Equal((null, UserRoles.Owner), (manager!.TenantId, manager.Role));

        var purge = new ClosedBusinessPurge(_account, store);
        await purge.RunAsync();
        Assert.True(await store.ExistsAsync($"tenants/{publicId:N}/training/proof.pdf"));
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => _account.PurgeBusinessAsync(_tenantId));

        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE ops.TenantClosure SET PurgeAfterUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TenantId = @Id", new { Id = _tenantId });
        Assert.True(await purge.RunAsync() >= 1);

        Assert.False(await store.ExistsAsync($"tenants/{publicId:N}/training/proof.pdf"));
        Assert.Null(await new BusinessData(Connections).GetAsync(_tenantId));
        Assert.NotNull(await ScalarAsync<DateTime?>("SELECT PurgedUtc FROM ops.TenantClosure WHERE TenantId = @Id", new { Id = _tenantId }));
        Assert.DoesNotContain(await _account.ListDueClosuresAsync(), c => c.TenantId == _tenantId);
    }

    [Fact]
    public async Task One_closed_business_that_cannot_be_deleted_never_holds_back_the_others()
    {
        var publicId = (await new BusinessData(Connections).GetAsync(_tenantId))!.PublicId;
        var store = new LocalFileStore(_files);
        await store.SaveAsync($"tenants/{publicId:N}/training/proof.pdf", new MemoryStream([1, 2, 3]), "application/pdf");
        Assert.Equal(CloseBusinessStatus.Closed, await _account.CloseBusinessAsync(_tenantId, _ownerId, "Account Test Inc."));

        // Two numbers no business has: one is not due any more, the other is due but its files cannot be deleted.
        var gone = new DueClosure(-Random.Shared.Next(1_000_000, 1_000_000_000), Guid.NewGuid());
        var stuck = new DueClosure(-Random.Shared.Next(1_000_000_000, 2_000_000_000), Guid.NewGuid());
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            UPDATE ops.TenantClosure SET PurgeAfterUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TenantId = @Id;
            INSERT ops.TenantClosure (TenantId, TenantPublicId, PurgeAfterUtc) VALUES (@Stuck, @StuckPublicId, DATEADD(MINUTE, -1, SYSUTCDATETIME()));
            """, new { Id = _tenantId, Stuck = stuck.TenantId, StuckPublicId = stuck.TenantPublicId });
        try
        {
            var purge = new ClosedBusinessPurge(_account, new FailingFolderStore(store, $"tenants/{stuck.TenantPublicId:N}"));
            var error = await Assert.ThrowsAsync<AggregateException>(() => purge.RunAsync([gone, stuck, new DueClosure(_tenantId, publicId)]));
            Assert.IsType<IOException>(Assert.Single(error.InnerExceptions));
            Assert.False(await store.ExistsAsync($"tenants/{publicId:N}/training/proof.pdf"));
            Assert.Null(await new BusinessData(Connections).GetAsync(_tenantId));
        }
        finally
        {
            await connection.ExecuteAsync("DELETE FROM ops.TenantClosure WHERE TenantId = @Id", new { Id = stuck.TenantId });
        }
    }

    /// <summary>A store that cannot delete one folder.</summary>
    private sealed class FailingFolderStore(IFileStore inner, string failingPrefix) : IFileStore
    {
        public Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken = default) => inner.SaveAsync(key, content, contentType, cancellationToken);
        public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default) => inner.OpenReadAsync(key, cancellationToken);
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) => inner.ExistsAsync(key, cancellationToken);
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) => inner.DeleteAsync(key, cancellationToken);
        public Task DeleteFolderAsync(string prefix, CancellationToken cancellationToken = default) =>
            prefix == failingPrefix ? throw new IOException("Test: this folder cannot be deleted.") : inner.DeleteFolderAsync(prefix, cancellationToken);
    }

    /// <summary>
    /// Director decision 2026-12-14: closing emails the owner (before the address is erased, from the business's
    /// province, body cleared once sent) a link to the copy of the records, which works until the deletion and no longer.
    /// </summary>
    [Fact]
    public async Task The_closing_email_links_to_the_records_until_they_are_deleted()
    {
        var token = LoginCodes.GenerateLinkToken();
        var notice = new ClosingNotice(LoginCodes.HashLinkToken(token), new EmailMessage("ignored@example.com", "Closed", $"<p>/en/closed-download/{token}</p>", "text"));
        Assert.Null(await _account.FindClosedDownloadAsync(token));
        Assert.Equal(CloseBusinessStatus.NameMismatch, await _account.CloseBusinessAsync(_tenantId, _ownerId, "Account Test", notice: notice));
        Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE Subject = N'Closed' AND ToAddress = @To", new { To = Email("owner") }));

        var publicId = (await new BusinessData(Connections).GetAsync(_tenantId))!.PublicId;
        Assert.Equal(CloseBusinessStatus.Closed, await _account.CloseBusinessAsync(_tenantId, _ownerId, "Account Test Inc.", notice: notice));

        await using (var connection = await Connections.OpenAsync())
        {
            var sent = await connection.QuerySingleAsync<(string To, bool Sensitive, string Province)>(
                "SELECT ToAddress, IsSensitive, JurisdictionCode FROM ops.EmailOutbox WHERE Subject = N'Closed' AND ToAddress = @To", new { To = Email("owner") });
            Assert.Equal((Email("owner"), true, "ON"), sent);
        }

        var found = await _account.FindClosedDownloadAsync(token);
        Assert.Equal((_tenantId, publicId), (found!.TenantId, found.TenantPublicId));
        Assert.Equal($"tenants/{publicId:N}/closing/records.zip", found.FileKey);   // in the business's folder: purged with it
        Assert.InRange(found.PurgeAfterUtc, DateTime.UtcNow.AddDays(AccountData.ClosedKeepDays - 1), DateTime.UtcNow.AddDays(AccountData.ClosedKeepDays + 1));
        Assert.Null(await _account.FindClosedDownloadAsync(LoginCodes.GenerateLinkToken()));
        Assert.Null(await _account.FindClosedDownloadAsync(""));

        // Once the waiting period is over, the link opens nothing, even before the purge has run.
        await using (var connection = await Connections.OpenAsync())
            await connection.ExecuteAsync("UPDATE ops.TenantClosure SET PurgeAfterUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TenantId = @Id", new { Id = _tenantId });
        Assert.Null(await _account.FindClosedDownloadAsync(token));
    }

    [Fact]
    public async Task Export_returns_every_table_without_hashes_and_only_this_business()
    {
        var tables = await _account.ExportBusinessAsync(_tenantId);
        Assert.Equal(AccountData.Tables, tables.Select(t => t.Name));
        Assert.Equal("Account Test Inc.", tables[0].Rows.Single()[tables[0].Columns.ToList().IndexOf("LegalName")]);
        Assert.NotEmpty(tables[1].Rows);
        Assert.Equal(Email("owner"), Assert.Single(tables[2].Rows)[1]);
        Assert.DoesNotContain(tables.SelectMany(t => t.Rows).SelectMany(r => r), v => v is byte[]);

        var me = await _account.ExportUserAsync(_ownerId);
        Assert.Equal((Email("owner"), UserRoles.Owner), (me!.Email, me.Role));
    }
}
