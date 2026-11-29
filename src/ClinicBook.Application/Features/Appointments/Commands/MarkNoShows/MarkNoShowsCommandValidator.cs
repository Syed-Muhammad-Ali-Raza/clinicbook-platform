using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Commands.MarkNoShows;

/// <summary>Validates no-show processing requests.</summary>
public sealed class MarkNoShowsCommandValidator : AbstractValidator<MarkNoShowsCommand>
{
    /// <summary>Initializes the validator. The command intentionally has no input.</summary>
    public MarkNoShowsCommandValidator()
    {
    }
}
