namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Stores encrypted attachment bytes outside the web root.
/// </summary>
public interface IFileStorageService
{
    /// <summary>Stores content and returns an opaque storage key.</summary>
    /// <param name="content">Encrypted bytes to store.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Opaque key used to read the content later.</returns>
    Task<string> StoreAsync(byte[] content, CancellationToken cancellationToken = default);

    /// <summary>Reads content previously stored for the given key.</summary>
    /// <param name="storageKey">Opaque storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Stored bytes.</returns>
    Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken = default);

    /// <summary>Deletes content previously stored for the given key.</summary>
    /// <param name="storageKey">Opaque storage key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
