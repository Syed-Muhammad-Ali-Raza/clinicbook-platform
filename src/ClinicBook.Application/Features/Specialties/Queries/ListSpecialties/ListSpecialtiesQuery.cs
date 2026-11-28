using ClinicBook.Application.Features.Specialties.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Specialties.Queries.ListSpecialties;

public sealed record ListSpecialtiesQuery : IRequest<Result<IReadOnlyList<SpecialtyDto>>>;
