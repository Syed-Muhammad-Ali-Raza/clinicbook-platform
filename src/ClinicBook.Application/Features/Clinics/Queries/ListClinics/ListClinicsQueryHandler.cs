using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Queries.ListClinics;

public sealed class ListClinicsQueryHandler : IRequestHandler<ListClinicsQuery, Result<PagedResult<ClinicDto>>>
{
    private readonly IRepository<Clinic> _clinics;

    public ListClinicsQueryHandler(IRepository<Clinic> clinics) => _clinics = clinics;

    public async Task<Result<PagedResult<ClinicDto>>> Handle(ListClinicsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var spec = new ClinicsSpec(request.Search, page, pageSize);
        var countSpec = new ClinicsSpec(request.Search, page, pageSize, applyPaging: false);
        var items = await _clinics.ListAsync(spec, cancellationToken).ConfigureAwait(false);
        var total = await _clinics.CountAsync(countSpec, cancellationToken).ConfigureAwait(false);
        var dtos = items.Select(c => new ClinicDto(c.Id, c.Name, c.Address, c.Phone, c.Email, c.TimeZone, c.IsActive)).ToList();
        return Result<PagedResult<ClinicDto>>.Success(new PagedResult<ClinicDto>(dtos, total, page, pageSize));
    }

    private sealed class ClinicsSpec : Specification<Clinic>
    {
        public ClinicsSpec(string? search, int page, int pageSize, bool applyPaging = true)
        {
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToUpperInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper/Contains in expression trees; StringComparison overload is not translatable.
                Criteria = c => c.Name.ToUpper().Contains(s);
#pragma warning restore CA1304, CA1311, CA1862
            }

            ApplyOrderBy(c => c.Name);
            if (applyPaging)
            {
                ApplyPaging((page - 1) * pageSize, pageSize);
            }
        }
    }
}
