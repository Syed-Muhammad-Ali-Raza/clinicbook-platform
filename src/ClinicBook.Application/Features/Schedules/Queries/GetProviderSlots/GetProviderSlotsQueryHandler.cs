using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Services;
using MediatR;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSlots;

/// <summary>
/// Converts cached UTC availability into the caller's preferred display time zone.
/// </summary>
public sealed class GetProviderSlotsQueryHandler : IRequestHandler<GetProviderSlotsQuery, Result<ProviderSlotsDto>>
{
    private readonly IMediator _mediator;

    public GetProviderSlotsQueryHandler(IMediator mediator) => _mediator = mediator;

    public async Task<Result<ProviderSlotsDto>> Handle(GetProviderSlotsQuery request, CancellationToken cancellationToken)
    {
        var rawResult = await _mediator.Send(
            new GetProviderSlotsRawQuery(request.ProviderId, request.Date, request.ServiceId),
            cancellationToken).ConfigureAwait(false);

        if (rawResult.IsFailure)
        {
            return Result<ProviderSlotsDto>.Failure(rawResult.Error!);
        }

        var data = rawResult.Value!;
        var clinicTimeZone = ClinicTimeZoneConverter.Resolve(data.ClinicTimeZoneId, TimeZoneInfo.Utc);
        var displayTimeZone = ClinicTimeZoneConverter.Resolve(request.TimeZoneId, clinicTimeZone);

        var slots = data.Slots.Select(s => new AvailableSlotDto(
            s.StartUtc,
            s.EndUtc,
            ToDisplay(s.StartUtc, displayTimeZone),
            ToDisplay(s.EndUtc, displayTimeZone),
            TimeOnly.FromDateTime(s.ClinicStartLocal),
            TimeOnly.FromDateTime(s.ClinicEndLocal))).ToList();

        return Result<ProviderSlotsDto>.Success(new ProviderSlotsDto(
            data.ProviderId,
            data.Date,
            data.ServiceId,
            displayTimeZone.Id,
            slots));
    }

    private static DateTimeOffset ToDisplay(DateTime utc, TimeZoneInfo timeZone)
    {
        var kind = utc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : utc;
        return TimeZoneInfo.ConvertTime(new DateTimeOffset(kind), timeZone);
    }
}
