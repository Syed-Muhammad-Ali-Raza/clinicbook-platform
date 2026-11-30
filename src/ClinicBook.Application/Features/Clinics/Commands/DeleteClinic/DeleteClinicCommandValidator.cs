using FluentValidation;

namespace ClinicBook.Application.Features.Clinics.Commands.DeleteClinic;

/// <summary>Validates clinic deletion requests.</summary>
public sealed class DeleteClinicCommandValidator : AbstractValidator<DeleteClinicCommand>
{
    /// <summary>Initializes the validator.</summary>
    public DeleteClinicCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}
