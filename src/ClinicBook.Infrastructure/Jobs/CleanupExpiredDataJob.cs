using ClinicBook.Application.Features.Maintenance.Commands.CleanupExpiredData;
using MediatR;

namespace ClinicBook.Infrastructure.Jobs;

/// <summary>
/// Hangfire wrapper for the expired-data cleanup command.
/// </summary>
public sealed class CleanupExpiredDataJob
{
    private readonly IMediator _mediator;

    /// <summary>Initializes a new instance of the <see cref="CleanupExpiredDataJob"/> class.</summary>
    public CleanupExpiredDataJob(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Runs the cleanup command.</summary>
    public async Task RunAsync()
    {
        await _mediator.Send(new CleanupExpiredDataCommand(), CancellationToken.None).ConfigureAwait(false);
    }
}
