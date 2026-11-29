using FluentValidation;

namespace ClinicBook.Application.Features.MedicalRecords.Queries.ListAppointmentMedicalNotes;

/// <summary>Validates medical note list requests.</summary>
public sealed class ListAppointmentMedicalNotesQueryValidator : AbstractValidator<ListAppointmentMedicalNotesQuery>
{
    /// <summary>Initializes the validator.</summary>
    public ListAppointmentMedicalNotesQueryValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).GreaterThanOrEqualTo(1);
    }
}
