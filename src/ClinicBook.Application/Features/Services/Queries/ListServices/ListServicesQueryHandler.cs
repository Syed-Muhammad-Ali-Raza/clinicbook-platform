using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Services.Commands.CreateService;
using ClinicBook.Application.Features.Services.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Services.Queries.ListServices;

public sealed class ListServicesQueryHandler : IRequestHandler<ListServicesQuery, Result<PagedResult<ServiceDto>>>
{
    private readonly IRepository<Service> _services;
    public ListServicesQueryHandler(IRepository<Service> services) => _services = services;

    public async Task<Result<PagedResult<ServiceDto>>> Handle(ListServicesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var spec = new Spec(request, page, pageSize, true);
        var countSpec = new Spec(request, page, pageSize, false);
        var items = await _services.ListAsync(spec, cancellationToken).ConfigureAwait(false);
        var total = await _services.CountAsync(countSpec, cancellationToken).ConfigureAwait(false);
        return Result<PagedResult<ServiceDto>>.Success(new PagedResult<ServiceDto>(items.Select(CreateServiceCommandHandler.ToDto).ToList(), total, page, pageSize));
    }

    private sealed class Spec : Specification<Service>
    {
        public Spec(ListServicesQuery q, int page, int pageSize, bool paging)
        {
            Criteria = s => (!q.ClinicId.HasValue || s.ClinicId == q.ClinicId.Value)
                && (!q.ProviderId.HasValue || s.ProviderId == q.ProviderId.Value)
                && (!q.IsActive.HasValue || s.IsActive == q.IsActive.Value);
            ApplyOrderBy(s => s.Name);
            if (paging)
            {
                ApplyPaging((page - 1) * pageSize, pageSize);
            }
        }
    }
}
