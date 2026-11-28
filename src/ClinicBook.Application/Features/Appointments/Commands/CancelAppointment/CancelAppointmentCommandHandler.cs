using ClinicBook.Application.Common.Exceptions;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Application.Features.Payments;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Appointments.Commands.CancelAppointment;

/// <summary>
/// Cancels an appointment, releases its hold, and refunds according to the booking policy.
/// </summary>
public sealed class CancelAppointmentCommandHandler : IRequestHandler<CancelAppointmentCommand, Result<AppointmentDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<SlotHold> _holds;
    private readonly IRepository<Payment> _payments;
    private readonly IRepository<Refund> _refunds;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IPaymentGateway _paymentGateway;
    private readonly ISlotCacheInvalidator _cacheInvalidator;
    private readonly IOptions<SlotEngineOptions> _options;

    /// <summary>Initializes the handler.</summary>
    public CancelAppointmentCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Patient> patients,
        IRepository<SlotHold> holds,
        IRepository<Payment> payments,
        IRepository<Refund> refunds,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IPaymentGateway paymentGateway,
        ISlotCacheInvalidator cacheInvalidator,
        IOptions<SlotEngineOptions> options)
    {
        _appointments = appointments;
        _patients = patients;
        _holds = holds;
        _payments = payments;
        _refunds = refunds;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _paymentGateway = paymentGateway;
        _cacheInvalidator = cacheInvalidator;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<Result<AppointmentDto>> Handle(CancelAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Failure("Appointment.NotFound", "Appointment was not found.", ErrorType.NotFound);
        }

        var guardError = await CheckAccessAsync(appointment, cancellationToken).ConfigureAwait(false);
        if (guardError is not null)
        {
            return Result<AppointmentDto>.Failure(guardError);
        }

        if (appointment.Status is not (AppointmentStatus.Held or AppointmentStatus.PendingPayment or AppointmentStatus.Confirmed))
        {
            return Failure("Appointment.InvalidState", "The appointment can no longer be cancelled.", ErrorType.Conflict);
        }

        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var refundMinor = BookingPolicy.CalculateRefundMinor(appointment.PriceMinor, appointment.StartUtc, nowUtc, _options.Value);
        var payments = await _payments.ListAsync(new PaymentSpecifications.ByAppointment(appointment.Id), cancellationToken).ConfigureAwait(false);
        var paidPayment = payments.FirstOrDefault(p => p.Status is PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded);

        if (refundMinor > 0 && paidPayment is not null)
        {
            if (string.IsNullOrWhiteSpace(paidPayment.StripePaymentIntentId))
            {
                return Failure("Payment.RefundFailed", "The payment cannot be refunded yet.", ErrorType.Conflict);
            }

            var refundResult = await _paymentGateway.RefundAsync(new RefundRequest(
                paidPayment.StripePaymentIntentId,
                refundMinor,
                paidPayment.CurrencyCode,
                request.Reason,
                $"cancel:{appointment.Id}:{Guid.NewGuid():N}"), cancellationToken).ConfigureAwait(false);

            if (!refundResult.Succeeded)
            {
                return Failure("Payment.RefundFailed", refundResult.FailureReason ?? "The refund could not be processed.", ErrorType.Conflict);
            }

            var refund = Refund.Create(paidPayment.Id, refundMinor, paidPayment.CurrencyCode, request.Reason);
            refund.MarkSucceeded(refundResult.RefundId);
            paidPayment.RecordRefund(refundMinor);
            await _refunds.AddAsync(refund, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            appointment.Cancel(request.Reason, nowUtc);
            await ReleaseHoldAsync(appointment.Id, cancellationToken).ConfigureAwait(false);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure("Appointment.Conflict", "The appointment was modified by another request.", ErrorType.Conflict);
        }

        await _cacheInvalidator.InvalidateProviderAsync(
            appointment.ProviderId,
            serviceId: appointment.ServiceId,
            fromDate: DateOnly.FromDateTime(appointment.StartUtc),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<AppointmentDto>.Success(AppointmentMapper.ToDto(appointment));
    }

    private async Task<Error?> CheckAccessAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        var patients = await _patients.ListAsync(
            new AppointmentSpecifications.PatientByUser(_currentUser.UserId ?? Guid.Empty),
            cancellationToken).ConfigureAwait(false);
        return AppointmentAccessGuard.Check(appointment, patients.Count > 0 ? patients[0].Id : Guid.Empty, _currentUser);
    }

    private async Task ReleaseHoldAsync(Guid appointmentId, CancellationToken cancellationToken)
    {
        var holds = await _holds.ListAsync(new TrackedHoldByAppointment(appointmentId), cancellationToken).ConfigureAwait(false);
        foreach (var hold in holds.Where(h => h.Status == SlotHoldStatus.Active))
        {
            hold.Release();
        }
    }

    private static Result<AppointmentDto> Failure(string code, string message, ErrorType type)
        => Result<AppointmentDto>.Failure(new Error(code, message, type));

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private sealed class TrackedHoldByAppointment : Specification<SlotHold>
    {
        public TrackedHoldByAppointment(Guid appointmentId)
        {
            Criteria = h => h.AppointmentId == appointmentId && !h.IsDeleted;
            EnableTracking();
        }
    }
}
