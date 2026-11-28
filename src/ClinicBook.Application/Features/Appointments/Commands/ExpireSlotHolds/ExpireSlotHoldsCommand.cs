using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.ExpireSlotHolds;

/// <summary>
/// Expires holds whose grace period has elapsed and releases their slots.
/// </summary>
public sealed record ExpireSlotHoldsCommand : IRequest<Result>, ITransactionalCommand;
