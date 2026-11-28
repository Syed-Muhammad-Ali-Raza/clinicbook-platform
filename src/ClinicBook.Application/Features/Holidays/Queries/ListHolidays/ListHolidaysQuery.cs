using ClinicBook.Application.Features.Holidays.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Holidays.Queries.ListHolidays;

public sealed record ListHolidaysQuery(Guid ClinicId) : IRequest<Result<IReadOnlyList<HolidayDto>>>;
