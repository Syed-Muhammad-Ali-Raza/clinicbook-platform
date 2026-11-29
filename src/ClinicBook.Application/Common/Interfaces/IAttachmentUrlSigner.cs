namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Signs and validates short-lived attachment download URLs.
/// </summary>
public interface IAttachmentUrlSigner
{
    /// <summary>Creates a signature for an attachment and expiry.</summary>
    /// <param name="attachmentId">Attachment identifier.</param>
    /// <param name="expiresUtc">UTC expiry time.</param>
    /// <returns>URL-safe signature.</returns>
    string Sign(Guid attachmentId, DateTime expiresUtc);

    /// <summary>Validates a signature in fixed time.</summary>
    /// <param name="attachmentId">Attachment identifier.</param>
    /// <param name="expiresUtc">UTC expiry time.</param>
    /// <param name="signature">Supplied signature.</param>
    /// <returns>True when the signature is authentic.</returns>
    bool TryValidate(Guid attachmentId, DateTime expiresUtc, string signature);
}
