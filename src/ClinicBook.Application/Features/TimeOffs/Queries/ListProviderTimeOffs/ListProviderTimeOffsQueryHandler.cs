using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.TimeOffs.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.TimeOffs.Queries.ListProviderTimeOffs;

public sealed class ListProviderTimeOffsQueryHandler : IRequestHandler<ListProviderTimeOffsQuery, Result<IReadOnlyList<TimeOffDto>>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<TimeOff> _timeOffs;
    public ListProviderTimeOffsQueryHandler(IRepository<Provider> providers, IRepository<TimeOff> timeOffs) { _providers = providers; _timeOffs = timeOffs; }

    public async Task<Result<IReadOnlyList<TimeOffDto>>> Handle(ListProviderTimeOffsQuery request, CancellationToken cancellationToken)
    {
        if (await _providers.GetByIdAsync(request.ProviderId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result<IReadOnlyList<TimeOffDto>>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }

        var items = await _timeOffs.ListAsync(new Spec(request.ProviderId), cancellationToken).ConfigureAwait(false);
        return Result<IReadOnlyList<TimeOffDto>>.Success(items.Select(t => new TimeOffDto(t.Id, t.ProviderId, t.StartUtc, t.EndUtc, t.Reason)).ToList());
    }

    private sealed class Spec : Specification<TimeOff>
    {
        public Spec(Guid providerId) { Criteria = t => t.ProviderId == providerId; ApplyOrderBy(t => t.StartUtc); }
    }
}
