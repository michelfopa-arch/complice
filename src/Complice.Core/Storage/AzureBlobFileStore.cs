using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Complice.Core.Storage;

/// <summary>Stores files in Azure Blob Storage. Signs in with the App Service's managed identity: no key in configuration.</summary>
public sealed class AzureBlobFileStore : IFileStore
{
    private readonly BlobContainerClient _container;

    public AzureBlobFileStore(Uri serviceUri, string containerName)
    {
        _container = new BlobServiceClient(serviceUri, new DefaultAzureCredential()).GetBlobContainerClient(containerName);
    }

    public async Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(FileKey.Validate(key));
        await blob.UploadAsync(content, new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } }, cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(FileKey.Validate(key));
        return await blob.ExistsAsync(cancellationToken) ? await blob.OpenReadAsync(cancellationToken: cancellationToken) : null;
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
        await _container.GetBlobClient(FileKey.Validate(key)).ExistsAsync(cancellationToken);

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
        await _container.DeleteBlobIfExistsAsync(FileKey.Validate(key), DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);

    public async Task DeleteFolderAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var folder = FileKey.Validate(prefix) + "/";
        await foreach (var blob in _container.GetBlobsAsync(BlobTraits.None, BlobStates.None, folder, cancellationToken))
        {
            await _container.DeleteBlobIfExistsAsync(blob.Name, DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);
        }
    }
}
