namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Outcome of an attachment malware scan.
/// </summary>
/// <param name="IsClean">True when the file passed the scan.</param>
/// <param name="Reason">Optional non-sensitive failure reason.</param>
public sealed record VirusScanResult(bool IsClean, string? Reason);

/// <summary>
/// Abstraction over a malware scanning hook for uploaded files.
/// </summary>
public interface IVirusScanner
{
    /// <summary>Scans an uploaded file before it is persisted.</summary>
    /// <param name="content">File bytes.</param>
    /// <param name="fileName">Original file name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The scan result.</returns>
    Task<VirusScanResult> ScanAsync(byte[] content, string fileName, CancellationToken cancellationToken = default);
}
