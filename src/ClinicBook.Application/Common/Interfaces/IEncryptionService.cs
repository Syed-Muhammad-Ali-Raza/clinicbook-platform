namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Authenticated encryption for clinical content and file names.
/// </summary>
public interface IEncryptionService
{
    /// <summary>Encrypts a byte payload.</summary>
    /// <param name="plaintext">Plaintext bytes.</param>
    /// <returns>Ciphertext bytes including nonce and authentication tag.</returns>
    byte[] EncryptBytes(byte[] plaintext);

    /// <summary>Decrypts a byte payload.</summary>
    /// <param name="ciphertext">Ciphertext bytes including nonce and authentication tag.</param>
    /// <returns>Recovered plaintext bytes.</returns>
    byte[] DecryptBytes(byte[] ciphertext);

    /// <summary>Encrypts a string as a Base64 payload.</summary>
    /// <param name="plaintext">Plaintext string.</param>
    /// <returns>Base64 ciphertext.</returns>
    string Encrypt(string plaintext);

    /// <summary>Decrypts a Base64-encoded ciphertext into a string.</summary>
    /// <param name="ciphertext">Ciphertext bytes.</param>
    /// <returns>Recovered plaintext string.</returns>
    string Decrypt(byte[] ciphertext);
}
