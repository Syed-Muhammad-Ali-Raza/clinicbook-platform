using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Commands.DeleteClinic;

/// <summary>Soft-deletes a clinic and records the administrative change.</summary>
public sealed class DeleteClinicCommandHandler : IRequestHandler<DeleteClinicCommand, Result>
{
    private readonly IRepository<Clinic> _clinics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public DeleteClinicCommandHandler(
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
    public async Task<Result> Handle(DeleteClinicCommand request, CancellationToken cancellationToken)
    {
        var clinic = await _clinics.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (clinic is null)
        {
            return Result.Failure(Error.NotFound("Clinic.NotFound", "Clinic was not found."));
        }

        _clinics.Remove(clinic);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.ClinicDeleted",
            userId: _currentUser.UserId,
            entityType: "Clinic",
            entityId: clinic.Id.ToString(),
            details: "Clinic soft-deleted.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}
