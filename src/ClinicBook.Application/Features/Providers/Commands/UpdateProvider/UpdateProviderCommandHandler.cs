using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Providers.Commands.CreateProvider;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Commands.UpdateProvider;

public sealed class UpdateProviderCommandHandler : IRequestHandler<UpdateProviderCommand, Result<ProviderDto>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Specialty> _specialties;
    private readonly IRepository<ProviderSpecialty> _providerSpecialties;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProviderCommandHandler(IRepository<Provider> providers, IRepository<Specialty> specialties, IRepository<ProviderSpecialty> providerSpecialties, IUnitOfWork unitOfWork)
    {
        _providers = providers;
        _specialties = specialties;
        _providerSpecialties = providerSpecialties;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProviderDto>> Handle(UpdateProviderCommand request, CancellationToken cancellationToken)
    {
        var providers = await _providers.ListAsync(new ProviderByIdSpec(request.Id), cancellationToken).ConfigureAwait(false);
        if (providers.Count == 0)
        {
            return Result<ProviderDto>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }
        var provider = providers[0];

        provider.DisplayName = request.DisplayName.Trim();
        provider.Bio = request.Bio?.Trim();
        provider.IsActive = request.IsActive;
        provider.AcceptsNewPatients = request.AcceptsNewPatients;

        if (request.SpecialtyIds is not null)
        {
            var desired = request.SpecialtyIds.Distinct().ToHashSet();
            foreach (var existing in provider.ProviderSpecialties.Where(ps => !desired.Contains(ps.SpecialtyId)).ToList())
            {
                _providerSpecialties.Remove(existing);
            }

            foreach (var sid in desired)
            {
                if (provider.ProviderSpecialties.Any(ps => ps.SpecialtyId == sid))
                {
                    continue;
                }

                var specialty = await _specialties.GetByIdAsync(sid, cancellationToken).ConfigureAwait(false);
                if (specialty is null)
                {
                    return Result<ProviderDto>.Failure(new Error("Specialty.NotFound", $"Specialty '{sid}' was not found.", ErrorType.NotFound));
                }
                await _providerSpecialties.AddAsync(new ProviderSpecialty { ProviderId = provider.Id, SpecialtyId = sid }, cancellationToken).ConfigureAwait(false);
            }
        }

        _providers.Update(provider);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var refreshed = await _providers.ListAsync(new ProviderByIdSpec(request.Id), cancellationToken).ConfigureAwait(false);
        return Result<ProviderDto>.Success(CreateProviderCommandHandler.Map(refreshed[0]));
    }

    private sealed class ProviderByIdSpec : Specification<Provider>
    {
        public ProviderByIdSpec(Guid id)
        {
            Criteria = p => p.Id == id;
            AddInclude(p => p.ProviderSpecialties);
            AddInclude("ProviderSpecialties.Specialty");
            AddInclude(p => p.Services);
        }
    }
}
