namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for encrypted attachment storage and upload limits.
/// </summary>
public sealed class FileStorageOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Storage";

    /// <summary>Storage provider name. Only <c>Local</c> is implemented.</summary>
    public string Provider { get; set; } = "Local";

    /// <summary>Directory used by the local provider. Must be outside the web root.</summary>
    public string LocalPath { get; set; } = "./uploads";

    /// <summary>Maximum accepted upload size in bytes.</summary>
    public long MaxFileSizeBytes { get; set; } = 10_000_000;

#pragma warning disable CA1819 // Configuration binder requires a mutable array for this list.
    /// <summary>Permitted file extensions, including the leading dot.</summary>
    public string[] AllowedExtensions { get; set; } =
    [
        ".pdf",
        ".png",
        ".jpg",
        ".jpeg",
        ".docx"
    ];
#pragma warning restore CA1819

    /// <summary>Lifetime of signed download URLs in minutes.</summary>
    public int SignedUrlMinutes { get; set; } = 10;
}
