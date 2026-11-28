using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Domain.Entities;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Schedules;

/// <summary>
/// Removes cached availability after schedule, holiday, service, booking, or cancellation changes.
/// </summary>
public sealed class SlotCacheInvalidator : ISlotCacheInvalidator
{
    private readonly ICacheService _cacheService;
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Service> _services;
    private readonly IClock _clock;
    private readonly IOptions<SlotEngineOptions> _options;

    public SlotCacheInvalidator(
        ICacheService cacheService,
        IRepository<Provider> providers,
        IRepository<Service> services,
        IClock clock,
        IOptions<SlotEngineOptions> options)
    {
        _cacheService = cacheService;
        _providers = providers;
        _services = services;
        _clock = clock;
        _options = options;
    }

    /// <summary>Invalidates availability for a provider, optionally limited to one service and start date.</summary>
    public async Task InvalidateProviderAsync(
        Guid providerId,
        Guid? serviceId = null,
        DateOnly? fromDate = null,
        CancellationToken cancellationToken = default)
    {
        var provider = await _providers.GetByIdAsync(providerId, cancellationToken).ConfigureAwait(false);
        if (provider is null)
        {
            return;
        }

        var serviceIds = await ResolveServiceIdsAsync(provider.ClinicId, providerId, serviceId, cancellationToken).ConfigureAwait(false);
        await RemoveKeysAsync(providerId, serviceIds, fromDate, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Invalidates availability for every provider in a clinic.</summary>
    public async Task InvalidateClinicAsync(
        Guid clinicId,
        Guid? serviceId = null,
        DateOnly? fromDate = null,
        CancellationToken cancellationToken = default)
    {
        var providers = await _providers.ListAsync(new ProvidersByClinicSpec(clinicId), cancellationToken).ConfigureAwait(false);
        var serviceIds = await ResolveServiceIdsAsync(clinicId, null, serviceId, cancellationToken).ConfigureAwait(false);

        foreach (var provider in providers)
        {
            var ids = serviceIds.Count > 0
                ? serviceIds
                : await ResolveServiceIdsAsync(clinicId, provider.Id, null, cancellationToken).ConfigureAwait(false);
            await RemoveKeysAsync(provider.Id, ids, fromDate, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<IReadOnlyList<Guid>> ResolveServiceIdsAsync(
        Guid clinicId,
        Guid? providerId,
        Guid? serviceId,
        CancellationToken cancellationToken)
    {
        if (serviceId.HasValue)
        {
            return [serviceId.Value];
        }

        var services = await _services.ListAsync(new ServicesSpec(clinicId, providerId), cancellationToken).ConfigureAwait(false);
        return services.Select(s => s.Id).ToList();
    }

    private async Task RemoveKeysAsync(Guid providerId, IReadOnlyList<Guid> serviceIds, DateOnly? fromDate, CancellationToken cancellationToken)
    {
        if (serviceIds.Count == 0)
        {
            return;
        }

        var start = fromDate ?? DateOnly.FromDateTime(_clock.UtcNow.AddDays(-1));
        var days = _options.Value.MaximumAdvanceDays + 1;
        var keys = SlotCacheKeys.BuildRange(providerId, start, days, serviceIds).Distinct();
        foreach (var key in keys)
        {
            await _cacheService.RemoveAsync(key, cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed class ProvidersByClinicSpec : Specification<Provider>
    {
        public ProvidersByClinicSpec(Guid clinicId) => Criteria = p => p.ClinicId == clinicId;
    }

    private sealed class ServicesSpec : Specification<Service>
    {
        public ServicesSpec(Guid clinicId, Guid? providerId)
            => Criteria = s => s.ClinicId == clinicId && (!providerId.HasValue || !s.ProviderId.HasValue || s.ProviderId == providerId.Value);
    }
}
