using FluentValidation;

namespace ClinicBook.Application.Features.Admin.Queries.GetUtilizationReport;

/// <summary>Validates the utilization report window.</summary>
public sealed class GetUtilizationReportQueryValidator : AbstractValidator<GetUtilizationReportQuery>
{
    /// <summary>Initializes the validator.</summary>
    public GetUtilizationReportQueryValidator()
    {
        RuleFor(x => x.ToUtc)
            .GreaterThan(x => x.FromUtc)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue)
            .WithMessage("ToUtc must be after FromUtc.");

        RuleFor(x => x)
            .Must(x => (x.ToUtc!.Value - x.FromUtc!.Value).TotalDays <= AdminRequestHelpers.MaximumReportDays)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue && x.ToUtc > x.FromUtc)
            .WithMessage($"Report window cannot exceed {AdminRequestHelpers.MaximumReportDays} days.");
    }
}
