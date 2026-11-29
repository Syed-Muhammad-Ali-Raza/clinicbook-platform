using ClinicBook.Application.Common.Models;
using FluentValidation;

namespace ClinicBook.Application.Features.Notifications.Queries.ListMyNotifications;

/// <summary>Validates notification list paging.</summary>
public sealed class ListMyNotificationsQueryValidator : AbstractValidator<ListMyNotificationsQuery>
{
    /// <summary>Initializes the validator.</summary>
    public ListMyNotificationsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
    }
}
