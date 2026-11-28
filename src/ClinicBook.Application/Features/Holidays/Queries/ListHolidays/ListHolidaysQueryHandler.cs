using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Holidays.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Holidays.Queries.ListHolidays;

public sealed class ListHolidaysQueryHandler : IRequestHandler<ListHolidaysQuery, Result<IReadOnlyList<HolidayDto>>>
{
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<Holiday> _holidays;
    public ListHolidaysQueryHandler(IRepository<Clinic> clinics, IRepository<Holiday> holidays) { _clinics = clinics; _holidays = holidays; }

    public async Task<Result<IReadOnlyList<HolidayDto>>> Handle(ListHolidaysQuery request, CancellationToken cancellationToken)
    {
        if (await _clinics.GetByIdAsync(request.ClinicId, cancellationToken).ConfigureAwait(false) is null)
        {
            return Result<IReadOnlyList<HolidayDto>>.Failure(new Error("Clinic.NotFound", "Clinic was not found.", ErrorType.NotFound));
        }

        var items = await _holidays.ListAsync(new Spec(request.ClinicId), cancellationToken).ConfigureAwait(false);
        return Result<IReadOnlyList<HolidayDto>>.Success(items.Select(h => new HolidayDto(h.Id, h.ClinicId, h.Date, h.Name)).ToList());
    }

    private sealed class Spec : Specification<Holiday>
    {
        public Spec(Guid clinicId) { Criteria = h => h.ClinicId == clinicId; ApplyOrderBy(h => h.Date); }
    }
}
