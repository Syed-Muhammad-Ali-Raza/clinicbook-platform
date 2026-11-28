using ClinicBook.Application.Common.Exceptions;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Payments.Commands.CreateCheckout;

/// <summary>
/// Starts a Stripe Checkout session and moves the appointment to PendingPayment.
/// </summary>
public sealed class CreateCheckoutCommandHandler : IRequestHandler<CreateCheckoutCommand, Result<CheckoutDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Payment> _payments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPaymentGateway _gateway;
    private readonly IOptions<PaymentOptions> _options;

    /// <summary>Initializes the handler.</summary>
    public CreateCheckoutCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Patient> patients,
        IRepository<Payment> payments,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPaymentGateway gateway,
        IOptions<PaymentOptions> options)
    {
        _appointments = appointments;
        _patients = patients;
        _payments = payments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _gateway = gateway;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<Result<CheckoutDto>> Handle(CreateCheckoutCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Failure("Appointment.NotFound", "Appointment was not found.", ErrorType.NotFound);
        }

        var patients = await _patients.ListAsync(
            new AppointmentSpecifications.PatientByUser(_currentUser.UserId ?? Guid.Empty),
            cancellationToken).ConfigureAwait(false);
        var guardError = AppointmentAccessGuard.Check(
            appointment,
            patients.Count > 0 ? patients[0].Id : Guid.Empty,
            _currentUser);
        if (guardError is not null)
        {
            return Result<CheckoutDto>.Failure(guardError);
        }

        var existing = await _payments.ListAsync(
            new PaymentSpecifications.ByIdempotencyKey(request.IdempotencyKey),
            cancellationToken).ConfigureAwait(false);
        var duplicate = existing.FirstOrDefault(p => p.AppointmentId == appointment.Id);
        if (duplicate is not null)
        {
            return Result<CheckoutDto>.Success(new CheckoutDto(
                duplicate.Id,
                duplicate.CheckoutUrl ?? string.Empty,
                duplicate.Status.ToString()));
        }

        if (existing.Count > 0)
        {
            return Failure("Payment.IdempotencyConflict", "Idempotency key was already used for another payment.", ErrorType.Conflict);
        }

        if (appointment.Status != AppointmentStatus.Held)
        {
            return Failure("Appointment.InvalidState", "Checkout is only available for held appointments.", ErrorType.Conflict);
        }

        if (appointment.PriceMinor <= 0)
        {
            return Failure("Payment.NotRequired", "This appointment does not require payment.", ErrorType.Validation);
        }

        var session = await _gateway.CreateCheckoutSessionAsync(new CheckoutSessionRequest(
            appointment.Id,
            appointment.PriceMinor,
            appointment.CurrencyCode,
            $"Appointment {appointment.Id:N}",
            request.IdempotencyKey,
            _options.Value.SuccessUrl,
            _options.Value.CancelUrl), cancellationToken).ConfigureAwait(false);

        var payment = Payment.Create(
            appointment.Id,
            appointment.PriceMinor,
            appointment.CurrencyCode,
            request.IdempotencyKey);
        payment.AttachCheckoutSession(session.SessionId, session.Url);
        appointment.MarkPendingPayment();

        await _payments.AddAsync(payment, cancellationToken).ConfigureAwait(false);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure("Payment.Conflict", "A payment already exists for this appointment.", ErrorType.Conflict);
        }

        return Result<CheckoutDto>.Success(new CheckoutDto(payment.Id, session.Url, payment.Status.ToString()));
    }

    private static Result<CheckoutDto> Failure(string code, string message, ErrorType type)
        => Result<CheckoutDto>.Failure(new Error(code, message, type));
}
