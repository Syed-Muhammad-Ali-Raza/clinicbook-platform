using FluentValidation;

namespace ClinicBook.Application.Features.Attachments.Queries.ListAppointmentAttachments;

/// <summary>Validates attachment list requests.</summary>
public sealed class ListAppointmentAttachmentsQueryValidator : AbstractValidator<ListAppointmentAttachmentsQuery>
{
    /// <summary>Initializes the validator.</summary>
    public ListAppointmentAttachmentsQueryValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).GreaterThanOrEqualTo(1);
    }
}
