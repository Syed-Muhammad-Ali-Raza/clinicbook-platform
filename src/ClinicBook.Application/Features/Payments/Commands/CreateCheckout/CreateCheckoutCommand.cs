using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Payments.Commands.CreateCheckout;

/// <summary>
/// Creates a hosted checkout session for a held appointment.
/// </summary>
public sealed record CreateCheckoutCommand(Guid AppointmentId, string IdempotencyKey)
    : IRequest<Result<CheckoutDto>>, ITransactionalCommand;
