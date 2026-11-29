using FluentValidation;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.ArchiveMedicalNote;

/// <summary>Validates medical note archive requests.</summary>
public sealed class ArchiveMedicalNoteCommandValidator : AbstractValidator<ArchiveMedicalNoteCommand>
{
    /// <summary>Initializes the validator.</summary>
    public ArchiveMedicalNoteCommandValidator() => RuleFor(x => x.NoteId).NotEmpty();
}
