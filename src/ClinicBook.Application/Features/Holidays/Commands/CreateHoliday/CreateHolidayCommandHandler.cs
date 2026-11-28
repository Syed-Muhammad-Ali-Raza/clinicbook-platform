using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Holidays.DTOs;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Holidays.Commands.CreateHoliday;

public sealed class CreateHolidayCommandHandler : IRequestHandler<CreateHolidayCommand, Result<HolidayDto>>
{
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<Holiday> _holidays;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    public CreateHolidayCommandHandler(
        IRepository<Clinic> clinics,
        IRepository<Holiday> holidays,
        IUnitOfWork unitOfWork,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _clinics = clinics; _holidays = holidays; _unitOfWork = unitOfWork; _cacheInvalidator = cacheInvalidator;
    }

    public async Task<Result<HolidayDto>> Handle(CreateHolidayCommand request, CancellationToken cancellationToken)
    {
        if (await _clinics.GetByIdAsync(request.ClinicId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result<HolidayDto>.Failure(new Error("Clinic.NotFound", "Clinic was not found.", ErrorType.NotFound));
        }

        var existing = await _holidays.ListAsync(new ByDateSpec(request.ClinicId, request.Date), cancellationToken).ConfigureAwait(false);
        if (existing.Count > 0)
        {
            return Result<HolidayDto>.Failure(new Error("Holiday.Conflict", "A holiday already exists for this clinic and date.", ErrorType.Conflict));
        }

        var holiday = new Holiday { ClinicId = request.ClinicId, Date = request.Date, Name = request.Name.Trim() };
        await _holidays.AddAsync(holiday, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheInvalidator.InvalidateClinicAsync(request.ClinicId, fromDate: request.Date.AddDays(-1), cancellationToken: cancellationToken).ConfigureAwait(false);
        return Result<HolidayDto>.Success(new HolidayDto(holiday.Id, holiday.ClinicId, holiday.Date, holiday.Name));
    }

    private sealed class ByDateSpec : Specification<Holiday>
    {
        public ByDateSpec(Guid clinicId, DateOnly date) => Criteria = h => h.ClinicId == clinicId && h.Date == date;
    }
}
