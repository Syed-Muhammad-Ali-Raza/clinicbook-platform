using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSchedule;

public sealed record GetProviderScheduleQuery(Guid ProviderId) : IRequest<Result<ProviderScheduleDto>>;
