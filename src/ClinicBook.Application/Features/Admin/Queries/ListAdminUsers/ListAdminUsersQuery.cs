using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Queries.ListAdminUsers;

/// <summary>Requests a filtered page of identity users.</summary>
public sealed record ListAdminUsersQuery(
    string? Search,
    string? Role,
    Guid? ClinicId,
    bool? IsActive,
    int Page = 1,
    int PageSize = 20)
    : IQuery<Result<PagedResult<AdminUserDto>>>, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => [AdminRoles.Admin];
}
