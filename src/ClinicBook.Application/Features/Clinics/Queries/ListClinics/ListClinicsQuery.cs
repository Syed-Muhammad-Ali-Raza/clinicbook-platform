using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Queries.ListClinics;

public sealed record ListClinicsQuery(int Page = 1, int PageSize = 20, string? Search = null) : IRequest<Result<PagedResult<ClinicDto>>>;
