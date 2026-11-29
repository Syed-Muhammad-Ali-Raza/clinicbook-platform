using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Notifications.Commands.ProcessOutbox;

/// <summary>
/// Publishes pending outbox messages and records processing outcomes.
/// </summary>
public sealed class ProcessOutboxCommandHandler : IRequestHandler<ProcessOutboxCommand, Result>
{
    private readonly IRepository<OutboxMessage> _outboxMessages;
    private readonly IOutboxPublisher _outboxPublisher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly NotificationOptions _options;

    /// <summary>Initializes the handler.</summary>
    public ProcessOutboxCommandHandler(
        IRepository<OutboxMessage> outboxMessages,
        IOutboxPublisher outboxPublisher,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<NotificationOptions> options)
    {
        _outboxMessages = outboxMessages;
        _outboxPublisher = outboxPublisher;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ProcessOutboxCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var batchSize = Math.Clamp(_options.OutboxBatchSize, 1, 500);
        var messages = await _outboxMessages.ListAsync(
            new NotificationSpecifications.UnprocessedOutbox(batchSize, nowUtc),
            cancellationToken).ConfigureAwait(false);

        foreach (var message in messages)
        {
            try
            {
                await _outboxPublisher.PublishAsync(message, cancellationToken).ConfigureAwait(false);
                message.MarkProcessed(NormalizeUtc(_clock.UtcNow));
            }
            catch (Exception ex)
            {
                message.MarkFailed(ex.Message, NormalizeUtc(_clock.UtcNow));
            }
        }

        if (messages.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
