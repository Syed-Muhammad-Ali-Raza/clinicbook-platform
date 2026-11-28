using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Queries.GetClinicById;

public sealed record GetClinicByIdQuery(Guid Id) : IRequest<Result<ClinicDto>>;
