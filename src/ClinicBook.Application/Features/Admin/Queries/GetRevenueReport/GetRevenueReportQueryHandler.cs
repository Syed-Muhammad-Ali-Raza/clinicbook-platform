using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Queries.GetRevenueReport;

/// <summary>Computes a revenue report and records the administrative read.</summary>
public sealed class GetRevenueReportQueryHandler : IRequestHandler<GetRevenueReportQuery, Result<RevenueReportDto>>
{
    private readonly IAdminReportService _reports;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public GetRevenueReportQueryHandler(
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
    public async Task<Result<RevenueReportDto>> Handle(
        GetRevenueReportQuery request,
        CancellationToken cancellationToken)
    {
        var window = AdminRequestHelpers.ResolveWindow(request.FromUtc, request.ToUtc, _clock);
        if (window.IsFailure)
        {
            return Result<RevenueReportDto>.Failure(window.Error!);
        }

        var scope = AdminRequestHelpers.ResolveClinicScope(_currentUser, request.ClinicId);
        if (scope.IsFailure)
        {
            return Result<RevenueReportDto>.Failure(scope.Error!);
        }

        var report = await _reports.GetRevenueReportAsync(
            window.Value.FromUtc,
            window.Value.ToUtc,
            scope.Value,
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.RevenueReportViewed",
            userId: _currentUser.UserId,
            entityType: "Report",
            entityId: "Revenue",
            details: "Revenue report viewed.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<RevenueReportDto>.Success(report);
    }
}
