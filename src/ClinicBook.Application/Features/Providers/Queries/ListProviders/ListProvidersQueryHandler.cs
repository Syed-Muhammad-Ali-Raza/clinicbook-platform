using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Providers.Commands.CreateProvider;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Queries.ListProviders;

public sealed class ListProvidersQueryHandler : IRequestHandler<ListProvidersQuery, Result<PagedResult<ProviderDto>>>
{
    private readonly IRepository<Provider> _providers;
    public ListProvidersQueryHandler(IRepository<Provider> providers) => _providers = providers;

    public async Task<Result<PagedResult<ProviderDto>>> Handle(ListProvidersQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var spec = new Spec(request, page, pageSize, true);
        var countSpec = new Spec(request, page, pageSize, false);
        var items = await _providers.ListAsync(spec, cancellationToken).ConfigureAwait(false);
        var total = await _providers.CountAsync(countSpec, cancellationToken).ConfigureAwait(false);
        return Result<PagedResult<ProviderDto>>.Success(new PagedResult<ProviderDto>(items.Select(CreateProviderCommandHandler.Map).ToList(), total, page, pageSize));
    }

    private sealed class Spec : Specification<Provider>
    {
        public Spec(ListProvidersQuery q, int page, int pageSize, bool paging)
        {
            var search = q.Search?.Trim().ToUpperInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // EF Core translates ToUpper/Contains in expression trees.
            Criteria = p =>
                (search == null || p.DisplayName.ToUpper().Contains(search)) &&
                (!q.ClinicId.HasValue || p.ClinicId == q.ClinicId.Value) &&
                (!q.SpecialtyId.HasValue || p.ProviderSpecialties.Any(ps => ps.SpecialtyId == q.SpecialtyId.Value));
#pragma warning restore CA1304, CA1311, CA1862
            AddInclude(p => p.ProviderSpecialties);
            AddInclude("ProviderSpecialties.Specialty");
            AddInclude(p => p.Services);
            ApplyOrderBy(p => p.DisplayName);
            if (paging)
            {
                ApplyPaging((page - 1) * pageSize, pageSize);
            }
        }
    }
}
