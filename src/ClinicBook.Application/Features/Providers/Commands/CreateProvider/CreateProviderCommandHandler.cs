using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Commands.CreateProvider;

public sealed class CreateProviderCommandHandler : IRequestHandler<CreateProviderCommand, Result<ProviderDto>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<Specialty> _specialties;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProviderCommandHandler(IRepository<Provider> providers, IRepository<Clinic> clinics, IRepository<Specialty> specialties, IUnitOfWork unitOfWork)
    {
        _providers = providers;
        _clinics = clinics;
        _specialties = specialties;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProviderDto>> Handle(CreateProviderCommand request, CancellationToken cancellationToken)
    {
        var clinic = await _clinics.GetByIdAsync(request.ClinicId, cancellationToken).ConfigureAwait(false);
        if (clinic is null)
        {
            return Result<ProviderDto>.Failure(new Error("Clinic.NotFound", "Clinic was not found.", ErrorType.NotFound));
        }

        var specialtyIds = request.SpecialtyIds?.Distinct().ToList() ?? [];
        var specialtyEntities = new List<Specialty>();
        foreach (var sid in specialtyIds)
        {
            var s = await _specialties.GetByIdAsync(sid, cancellationToken).ConfigureAwait(false);
            if (s is null)
            {
                return Result<ProviderDto>.Failure(new Error("Specialty.NotFound", $"Specialty '{sid}' was not found.", ErrorType.NotFound));
            }
            specialtyEntities.Add(s);
        }

        var provider = new Provider
        {
            ClinicId = request.ClinicId,
            UserId = request.UserId,
            DisplayName = request.DisplayName.Trim(),
            Bio = request.Bio?.Trim(),
            IsActive = request.IsActive,
            AcceptsNewPatients = request.AcceptsNewPatients
        };

        foreach (var s in specialtyEntities)
        {
            provider.ProviderSpecialties.Add(new ProviderSpecialty { ProviderId = provider.Id, SpecialtyId = s.Id, Specialty = s });
        }

        await _providers.AddAsync(provider, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ProviderDto>.Success(Map(provider));
    }

    internal static ProviderDto Map(Provider p) => new(
        p.Id, p.ClinicId, p.UserId, p.DisplayName, p.Bio, p.IsActive, p.AcceptsNewPatients,
        p.ProviderSpecialties.Where(ps => ps.Specialty is not null).Select(ps => new ProviderSpecialtyDto(ps.SpecialtyId, ps.Specialty!.Name)).ToList(),
        p.Services.Select(s => new ProviderServiceDto(s.Id, s.Name, s.DurationMinutes, s.PriceMinor, s.CurrencyCode, s.IsActive)).ToList());
}
