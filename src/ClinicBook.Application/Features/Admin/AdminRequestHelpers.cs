using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin;

internal static class AdminRequestHelpers
{
    internal const int DefaultReportDays = 30;
    internal const int MaximumReportDays = 365;

    internal static Result<(DateTime FromUtc, DateTime ToUtc)> ResolveWindow(
        DateTime? fromUtc,
        DateTime? toUtc,
        IClock clock)
    {
        var to = Normalize(toUtc) ?? clock.UtcNow;
        var from = Normalize(fromUtc) ?? to.AddDays(-DefaultReportDays);

        if (to <= from)
        {
            return Result<(DateTime FromUtc, DateTime ToUtc)>.Failure(
                Error.Validation("Report.InvalidRange", "ToUtc must be after FromUtc."));
        }

        if ((to - from).TotalDays > MaximumReportDays)
        {
            return Result<(DateTime FromUtc, DateTime ToUtc)>.Failure(
                Error.Validation("Report.RangeTooLarge", $"Report window cannot exceed {MaximumReportDays} days."));
        }

        return Result<(DateTime FromUtc, DateTime ToUtc)>.Success((from, to));
    }

    internal static Result<Guid?> ResolveClinicScope(ICurrentUser currentUser, Guid? requestedClinicId)
    {
        if (currentUser.ClinicId.HasValue &&
            requestedClinicId.HasValue &&
            currentUser.ClinicId.Value != requestedClinicId.Value)
        {
            return Result<Guid?>.Failure(
                Error.Forbidden("Admin.ClinicScope", "The requested clinic is outside the current user's scope."));
        }

        return Result<Guid?>.Success(requestedClinicId ?? currentUser.ClinicId);
    }

    private static DateTime? Normalize(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }
}
