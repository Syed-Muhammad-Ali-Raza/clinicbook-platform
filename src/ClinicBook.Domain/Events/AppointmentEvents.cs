using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Events;

/// <summary>Raised when an appointment slot is held.</summary>
public sealed record AppointmentHeldEvent(Guid AppointmentId, Guid ProviderId, DateTime StartUtc, DateTime OccurredOnUtc) : IDomainEvent;

/// <summary>Raised when an appointment is confirmed.</summary>
public sealed record AppointmentConfirmedEvent(Guid AppointmentId, Guid PatientId, DateTime StartUtc, DateTime OccurredOnUtc) : IDomainEvent;

/// <summary>Raised when an appointment is cancelled.</summary>
public sealed record AppointmentCancelledEvent(Guid AppointmentId, string Reason, DateTime OccurredOnUtc) : IDomainEvent;

/// <summary>Raised when an appointment hold expires.</summary>
public sealed record AppointmentExpiredEvent(Guid AppointmentId, Guid ProviderId, DateTime OccurredOnUtc) : IDomainEvent;

/// <summary>Raised when an appointment is rescheduled.</summary>
public sealed record AppointmentRescheduledEvent(Guid OldAppointmentId, Guid NewAppointmentId, DateTime OccurredOnUtc) : IDomainEvent;
