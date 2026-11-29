using ClinicBook.Application.Features.Reminders.Commands.SendAppointmentReminders;
using MediatR;

namespace ClinicBook.Infrastructure.Jobs;

/// <summary>
/// Hangfire job that sends appointment reminders.
/// </summary>
public sealed class SendAppointmentRemindersJob
{
    private readonly IMediator _mediator;

    /// <summary>Initializes the job.</summary>
    public SendAppointmentRemindersJob(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Runs the job.</summary>
    public async Task RunAsync()
    {
        await _mediator.Send(new SendAppointmentRemindersCommand(), CancellationToken.None).ConfigureAwait(false);
    }
}
