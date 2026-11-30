using ClinicBook.Application.Features.Admin.DTOs;
using FluentValidation;

namespace ClinicBook.Application.Features.Admin.Commands.UpdateAdminUser;

/// <summary>Validates administrative user updates.</summary>
public sealed class UpdateAdminUserCommandValidator : AbstractValidator<UpdateAdminUserCommand>
{
    /// <summary>Initializes the validator.</summary>
    public UpdateAdminUserCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Roles).NotEmpty().WithMessage("At least one role is required.");
        RuleForEach(x => x.Roles)
            .Must(role => AdminRoles.All.Contains(role, StringComparer.OrdinalIgnoreCase))
            .WithMessage("'{PropertyValue}' is not an assignable role.");
        RuleFor(x => x.Roles)
            .Must(roles => roles.Count == roles.Distinct(StringComparer.OrdinalIgnoreCase).Count())
            .WithMessage("Roles must be unique.");
    }
}
