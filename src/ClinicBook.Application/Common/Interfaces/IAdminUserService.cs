using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Administrative operations over ASP.NET Core Identity users.
/// </summary>
public interface IAdminUserService
{
    /// <summary>Lists users with optional filters.</summary>
    Task<PagedResult<AdminUserDto>> ListAsync(
        string? search,
        string? role,
        Guid? clinicId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Replaces a user's roles and updates clinic scope and active state.</summary>
    Task<Result<AdminUserDto>> UpdateAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        Guid? clinicId,
        bool isActive,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
}
