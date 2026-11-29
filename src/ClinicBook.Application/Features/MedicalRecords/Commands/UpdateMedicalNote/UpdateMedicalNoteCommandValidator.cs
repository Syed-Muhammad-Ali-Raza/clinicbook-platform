using FluentValidation;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.UpdateMedicalNote;

/// <summary>Validates medical note update requests.</summary>
public sealed class UpdateMedicalNoteCommandValidator : AbstractValidator<UpdateMedicalNoteCommand>
{
    /// <summary>Initializes the validator.</summary>
    public UpdateMedicalNoteCommandValidator()
    {
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(50_000);
    }
}
