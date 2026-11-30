using ClinicBook.Application.Common.Models;
using FluentValidation;

namespace ClinicBook.Application.Features.Admin.Queries.ListAdminUsers;

/// <summary>Validates user directory search parameters.</summary>
public sealed class ListAdminUsersQueryValidator : AbstractValidator<ListAdminUsersQuery>
{
    /// <summary>Initializes the validator.</summary>
    public ListAdminUsersQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(256);
        RuleFor(x => x.Role).MaximumLength(64);
    }
}
