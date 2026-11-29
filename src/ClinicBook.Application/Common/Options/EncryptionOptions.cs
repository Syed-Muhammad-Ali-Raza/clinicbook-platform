namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for authenticated encryption of clinical data. The key must never be committed.
/// </summary>
public sealed class EncryptionOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Encryption";

    /// <summary>Base64-encoded 32-byte AES key supplied by a secret store.</summary>
    public string Key { get; set; } = string.Empty;
}
