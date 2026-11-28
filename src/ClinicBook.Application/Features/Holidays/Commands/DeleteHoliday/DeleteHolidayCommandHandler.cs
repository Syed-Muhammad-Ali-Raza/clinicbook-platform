using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Holidays.Commands.DeleteHoliday;

public sealed class DeleteHolidayCommandHandler : IRequestHandler<DeleteHolidayCommand, Result>
{
    private readonly IRepository<Holiday> _holidays;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    public DeleteHolidayCommandHandler(
        IRepository<Holiday> holidays,
        IUnitOfWork unitOfWork,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _holidays = holidays; _unitOfWork = unitOfWork; _cacheInvalidator = cacheInvalidator;
    }

    public async Task<Result> Handle(DeleteHolidayCommand request, CancellationToken cancellationToken)
    {
        var holiday = await _holidays.GetByIdAsync(request.HolidayId, cancellationToken).ConfigureAwait(false);
        if (holiday is null || holiday.ClinicId != request.ClinicId)
        {
            return Result.Failure(new Error("Holiday.NotFound", "Holiday was not found.", ErrorType.NotFound));
        }

        _holidays.Remove(holiday);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheInvalidator.InvalidateClinicAsync(request.ClinicId, fromDate: holiday.Date.AddDays(-1), cancellationToken: cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
