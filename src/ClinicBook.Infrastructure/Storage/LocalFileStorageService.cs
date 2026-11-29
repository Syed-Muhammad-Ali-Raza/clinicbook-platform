using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace ClinicBook.Infrastructure.Storage;

/// <summary>
/// Stores encrypted attachment bytes on the local file system, outside the web root.
/// </summary>
public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootPath;

    /// <summary>Initializes the local storage provider.</summary>
    /// <param name="options">File storage options.</param>
    public LocalFileStorageService(IOptions<FileStorageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _rootPath = Path.GetFullPath(options.Value.LocalPath);
    }

    /// <inheritdoc />
    public async Task<string> StoreAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        Directory.CreateDirectory(_rootPath);
        var storageKey = Guid.NewGuid().ToString("N");
        await File.WriteAllBytesAsync(Resolve(storageKey), content, cancellationToken).ConfigureAwait(false);
        return storageKey;
    }

    /// <inheritdoc />
    public async Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken = default)
        => await File.ReadAllBytesAsync(Resolve(storageKey), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        File.Delete(Resolve(storageKey));
        return Task.CompletedTask;
    }

    private string Resolve(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) ||
            storageKey.Contains(Path.DirectorySeparatorChar) ||
            storageKey.Contains(Path.AltDirectorySeparatorChar) ||
            storageKey.Contains("..", StringComparison.Ordinal) ||
            !string.Equals(Path.GetFileName(storageKey), storageKey, StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid storage key.", nameof(storageKey));
        }

        return Path.Combine(_rootPath, storageKey);
    }
}
