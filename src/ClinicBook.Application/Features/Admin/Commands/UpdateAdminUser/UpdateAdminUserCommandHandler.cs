using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Commands.UpdateAdminUser;

/// <summary>Updates an identity user and audits the sensitive change.</summary>
public sealed class UpdateAdminUserCommandHandler : IRequestHandler<UpdateAdminUserCommand, Result<AdminUserDto>>
{
    private readonly IAdminUserService _users;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public UpdateAdminUserCommandHandler(
        IAdminUserService users,
        ICurrentUser currentUser,
        IAuditService audit)
    {
        _users = users;
        _currentUser = currentUser;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<AdminUserDto>> Handle(
        UpdateAdminUserCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Result<AdminUserDto>.Failure(
                Error.Unauthorized("Admin.Unauthenticated", "Authentication is required."));
        }

        var result = await _users.UpdateAsync(
            request.UserId,
            request.Roles,
            request.ClinicId,
            request.IsActive,
            _currentUser.UserId.Value,
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.UserUpdated",
            outcome: result.IsSuccess ? "Success" : "Failure",
            userId: _currentUser.UserId,
            entityType: "User",
            entityId: request.UserId.ToString(),
            details: result.IsSuccess
                ? "User roles, clinic scope, and active state updated."
                : result.Error?.Message,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return result;
    }
}
