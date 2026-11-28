using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Commands.CreateClinic;

public sealed class CreateClinicCommandHandler : IRequestHandler<CreateClinicCommand, Result<ClinicDto>>
{
    private readonly IRepository<Clinic> _clinics;
    private readonly IUnitOfWork _unitOfWork;

    public CreateClinicCommandHandler(IRepository<Clinic> clinics, IUnitOfWork unitOfWork)
    {
        _clinics = clinics;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ClinicDto>> Handle(CreateClinicCommand request, CancellationToken cancellationToken)
    {
        var clinic = new Clinic
        {
            Name = request.Name.Trim(),
            Address = request.Address?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            TimeZone = request.TimeZone.Trim(),
            IsActive = request.IsActive
        };

        await _clinics.AddAsync(clinic, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ClinicDto>.Success(ToDto(clinic));
    }

    internal static ClinicDto ToDto(Clinic c) => new(c.Id, c.Name, c.Address, c.Phone, c.Email, c.TimeZone, c.IsActive);
}
