using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Clinics.Commands.CreateClinic;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Commands.UpdateClinic;

/// <summary>Updates a clinic and records the administrative change.</summary>
public sealed class UpdateClinicCommandHandler : IRequestHandler<UpdateClinicCommand, Result<ClinicDto>>
{
    private readonly IRepository<Clinic> _clinics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public UpdateClinicCommandHandler(
        IRepository<Clinic> clinics,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IAuditService audit)
    {
        _clinics = clinics;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<ClinicDto>> Handle(
        UpdateClinicCommand request,
        CancellationToken cancellationToken)
    {
        var clinic = await _clinics.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (clinic is null)
        {
            return Result<ClinicDto>.Failure(Error.NotFound("Clinic.NotFound", "Clinic was not found."));
        }

        clinic.Name = request.Name.Trim();
        clinic.Address = request.Address?.Trim();
        clinic.Phone = request.Phone?.Trim();
        clinic.Email = request.Email?.Trim();
        clinic.TimeZone = request.TimeZone.Trim();
        clinic.IsActive = request.IsActive;

        _clinics.Update(clinic);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.ClinicUpdated",
            userId: _currentUser.UserId,
            entityType: "Clinic",
            entityId: clinic.Id.ToString(),
            details: "Clinic profile updated.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<ClinicDto>.Success(CreateClinicCommandHandler.ToDto(clinic));
    }
}
