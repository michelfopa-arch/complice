namespace Complice.Core.Storage;

/// <summary>
/// Saves and reads files by relative key, such as "tenants/{tenantPublicId}/binders/{fileId}.pdf" (AD-8).
/// The database stores only the key, never a path or URL, so the provider can change without touching data.
/// </summary>
public interface IFileStore
{
    Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Returns null when the file does not exist.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Deletes one file. No error when it does not exist.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Deletes every file whose key starts with "<paramref name="prefix"/>/" (a closed business's folder). No error when there is none.</summary>
    Task DeleteFolderAsync(string prefix, CancellationToken cancellationToken = default);
}

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>"Local" or "AzureBlob".</summary>
    public string Provider { get; set; } = "Local";

    /// <summary>Local provider: root folder. Environment variables such as %LOCALAPPDATA% are expanded.</summary>
    public string LocalRoot { get; set; } = @"%LOCALAPPDATA%\Complice\files";

    /// <summary>AzureBlob provider: account URL, for example https://complicefiles.blob.core.windows.net. Access uses managed identity.</summary>
    public string? BlobServiceUri { get; set; }

    public string BlobContainer { get; set; } = "files";
}

public static class FileKey
{
    /// <summary>Accepts "a/b/c.pdf" style keys only: relative, forward slashes, no "." or ".." segments.</summary>
    public static string Validate(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.StartsWith('/') || key.Contains('\\') || key.Contains(':'))
        {
            throw new ArgumentException($"Invalid file key '{key}'.", nameof(key));
        }

        foreach (var segment in key.Split('/'))
        {
            if (segment.Length == 0 || segment == "." || segment == "..")
            {
                throw new ArgumentException($"Invalid file key '{key}'.", nameof(key));
            }
        }

        return key;
    }
}
