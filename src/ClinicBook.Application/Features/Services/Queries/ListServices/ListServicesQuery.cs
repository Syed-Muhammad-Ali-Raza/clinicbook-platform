using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Services.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Services.Queries.ListServices;

public sealed record ListServicesQuery(int Page = 1, int PageSize = 20, Guid? ClinicId = null, Guid? ProviderId = null, bool? IsActive = null)
    : IRequest<Result<PagedResult<ServiceDto>>>;
