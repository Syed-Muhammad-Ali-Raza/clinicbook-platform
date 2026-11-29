using FluentValidation;

namespace ClinicBook.Application.Features.Notifications.Commands.ProcessOutbox;

/// <summary>Validates outbox processing requests.</summary>
public sealed class ProcessOutboxCommandValidator : AbstractValidator<ProcessOutboxCommand>
{
    /// <summary>Initializes the validator. The command intentionally has no input.</summary>
    public ProcessOutboxCommandValidator()
    {
    }
}
