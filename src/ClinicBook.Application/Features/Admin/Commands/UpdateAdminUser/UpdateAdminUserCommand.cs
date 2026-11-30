using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Commands.UpdateAdminUser;

/// <summary>Replaces a user's roles and updates clinic scope and active state.</summary>
public sealed record UpdateAdminUserCommand(
    Guid UserId,
    IReadOnlyCollection<string> Roles,
    Guid? ClinicId,
    bool IsActive)
    : ICommand<Result<AdminUserDto>>, ITransactionalCommand, IAuthorizedRequest
{
    /// <inheritdoc />
    IReadOnlyCollection<string> IAuthorizedRequest.Roles => [AdminRoles.Admin];
}
