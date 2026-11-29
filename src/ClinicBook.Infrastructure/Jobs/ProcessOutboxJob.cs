using ClinicBook.Application.Features.Notifications.Commands.ProcessOutbox;
using MediatR;

namespace ClinicBook.Infrastructure.Jobs;

/// <summary>
/// Hangfire job that processes pending outbox messages.
/// </summary>
public sealed class ProcessOutboxJob
{
    private readonly IMediator _mediator;

    /// <summary>Initializes the job.</summary>
    public ProcessOutboxJob(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Runs the job.</summary>
    public async Task RunAsync()
    {
        await _mediator.Send(new ProcessOutboxCommand(), CancellationToken.None).ConfigureAwait(false);
    }
}
