using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.Services.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Services.Commands.CreateService;

public sealed class CreateServiceCommandHandler : IRequestHandler<CreateServiceCommand, Result<ServiceDto>>
{
    private readonly IRepository<Service> _services;
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<Provider> _providers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    public CreateServiceCommandHandler(
        IRepository<Service> services,
        IRepository<Clinic> clinics,
        IRepository<Provider> providers,
        IUnitOfWork unitOfWork,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _services = services;
        _clinics = clinics;
        _providers = providers;
        _unitOfWork = unitOfWork;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<Result<ServiceDto>> Handle(CreateServiceCommand request, CancellationToken cancellationToken)
    {
        if (await _clinics.GetByIdAsync(request.ClinicId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result<ServiceDto>.Failure(new Error("Clinic.NotFound", "Clinic was not found.", ErrorType.NotFound));
        }

        if (request.ProviderId.HasValue)
        {
            var provider = await _providers.GetByIdAsync(request.ProviderId.Value, cancellationToken).ConfigureAwait(false);
            if (provider is null)
            {
                return Result<ServiceDto>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
            }

            if (provider.ClinicId != request.ClinicId)
            {
                return Result<ServiceDto>.Failure(new Error("Service.InvalidProvider", "Provider does not belong to the specified clinic.", ErrorType.Validation));
            }
        }

        var service = new Service
        {
            ClinicId = request.ClinicId,
            ProviderId = request.ProviderId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            DurationMinutes = request.DurationMinutes,
            PriceMinor = request.PriceMinor,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            IsActive = request.IsActive
        };

        await _services.AddAsync(service, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (service.ProviderId.HasValue)
        {
            await _cacheInvalidator.InvalidateProviderAsync(service.ProviderId.Value, serviceId: service.Id, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _cacheInvalidator.InvalidateClinicAsync(service.ClinicId, serviceId: service.Id, cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        return Result<ServiceDto>.Success(ToDto(service));
    }

    internal static ServiceDto ToDto(Service s) => new(s.Id, s.ClinicId, s.ProviderId, s.Name, s.Description, s.DurationMinutes, s.PriceMinor, s.CurrencyCode, s.IsActive);
}
