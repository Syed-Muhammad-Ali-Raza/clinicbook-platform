using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Queries.GetDashboardSummary;

/// <summary>Computes dashboard KPIs and records the administrative read.</summary>
public sealed class GetDashboardSummaryQueryHandler : IRequestHandler<GetDashboardSummaryQuery, Result<AdminDashboardSummaryDto>>
{
    private readonly IAdminReportService _reports;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public GetDashboardSummaryQueryHandler(
        IAdminReportService reports,
        IClock clock,
        ICurrentUser currentUser,
        IAuditService audit)
    {
        _reports = reports;
        _clock = clock;
        _currentUser = currentUser;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<AdminDashboardSummaryDto>> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var window = AdminRequestHelpers.ResolveWindow(request.FromUtc, request.ToUtc, _clock);
        if (window.IsFailure)
        {
            return Result<AdminDashboardSummaryDto>.Failure(window.Error!);
        }

        var scope = AdminRequestHelpers.ResolveClinicScope(_currentUser, request.ClinicId);
        if (scope.IsFailure)
        {
            return Result<AdminDashboardSummaryDto>.Failure(scope.Error!);
        }

        var summary = await _reports.GetDashboardSummaryAsync(
            window.Value.FromUtc,
            window.Value.ToUtc,
            scope.Value,
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.DashboardViewed",
            userId: _currentUser.UserId,
            entityType: "Report",
            entityId: "Dashboard",
            details: "Dashboard summary viewed.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<AdminDashboardSummaryDto>.Success(summary);
    }
}
