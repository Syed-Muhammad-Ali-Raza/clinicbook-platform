using ClinicBook.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace ClinicBook.Infrastructure.Identity;

/// <summary>
/// Resolves user contact information from ASP.NET Core Identity.
/// </summary>
public sealed class UserContactService : IUserContactService
{
    private readonly UserManager<ApplicationUser> _userManager;

    /// <summary>Initializes the service.</summary>
    public UserContactService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    /// <inheritdoc />
    public async Task<UserContactDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var user = await _userManager.FindByIdAsync(userId.ToString()).ConfigureAwait(false);
        return user is null ? null : new UserContactDto(userId, user.Email, user.PhoneNumber);
    }
}
