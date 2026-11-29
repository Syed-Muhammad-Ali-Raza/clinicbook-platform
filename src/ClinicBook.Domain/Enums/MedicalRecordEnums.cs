namespace ClinicBook.Domain.Enums;

/// <summary>
/// Result of the malware scan performed before an attachment becomes available.
/// </summary>
public enum AttachmentScanStatus
{
    /// <summary>The file has not been scanned yet.</summary>
    Pending = 0,

    /// <summary>The file passed the malware scan.</summary>
    Clean = 1,

    /// <summary>The file was rejected by the malware scan.</summary>
    Infected = 2
}
