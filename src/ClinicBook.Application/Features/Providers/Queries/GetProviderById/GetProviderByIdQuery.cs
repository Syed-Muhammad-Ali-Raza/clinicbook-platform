using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Queries.GetProviderById;

public sealed record GetProviderByIdQuery(Guid Id) : IRequest<Result<ProviderDto>>;
