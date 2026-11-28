namespace ClinicBook.Application.Features.Appointments.DTOs;

/// <summary>Appointment data returned by the API.</summary>
public sealed record AppointmentDto(
    Guid Id,
    Guid ClinicId,
    Guid ProviderId,
    Guid ServiceId,
    Guid PatientId,
    DateTime StartUtc,
    DateTime EndUtc,
    string Status,
    long PriceMinor,
    string CurrencyCode,
    DateTime? ConfirmedAtUtc,
    string? CancellationReason,
    int RescheduleCount);

/// <summary>Request to hold a slot.</summary>
public sealed record HoldSlotRequest(Guid ProviderId, Guid ServiceId, DateTime StartUtc);

/// <summary>Request to cancel an appointment.</summary>
public sealed record CancelAppointmentRequest(string Reason);

/// <summary>Request to reschedule an appointment.</summary>
public sealed record RescheduleAppointmentRequest(DateTime StartUtc);
