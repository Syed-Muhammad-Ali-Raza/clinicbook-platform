using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;

namespace ClinicBook.Application.Features.Payments.Commands.RefundPayment;

/// <summary>
/// Issues a refund through the payment provider and records it in the database.
/// </summary>
public sealed class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, Result<RefundDto>>
{
    private static readonly string[] RefundRoles = ["Admin", "ClinicManager"];

    private readonly IRepository<Payment> _payments;
    private readonly IRepository<Refund> _refunds;
    private readonly IRepository<Appointment> _appointments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPaymentGateway _gateway;

    /// <summary>Initializes the handler.</summary>
    public RefundPaymentCommandHandler(
        IRepository<Payment> payments,
        IRepository<Refund> refunds,
        IRepository<Appointment> appointments,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPaymentGateway gateway)
    {
        _payments = payments;
        _refunds = refunds;
        _appointments = appointments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _gateway = gateway;
    }

    /// <inheritdoc />
    public async Task<Result<RefundDto>> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _payments.GetByIdAsync(request.PaymentId, cancellationToken).ConfigureAwait(false);
        if (payment is null)
        {
            return Failure("Payment.NotFound", "Payment was not found.", ErrorType.NotFound);
        }

        var appointment = await _appointments.GetByIdAsync(payment.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Failure("Appointment.NotFound", "Appointment was not found.", ErrorType.NotFound);
        }

        if (!_currentUser.Roles.Any(role => RefundRoles.Contains(role, StringComparer.OrdinalIgnoreCase)))
        {
            return Failure("Payment.Forbidden", "You are not permitted to issue refunds.", ErrorType.Forbidden);
        }

        if (_currentUser.ClinicId.HasValue && appointment.ClinicId != _currentUser.ClinicId.Value)
        {
            return Failure("Payment.Forbidden", "The payment is outside your clinic scope.", ErrorType.Forbidden);
        }

        if (payment.Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded))
        {
            return Failure("Payment.InvalidState", "Only captured payments can be refunded.", ErrorType.Conflict);
        }

        var amount = request.AmountMinor ?? (payment.AmountMinor - payment.RefundedMinor);
        if (amount <= 0 || amount > payment.AmountMinor - payment.RefundedMinor)
        {
            return Failure("Payment.InvalidAmount", "Refund amount exceeds the refundable balance.", ErrorType.Validation);
        }

        if (string.IsNullOrWhiteSpace(payment.StripePaymentIntentId))
        {
            return Failure("Payment.RefundFailed", "The payment cannot be refunded yet.", ErrorType.Conflict);
        }

        var result = await _gateway.RefundAsync(new RefundRequest(
            payment.StripePaymentIntentId,
            amount,
            payment.CurrencyCode,
            request.Reason,
            $"refund:{payment.Id}:{Guid.NewGuid():N}"), cancellationToken).ConfigureAwait(false);
        if (!result.Succeeded)
        {
            return Failure("Payment.RefundFailed", result.FailureReason ?? "The refund could not be processed.", ErrorType.Conflict);
        }

        var refund = Refund.Create(payment.Id, amount, payment.CurrencyCode, request.Reason);
        refund.MarkSucceeded(result.RefundId);
        payment.RecordRefund(amount);

        await _refunds.AddAsync(refund, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<RefundDto>.Success(PaymentMapper.ToDto(refund));
    }

    private static Result<RefundDto> Failure(string code, string message, ErrorType type)
        => Result<RefundDto>.Failure(new Error(code, message, type));
}
