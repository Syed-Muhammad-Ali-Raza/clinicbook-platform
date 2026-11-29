using System.Security.Cryptography;
using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace ClinicBook.Infrastructure.Security;

/// <summary>
/// AES-GCM implementation of <see cref="IEncryptionService"/>. Ciphertext layout is
/// nonce (12 bytes) followed by ciphertext and a 16-byte authentication tag.
/// </summary>
public sealed class AesGcmEncryptionService : IEncryptionService
{
    private const int KeySizeBytes = 32;
    private const int NonceSizeBytes = 12;
    private const int TagSizeBytes = 16;
    private const int OverheadBytes = NonceSizeBytes + TagSizeBytes;

    private readonly byte[] _key;

    /// <summary>Initializes the service with a base64-encoded 32-byte key.</summary>
    /// <param name="options">Encryption options supplied by configuration.</param>
    /// <exception cref="InvalidOperationException">Thrown when the key is missing, malformed or the wrong size.</exception>
    public AesGcmEncryptionService(IOptions<EncryptionOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var configuredKey = options.Value.Key;
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            throw new InvalidOperationException("Encryption:Key must be configured with a base64-encoded 32-byte key.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(configuredKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("Encryption:Key must be valid Base64.", exception);
        }

        if (key.Length != KeySizeBytes)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException("Encryption:Key must decode to exactly 32 bytes.");
        }

        _key = key;
    }

    /// <inheritdoc />
    public byte[] EncryptBytes(byte[] plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        var nonce = new byte[NonceSizeBytes];
        RandomNumberGenerator.Fill(nonce);

        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSizeBytes];
        using (var aes = new AesGcm(_key, TagSizeBytes))
        {
            aes.Encrypt(nonce, plaintext, ciphertext, tag);
        }

        var result = new byte[OverheadBytes + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, NonceSizeBytes);
        Buffer.BlockCopy(ciphertext, 0, result, NonceSizeBytes, ciphertext.Length);
        Buffer.BlockCopy(tag, 0, result, NonceSizeBytes + ciphertext.Length, TagSizeBytes);
        CryptographicOperations.ZeroMemory(tag);
        return result;
    }

    /// <inheritdoc />
    public byte[] DecryptBytes(byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        if (ciphertext.Length < OverheadBytes)
        {
            throw new ArgumentException("Ciphertext is too short to contain a nonce and authentication tag.", nameof(ciphertext));
        }

        var nonce = new byte[NonceSizeBytes];
        var encrypted = new byte[ciphertext.Length - OverheadBytes];
        var tag = new byte[TagSizeBytes];
        Buffer.BlockCopy(ciphertext, 0, nonce, 0, NonceSizeBytes);
        Buffer.BlockCopy(ciphertext, NonceSizeBytes, encrypted, 0, encrypted.Length);
        Buffer.BlockCopy(ciphertext, NonceSizeBytes + encrypted.Length, tag, 0, TagSizeBytes);

        var plaintext = new byte[encrypted.Length];
        try
        {
            using var aes = new AesGcm(_key, TagSizeBytes);
            aes.Decrypt(nonce, encrypted, tag, plaintext);
        }
        catch (CryptographicException exception)
        {
            CryptographicOperations.ZeroMemory(plaintext);
            throw new InvalidOperationException("Encrypted payload failed authentication.", exception);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(tag);
        }

        return plaintext;
    }

    /// <inheritdoc />
    public string Encrypt(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        return Convert.ToBase64String(EncryptBytes(Encoding.UTF8.GetBytes(plaintext)));
    }

    /// <inheritdoc />
    public string Decrypt(byte[] ciphertext) => Encoding.UTF8.GetString(DecryptBytes(ciphertext));
}
