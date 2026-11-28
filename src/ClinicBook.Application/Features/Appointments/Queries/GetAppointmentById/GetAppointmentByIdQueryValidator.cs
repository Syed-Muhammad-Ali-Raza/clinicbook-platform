using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Queries.GetAppointmentById;

/// <summary>Validates appointment detail requests.</summary>
public sealed class GetAppointmentByIdQueryValidator : AbstractValidator<GetAppointmentByIdQuery>
{
    /// <summary>Initializes the validator.</summary>
    public GetAppointmentByIdQueryValidator()
        => RuleFor(x => x.AppointmentId).NotEmpty();
}
