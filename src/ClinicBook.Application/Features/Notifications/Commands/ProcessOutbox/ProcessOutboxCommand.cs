using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Commands.ProcessOutbox;

/// <summary>
/// Processes pending outbox messages.
/// </summary>
public sealed record ProcessOutboxCommand : IRequest<Result>, ITransactionalCommand;
