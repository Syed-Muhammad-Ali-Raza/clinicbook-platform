using FluentValidation;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;

/// <summary>Validates cached availability queries.</summary>
public sealed class GetProviderSlotsRawQueryValidator : AbstractValidator<GetProviderSlotsRawQuery>
{
    /// <summary>Initializes validation rules.</summary>
    public GetProviderSlotsRawQueryValidator()
    {
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.Date).NotEqual(DateOnly.MinValue);
    }
}
