using FluentValidation;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSlots;

/// <summary>Validates public availability queries.</summary>
public sealed class GetProviderSlotsQueryValidator : AbstractValidator<GetProviderSlotsQuery>
{
    /// <summary>Initializes validation rules.</summary>
    public GetProviderSlotsQueryValidator()
    {
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.Date).NotEqual(DateOnly.MinValue);
        RuleFor(x => x.TimeZoneId).MaximumLength(100).When(x => x.TimeZoneId is not null);
    }
}
