using ClinicBook.Application.Common.Models;
using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Queries.ListMyAppointments;

/// <summary>Validates appointment list paging.</summary>
public sealed class ListMyAppointmentsQueryValidator : AbstractValidator<ListMyAppointmentsQuery>
{
    /// <summary>Initializes the validator.</summary>
    public ListMyAppointmentsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
    }
}
