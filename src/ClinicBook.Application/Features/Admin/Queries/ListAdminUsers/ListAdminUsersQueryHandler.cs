using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Queries.ListAdminUsers;

/// <summary>Lists identity users through the Identity-backed admin service.</summary>
public sealed class ListAdminUsersQueryHandler : IRequestHandler<ListAdminUsersQuery, Result<PagedResult<AdminUserDto>>>
{
    private readonly IAdminUserService _users;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public ListAdminUsersQueryHandler(
        IAdminUserService users,
        ICurrentUser currentUser,
        IAuditService audit)
    {
        _users = users;
        _currentUser = currentUser;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminUserDto>>> Handle(
        ListAdminUsersQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var scope = AdminRequestHelpers.ResolveClinicScope(_currentUser, request.ClinicId);
        if (scope.IsFailure)
        {
            return Result<PagedResult<AdminUserDto>>.Failure(scope.Error!);
        }

        var users = await _users.ListAsync(
            request.Search,
            request.Role,
            scope.Value,
            request.IsActive,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.UsersListed",
            userId: _currentUser.UserId,
            entityType: "User",
            details: "User directory searched.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<PagedResult<AdminUserDto>>.Success(users);
    }
}
