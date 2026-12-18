using Complice.Core.Storage;

namespace Complice.Core.Account;

/// <summary>
/// Deletes closed businesses whose waiting period is over: their rows, then their files ("tenants/{publicId}/"),
/// then marks them done. A failure leaves the business for the next run; each step is safe to repeat.
/// </summary>
public sealed class ClosedBusinessPurge(AccountData account, IFileStore files)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        var count = 0;
        foreach (var closure in await account.ListDueClosuresAsync(cancellationToken))
        {
            await PurgeAsync(closure, cancellationToken);
            count++;
        }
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
