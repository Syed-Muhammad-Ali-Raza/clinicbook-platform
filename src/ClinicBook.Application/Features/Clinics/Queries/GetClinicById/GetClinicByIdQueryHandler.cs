using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Queries.GetClinicById;

public sealed class GetClinicByIdQueryHandler : IRequestHandler<GetClinicByIdQuery, Result<ClinicDto>>
{
    private readonly IRepository<Clinic> _clinics;

    public GetClinicByIdQueryHandler(IRepository<Clinic> clinics) => _clinics = clinics;

    public async Task<Result<ClinicDto>> Handle(GetClinicByIdQuery request, CancellationToken cancellationToken)
    {
        var clinic = await _clinics.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (clinic is null)
        {
            return Result<ClinicDto>.Failure(new Error("Clinic.NotFound", "Clinic was not found.", ErrorType.NotFound));
        }

        return Result<ClinicDto>.Success(new ClinicDto(clinic.Id, clinic.Name, clinic.Address, clinic.Phone, clinic.Email, clinic.TimeZone, clinic.IsActive));
    }
}
