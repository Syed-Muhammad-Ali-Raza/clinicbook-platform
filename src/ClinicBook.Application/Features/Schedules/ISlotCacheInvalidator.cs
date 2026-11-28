namespace ClinicBook.Application.Features.Schedules;

/// <summary>
/// Invalidates cached availability after a change that affects slots.
/// </summary>
public interface ISlotCacheInvalidator
{
    /// <summary>Invalidates a provider's availability, optionally for one service and start date.</summary>
    Task InvalidateProviderAsync(
        Guid providerId,
        Guid? serviceId = null,
        DateOnly? fromDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>Invalidates every provider's availability in a clinic.</summary>
    Task InvalidateClinicAsync(
        Guid clinicId,
        Guid? serviceId = null,
        DateOnly? fromDate = null,
        CancellationToken cancellationToken = default);
}
