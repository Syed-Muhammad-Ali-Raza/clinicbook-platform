using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Infrastructure.Identity;

/// <summary>
/// Identity-backed implementation of administrative user management.
/// </summary>
public sealed class AdminUserService : IAdminUserService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly IClock _clock;

    /// <summary>Initializes the service.</summary>
    public AdminUserService(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IClock clock)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<PagedResult<AdminUserDto>> ListAsync(
        string? search,
        string? role,
        Guid? clinicId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = isActive == false
            ? _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.IsDeleted)
            : _db.Users.AsNoTracking().Where(u => !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper/Contains; StringComparison overloads are not consistently translatable.
            query = query.Where(u =>
                (u.Email != null && u.Email.ToUpper().Contains(term)) ||
                (u.FirstName != null && u.FirstName.ToUpper().Contains(term)) ||
                (u.LastName != null && u.LastName.ToUpper().Contains(term)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalizedRole = role.Trim().ToUpperInvariant();
            var userIds = await (from userRole in _db.UserRoles
                                 join identityRole in _db.Roles on userRole.RoleId equals identityRole.Id
                                 where identityRole.NormalizedName == normalizedRole
                                 select userRole.UserId)
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            query = query.Where(u => userIds.Contains(u.Id));
        }

        if (clinicId.HasValue)
        {
            query = query.Where(u => u.ClinicId == clinicId.Value);
        }

        var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var users = await query
            .OrderBy(static u => u.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var userIdsOnPage = users.Select(static u => u.Id).ToHashSet();
        var roles = userIdsOnPage.Count == 0
            ? []
            : await (from userRole in _db.UserRoles
                     join identityRole in _db.Roles on userRole.RoleId equals identityRole.Id
                     where userIdsOnPage.Contains(userRole.UserId)
                     select new { userRole.UserId, identityRole.Name })
                .ToListAsync(cancellationToken).ConfigureAwait(false);

        var items = users.Select(u => new AdminUserDto(
            u.Id,
            u.Email ?? string.Empty,
            BuildDisplayName(u.FirstName, u.LastName),
            u.ClinicId,
            !u.IsDeleted,
            u.EmailConfirmed,
            roles.Where(r => r.UserId == u.Id && r.Name is not null)
                .Select(static r => r.Name!)
                .OrderBy(static name => name, StringComparer.Ordinal)
                .ToList()))
            .ToList();

        return new PagedResult<AdminUserDto>(items, total, page, pageSize);
    }

    /// <inheritdoc />
    public async Task<Result<AdminUserDto>> UpdateAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        Guid? clinicId,
        bool isActive,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        if (userId == currentUserId)
        {
            return Result<AdminUserDto>.Failure(
                Error.Forbidden("Admin.SelfUpdateDenied", "Administrators cannot modify their own account through this endpoint."));
        }

        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result<AdminUserDto>.Failure(Error.NotFound("Admin.UserNotFound", "User was not found."));
        }

        var desiredRoles = new List<string>();
        foreach (var candidate in roles)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            var role = await _roleManager.FindByNameAsync(candidate.Trim()).ConfigureAwait(false);
            if (role?.Name is null)
            {
                return Result<AdminUserDto>.Failure(
                    Error.Validation("Admin.RoleNotFound", "One or more roles do not exist."));
            }

            if (!desiredRoles.Contains(role.Name, StringComparer.OrdinalIgnoreCase))
            {
                desiredRoles.Add(role.Name);
            }
        }

        if (desiredRoles.Count == 0)
        {
            return Result<AdminUserDto>.Failure(
                Error.Validation("Admin.RoleRequired", "At least one role is required."));
        }

        var now = _clock.UtcNow;
        user.ClinicId = clinicId;
        user.IsDeleted = !isActive;
        user.DeletedAtUtc = isActive ? null : now;
        user.UpdatedAtUtc = now;
        user.UpdatedBy = currentUserId.ToString();

        var updateResult = await _userManager.UpdateAsync(user).ConfigureAwait(false);
        if (!updateResult.Succeeded)
        {
            return Result<AdminUserDto>.Failure(
                Error.Failure("Admin.UserUpdateFailed", "The user could not be updated."));
        }

        var currentRoles = await _userManager.GetRolesAsync(user).ConfigureAwait(false);
        var rolesToRemove = currentRoles.Except(desiredRoles, StringComparer.OrdinalIgnoreCase).ToList();
        var rolesToAdd = desiredRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();

        if (rolesToRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove).ConfigureAwait(false);
            if (!removeResult.Succeeded)
            {
                return Result<AdminUserDto>.Failure(
                    Error.Failure("Admin.UserUpdateFailed", "The user's roles could not be updated."));
            }
        }

        if (rolesToAdd.Count > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd).ConfigureAwait(false);
            if (!addResult.Succeeded)
            {
                return Result<AdminUserDto>.Failure(
                    Error.Failure("Admin.UserUpdateFailed", "The user's roles could not be updated."));
            }
        }

        if (!isActive)
        {
            var activeTokens = await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var token in activeTokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedReason = "User disabled by administrator.";
            }

            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var assignedRoles = await _userManager.GetRolesAsync(user).ConfigureAwait(false);
        return Result<AdminUserDto>.Success(new AdminUserDto(
            user.Id,
            user.Email ?? string.Empty,
            BuildDisplayName(user.FirstName, user.LastName),
            user.ClinicId,
            !user.IsDeleted,
            user.EmailConfirmed,
            assignedRoles.OrderBy(static name => name, StringComparer.Ordinal).ToList()));
    }

    private static string? BuildDisplayName(string? firstName, string? lastName)
    {
        var parts = new[] { firstName?.Trim(), lastName?.Trim() }
            .Where(static part => !string.IsNullOrWhiteSpace(part));
        var displayName = string.Join(" ", parts);
        return displayName.Length == 0 ? null : displayName;
    }
}
