using ClinicBook.Application.Features.TimeOffs.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.TimeOffs.Queries.ListProviderTimeOffs;

public sealed record ListProviderTimeOffsQuery(Guid ProviderId) : IRequest<Result<IReadOnlyList<TimeOffDto>>>;
