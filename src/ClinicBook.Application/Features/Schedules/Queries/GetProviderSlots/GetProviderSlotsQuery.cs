using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSlots;

/// <summary>
/// Public availability query with display-time-zone conversion.
/// </summary>
/// <param name="ProviderId">Provider identifier.</param>
/// <param name="Date">Requested date in the clinic's local calendar.</param>
/// <param name="ServiceId">Service identifier.</param>
/// <param name="TimeZoneId">Optional IANA/Windows time zone for display.</param>
public sealed record GetProviderSlotsQuery(Guid ProviderId, DateOnly Date, Guid ServiceId, string? TimeZoneId)
    : IQuery<Result<ProviderSlotsDto>>;
