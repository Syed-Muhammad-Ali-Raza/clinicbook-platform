using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Specialties.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Specialties.Queries.ListSpecialties;

public sealed class ListSpecialtiesQueryHandler : IRequestHandler<ListSpecialtiesQuery, Result<IReadOnlyList<SpecialtyDto>>>
{
    private readonly IRepository<Specialty> _specialties;
    public ListSpecialtiesQueryHandler(IRepository<Specialty> specialties) => _specialties = specialties;

    public async Task<Result<IReadOnlyList<SpecialtyDto>>> Handle(ListSpecialtiesQuery request, CancellationToken cancellationToken)
    {
        var items = await _specialties.ListAsync(new AllSpec(), cancellationToken).ConfigureAwait(false);
        return Result<IReadOnlyList<SpecialtyDto>>.Success(items.Select(s => new SpecialtyDto(s.Id, s.Name, s.Description)).ToList());
    }

    private sealed class AllSpec : Specification<Specialty>
    {
        public AllSpec() => ApplyOrderBy(s => s.Name);
    }
}
