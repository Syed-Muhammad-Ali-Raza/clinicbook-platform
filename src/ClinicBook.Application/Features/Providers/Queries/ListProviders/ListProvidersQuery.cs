using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Queries.ListProviders;

public sealed record ListProvidersQuery(int Page = 1, int PageSize = 20, string? Search = null, Guid? ClinicId = null, Guid? SpecialtyId = null)
    : IRequest<Result<PagedResult<ProviderDto>>>;
