using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Appointments.Commands.MarkNoShows;

/// <summary>
/// Marks confirmed appointments as no-shows after the configured grace period.
/// </summary>
public sealed class MarkNoShowsCommandHandler : IRequestHandler<MarkNoShowsCommand, Result>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ReminderOptions _options;

    /// <summary>Initializes the handler.</summary>
    public MarkNoShowsCommandHandler(
        IRepository<Appointment> appointments,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<ReminderOptions> options)
    {
        _appointments = appointments;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(MarkNoShowsCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var cutoffUtc = nowUtc.AddMinutes(-Math.Max(0, _options.NoShowGraceMinutes));
        var appointments = await _appointments.ListAsync(
            new OverdueConfirmedAppointments(cutoffUtc),
            cancellationToken).ConfigureAwait(false);

        foreach (var appointment in appointments)
        {
            appointment.MarkNoShow();
        }

        if (appointments.Count > 0)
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

    private sealed class OverdueConfirmedAppointments : Specification<Appointment>
    {
        public OverdueConfirmedAppointments(DateTime cutoffUtc)
        {
            Criteria = a => a.Status == AppointmentStatus.Confirmed &&
                            a.EndUtc < cutoffUtc &&
                            !a.IsDeleted;
            EnableTracking();
        }
    }
}
