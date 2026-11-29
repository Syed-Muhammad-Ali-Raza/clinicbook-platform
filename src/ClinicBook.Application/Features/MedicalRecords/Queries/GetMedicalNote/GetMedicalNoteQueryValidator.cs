using FluentValidation;

namespace ClinicBook.Application.Features.MedicalRecords.Queries.GetMedicalNote;

/// <summary>Validates medical note fetch requests.</summary>
public sealed class GetMedicalNoteQueryValidator : AbstractValidator<GetMedicalNoteQuery>
{
    /// <summary>Initializes the validator.</summary>
    public GetMedicalNoteQueryValidator() => RuleFor(x => x.NoteId).NotEmpty();
}
