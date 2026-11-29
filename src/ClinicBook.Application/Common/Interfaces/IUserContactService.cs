namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Contact details used for notification delivery.
/// </summary>
/// <param name="UserId">User identifier.</param>
/// <param name="Email">Email address, if available.</param>
/// <param name="PhoneNumber">Phone number, if available.</param>
public sealed record UserContactDto(Guid UserId, string? Email, string? PhoneNumber);

/// <summary>
/// Resolves contact information for a user.
/// </summary>
public interface IUserContactService
{
    /// <summary>Gets contact information for a user.</summary>
    Task<UserContactDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}
