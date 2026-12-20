using Complice.Core.Storage;
using Microsoft.Data.SqlClient;

namespace Complice.Core.Account;

/// <summary>
/// Deletes closed businesses whose waiting period is over: their rows, then their files ("tenants/{publicId}/"),
/// then marks them done. A failure leaves the business for the next run; each step is safe to repeat.
/// </summary>
public sealed class ClosedBusinessPurge(AccountData account, IFileStore files)
{
    /// <summary>The number tenant.Tenant_Purge throws when the business is not closed or not due.</summary>
    private const int NotDue = 50092;

    public async Task<int> RunAsync(CancellationToken cancellationToken = default) =>
        await RunAsync(await account.ListDueClosuresAsync(cancellationToken), cancellationToken);

    /// <summary>Deletes each business of the list; returns how many. One failure never stops the others.</summary>
    public async Task<int> RunAsync(IReadOnlyList<DueClosure> due, CancellationToken cancellationToken = default)
    {
        var count = 0;
        List<Exception>? failures = null;
        foreach (var closure in due)
        {
            try
            {
                await PurgeAsync(closure, cancellationToken);
                count++;
            }
            catch (SqlException ex) when (ex.Number == NotDue)
            {
                // No longer due since the list was read (deleted or reset meanwhile): nothing to do.
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                (failures ??= []).Add(ex);
            }
        }
        // One business that fails never holds back the others; the error is still reported.
        if (failures is not null)
            throw new AggregateException($"{failures.Count} closed business(es) could not be deleted.", failures);
        return count;
    }

    /// <summary>One closed business: its rows (nothing left to delete is fine), then its files, then marked done.</summary>
    public async Task PurgeAsync(DueClosure closure, CancellationToken cancellationToken = default)
    {
        await account.PurgeBusinessAsync(closure.TenantId, cancellationToken);
        await files.DeleteFolderAsync($"tenants/{closure.TenantPublicId:N}", cancellationToken);
        await account.MarkPurgedAsync(closure.TenantId, cancellationToken);
    }
}
