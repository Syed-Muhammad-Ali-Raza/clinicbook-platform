using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace ClinicBook.Infrastructure.Storage;

/// <summary>
/// HMAC-SHA256 signer for short-lived attachment download URLs. The signing key is
/// derived from the encryption key so no additional secret is required.
/// </summary>
public sealed class HmacAttachmentUrlSigner : IAttachmentUrlSigner
{
    private const int KeySizeBytes = 32;
    private static readonly byte[] SigningContext = Encoding.UTF8.GetBytes("clinicbook:attachment-download:v1");

    private readonly byte[] _key;

    /// <summary>Initializes the signer.</summary>
    /// <param name="options">Encryption options containing the base64 master key.</param>
    /// <exception cref="InvalidOperationException">Thrown when the key is missing or malformed.</exception>
    public HmacAttachmentUrlSigner(IOptions<EncryptionOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var configuredKey = options.Value.Key;
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            throw new InvalidOperationException("Encryption:Key must be configured to sign attachment URLs.");
        }

        byte[] masterKey;
        try
        {
            masterKey = Convert.FromBase64String(configuredKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("Encryption:Key must be valid Base64.", exception);
        }

        if (masterKey.Length != KeySizeBytes)
        {
            CryptographicOperations.ZeroMemory(masterKey);
            throw new InvalidOperationException("Encryption:Key must decode to exactly 32 bytes.");
        }

        _key = HMACSHA256.HashData(masterKey, SigningContext);
        CryptographicOperations.ZeroMemory(masterKey);
    }

    /// <inheritdoc />
    public string Sign(Guid attachmentId, DateTime expiresUtc)
    {
        var payload = Payload(attachmentId, expiresUtc);
        return ToBase64Url(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload)));
    }

    /// <inheritdoc />
    public bool TryValidate(Guid attachmentId, DateTime expiresUtc, string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        var expected = Sign(attachmentId, expiresUtc);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature));
    }

    private static string Payload(Guid attachmentId, DateTime expiresUtc)
    {
        var normalized = expiresUtc.Kind switch
        {
            DateTimeKind.Utc => expiresUtc,
            DateTimeKind.Local => expiresUtc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(expiresUtc, DateTimeKind.Utc)
        };

        return string.Create(CultureInfo.InvariantCulture, $"{attachmentId}:{normalized:O}");
    }

    private static string ToBase64Url(byte[] hash)
        => Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
