using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Payments.Commands.RefundPayment;

/// <summary>
/// Refunds all or part of a captured payment. Restricted to clinic staff.
/// </summary>
public sealed record RefundPaymentCommand(Guid PaymentId, long? AmountMinor, string Reason)
    : IRequest<Result<RefundDto>>, ITransactionalCommand, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
