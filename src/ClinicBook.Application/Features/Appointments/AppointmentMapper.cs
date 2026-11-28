using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Application.Features.Appointments;

/// <summary>Maps appointment aggregates to API DTOs without reflection.</summary>
public static class AppointmentMapper
{
    /// <summary>Maps an appointment to its public representation.</summary>
    public static AppointmentDto ToDto(Appointment appointment)
        => new(
            appointment.Id,
            appointment.ClinicId,
            appointment.ProviderId,
            appointment.ServiceId,
            appointment.PatientId,
            appointment.StartUtc,
            appointment.EndUtc,
            appointment.Status.ToString(),
            appointment.PriceMinor,
            appointment.CurrencyCode,
            appointment.ConfirmedAtUtc,
            appointment.CancellationReason,
            appointment.RescheduleCount);

    /// <summary>Indicates whether an appointment still protects its slot.</summary>
    public static bool IsSlotBlocking(Appointment appointment)
        => appointment.Status is AppointmentStatus.Held or AppointmentStatus.PendingPayment or AppointmentStatus.Confirmed;
}
