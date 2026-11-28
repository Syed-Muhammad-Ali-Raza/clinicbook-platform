using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Providers.Commands.CreateProvider;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Queries.GetProviderById;

public sealed class GetProviderByIdQueryHandler : IRequestHandler<GetProviderByIdQuery, Result<ProviderDto>>
{
    private readonly IRepository<Provider> _providers;
    public GetProviderByIdQueryHandler(IRepository<Provider> providers) => _providers = providers;

    public async Task<Result<ProviderDto>> Handle(GetProviderByIdQuery request, CancellationToken cancellationToken)
    {
        var providers = await _providers.ListAsync(new Spec(request.Id), cancellationToken).ConfigureAwait(false);
        if (providers.Count == 0)
        {
            return Result<ProviderDto>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }
        return Result<ProviderDto>.Success(CreateProviderCommandHandler.Map(providers[0]));
    }

    private sealed class Spec : Specification<Provider>
    {
        public Spec(Guid id)
        {
            Criteria = p => p.Id == id;
            AddInclude(p => p.ProviderSpecialties);
            AddInclude("ProviderSpecialties.Specialty");
            AddInclude(p => p.Services);
        }
    }
}
