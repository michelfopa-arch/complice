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
            await account.PurgeBusinessAsync(closure.TenantId, cancellationToken);
            await files.DeleteFolderAsync($"tenants/{closure.TenantPublicId:N}", cancellationToken);
            await account.MarkPurgedAsync(closure.TenantId, cancellationToken);
            count++;
        }
        return count;
    }
}
