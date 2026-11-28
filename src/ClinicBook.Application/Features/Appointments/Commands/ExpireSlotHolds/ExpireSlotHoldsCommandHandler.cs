using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.ExpireSlotHolds;

/// <summary>
/// Releases expired holds and expires their unpaid appointments.
/// </summary>
public sealed class ExpireSlotHoldsCommandHandler : IRequestHandler<ExpireSlotHoldsCommand, Result>
{
    private readonly IRepository<SlotHold> _holds;
    private readonly IRepository<Appointment> _appointments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    /// <summary>Initializes the handler.</summary>
    public ExpireSlotHoldsCommandHandler(
        IRepository<SlotHold> holds,
        IRepository<Appointment> appointments,
        IUnitOfWork unitOfWork,
        IClock clock,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _holds = holds;
        _appointments = appointments;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _cacheInvalidator = cacheInvalidator;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ExpireSlotHoldsCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = _clock.UtcNow.Kind == DateTimeKind.Utc
            ? _clock.UtcNow
            : DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc);
        var expiredHolds = await _holds.ListAsync(
            new AppointmentSpecifications.ExpiredHolds(nowUtc),
            cancellationToken).ConfigureAwait(false);

        foreach (var hold in expiredHolds)
        {
            hold.Expire();
            var appointment = await _appointments.GetByIdAsync(hold.AppointmentId, cancellationToken).ConfigureAwait(false);
            if (appointment is not null &&
                appointment.Status is AppointmentStatus.Held or AppointmentStatus.PendingPayment)
            {
                appointment.Expire(nowUtc);
            }

            if (appointment is not null)
            {
                await _cacheInvalidator.InvalidateProviderAsync(
                    hold.ProviderId,
                    serviceId: appointment.ServiceId,
                    fromDate: DateOnly.FromDateTime(hold.StartUtc),
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }
        }

        if (expiredHolds.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }
}
