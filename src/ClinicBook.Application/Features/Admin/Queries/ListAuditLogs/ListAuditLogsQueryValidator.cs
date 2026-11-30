using ClinicBook.Application.Common.Models;
using FluentValidation;

namespace ClinicBook.Application.Features.Admin.Queries.ListAuditLogs;

/// <summary>Validates audit log search parameters.</summary>
public sealed class ListAuditLogsQueryValidator : AbstractValidator<ListAuditLogsQuery>
{
    /// <summary>Initializes the validator.</summary>
    public ListAuditLogsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
        RuleFor(x => x.ToUtc)
            .GreaterThanOrEqualTo(x => x.FromUtc)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue);
        RuleFor(x => x.UserId).MaximumLength(64);
        RuleFor(x => x.Action).MaximumLength(128);
        RuleFor(x => x.EntityType).MaximumLength(128);
        RuleFor(x => x.EntityId).MaximumLength(128);
    }
}
