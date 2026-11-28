using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;

/// <summary>
/// Cached, timezone-neutral availability query used by the public slots endpoint.
/// </summary>
/// <param name="ProviderId">Provider identifier.</param>
/// <param name="Date">Requested date in the clinic's local calendar.</param>
/// <param name="ServiceId">Service identifier used to determine slot duration.</param>
public sealed record GetProviderSlotsRawQuery(Guid ProviderId, DateOnly Date, Guid ServiceId)
    : IQuery<Result<ProviderSlotsData>>, ICacheableQuery
{
    /// <inheritdoc />
    public string CacheKey => SlotCacheKeys.Build(ProviderId, Date, ServiceId);

    /// <inheritdoc />
    public TimeSpan? CacheDuration => SlotCacheKeys.CacheDuration;
}
