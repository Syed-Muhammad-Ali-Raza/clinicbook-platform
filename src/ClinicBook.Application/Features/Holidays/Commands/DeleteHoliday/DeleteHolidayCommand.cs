using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Holidays.Commands.DeleteHoliday;

public sealed record DeleteHolidayCommand(Guid ClinicId, Guid HolidayId) : IRequest<Result>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
