using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Specialties.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Specialties.Commands.CreateSpecialty;

public sealed class CreateSpecialtyCommandHandler : IRequestHandler<CreateSpecialtyCommand, Result<SpecialtyDto>>
{
    private readonly IRepository<Specialty> _specialties;
    private readonly IUnitOfWork _unitOfWork;

    public CreateSpecialtyCommandHandler(IRepository<Specialty> specialties, IUnitOfWork unitOfWork)
    {
        _specialties = specialties;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<SpecialtyDto>> Handle(CreateSpecialtyCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var existing = await _specialties.ListAsync(new ByNameSpec(name), cancellationToken).ConfigureAwait(false);
        if (existing.Count > 0)
        {
            return Result<SpecialtyDto>.Failure(new Error("Specialty.Conflict", "A specialty with this name already exists.", ErrorType.Conflict));
        }

        var specialty = new Specialty { Name = name, Description = request.Description?.Trim() };
        await _specialties.AddAsync(specialty, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result<SpecialtyDto>.Success(new SpecialtyDto(specialty.Id, specialty.Name, specialty.Description));
    }

    private sealed class ByNameSpec : Specification<Specialty>
    {
        public ByNameSpec(string name)
        {
            var normalized = name.ToUpperInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // EF Core expression tree translation.
            Criteria = s => s.Name.ToUpper() == normalized;
#pragma warning restore CA1304, CA1311, CA1862
        }
    }
}
