using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Maintenance.Commands.CleanupExpiredData;

/// <summary>
/// Removes expired refresh tokens and aged audit, notification, and outbox records.
/// </summary>
public sealed record CleanupExpiredDataCommand : IRequest<Result>, ITransactionalCommand;
