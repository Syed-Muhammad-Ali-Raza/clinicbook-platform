using FluentValidation;

namespace ClinicBook.Application.Features.Clinics.Commands.UpdateClinic;

/// <summary>Validates clinic updates.</summary>
public sealed class UpdateClinicCommandValidator : AbstractValidator<UpdateClinicCommand>
{
    /// <summary>Initializes the validator.</summary>
    public UpdateClinicCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.TimeZone).NotEmpty().MaximumLength(64);
    }
}
