using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Holidays.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Holidays.Commands.CreateHoliday;

public sealed record CreateHolidayCommand(Guid ClinicId, DateOnly Date, string Name) : IRequest<Result<HolidayDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
