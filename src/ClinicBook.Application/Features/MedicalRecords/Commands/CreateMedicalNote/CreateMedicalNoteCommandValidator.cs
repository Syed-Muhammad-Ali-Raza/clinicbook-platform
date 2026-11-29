using FluentValidation;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.CreateMedicalNote;

/// <summary>Validates medical note creation requests.</summary>
public sealed class CreateMedicalNoteCommandValidator : AbstractValidator<CreateMedicalNoteCommand>
{
    /// <summary>Initializes the validator.</summary>
    public CreateMedicalNoteCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(50_000);
    }
}
