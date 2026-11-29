using ClinicBook.Application.Features.Appointments.Commands.ExpireSlotHolds;
using MediatR;

namespace ClinicBook.Infrastructure.Jobs;

/// <summary>
/// Hangfire job that expires stale slot holds.
/// </summary>
public sealed class ExpireSlotHoldsJob
{
    private readonly IMediator _mediator;

    /// <summary>Initializes the job.</summary>
    public ExpireSlotHoldsJob(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Runs the job.</summary>
    public async Task RunAsync()
    {
        await _mediator.Send(new ExpireSlotHoldsCommand(), CancellationToken.None).ConfigureAwait(false);
    }
}
