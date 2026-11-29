using ClinicBook.Application.Common.Interfaces;

namespace ClinicBook.Infrastructure.Storage;

/// <summary>
/// Development placeholder for malware scanning. Production deployments should replace this
/// registration with a real scanning hook (for example ClamAV) through dependency injection.
/// </summary>
public sealed class NoOpVirusScanner : IVirusScanner
{
    /// <inheritdoc />
    public Task<VirusScanResult> ScanAsync(byte[] content, string fileName, CancellationToken cancellationToken = default)
        => Task.FromResult(new VirusScanResult(true, null));
}
