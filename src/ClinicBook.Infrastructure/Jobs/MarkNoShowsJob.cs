using ClinicBook.Application.Features.Appointments.Commands.MarkNoShows;
using MediatR;

namespace ClinicBook.Infrastructure.Jobs;

/// <summary>
/// Hangfire job that marks overdue confirmed appointments as no-shows.
/// </summary>
public sealed class MarkNoShowsJob
{
    private readonly IMediator _mediator;

    /// <summary>Initializes the job.</summary>
    public MarkNoShowsJob(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Runs the job.</summary>
    public async Task RunAsync()
    {
        await _mediator.Send(new MarkNoShowsCommand(), CancellationToken.None).ConfigureAwait(false);
    }
}
