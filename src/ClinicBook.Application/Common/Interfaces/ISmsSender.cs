namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Sends transactional SMS messages.
/// </summary>
public interface ISmsSender
{
    /// <summary>Sends an SMS message.</summary>
    Task SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);
}
