using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Queries.GetUtilizationReport;

/// <summary>Computes a utilization report and records the administrative read.</summary>
public sealed class GetUtilizationReportQueryHandler : IRequestHandler<GetUtilizationReportQuery, Result<UtilizationReportDto>>
{
    private readonly IAdminReportService _reports;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public GetUtilizationReportQueryHandler(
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
    public async Task<Result<UtilizationReportDto>> Handle(
        GetUtilizationReportQuery request,
        CancellationToken cancellationToken)
    {
        var window = AdminRequestHelpers.ResolveWindow(request.FromUtc, request.ToUtc, _clock);
        if (window.IsFailure)
        {
            return Result<UtilizationReportDto>.Failure(window.Error!);
        }

        var scope = AdminRequestHelpers.ResolveClinicScope(_currentUser, request.ClinicId);
        if (scope.IsFailure)
        {
            return Result<UtilizationReportDto>.Failure(scope.Error!);
        }

        var report = await _reports.GetUtilizationReportAsync(
            window.Value.FromUtc,
            window.Value.ToUtc,
            scope.Value,
            request.ProviderId,
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.UtilizationReportViewed",
            userId: _currentUser.UserId,
            entityType: "Report",
            entityId: "Utilization",
            details: "Utilization report viewed.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<UtilizationReportDto>.Success(report);
    }
}
