using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Queries.GetNoShowReport;

/// <summary>Computes a no-show report and records the administrative read.</summary>
public sealed class GetNoShowReportQueryHandler : IRequestHandler<GetNoShowReportQuery, Result<NoShowReportDto>>
{
    private readonly IAdminReportService _reports;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public GetNoShowReportQueryHandler(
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
    public async Task<Result<NoShowReportDto>> Handle(
        GetNoShowReportQuery request,
        CancellationToken cancellationToken)
    {
        var window = AdminRequestHelpers.ResolveWindow(request.FromUtc, request.ToUtc, _clock);
        if (window.IsFailure)
        {
            return Result<NoShowReportDto>.Failure(window.Error!);
        }

        var scope = AdminRequestHelpers.ResolveClinicScope(_currentUser, request.ClinicId);
        if (scope.IsFailure)
        {
            return Result<NoShowReportDto>.Failure(scope.Error!);
        }

        var report = await _reports.GetNoShowReportAsync(
            window.Value.FromUtc,
            window.Value.ToUtc,
            scope.Value,
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.NoShowReportViewed",
            userId: _currentUser.UserId,
            entityType: "Report",
            entityId: "NoShows",
            details: "No-show report viewed.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<NoShowReportDto>.Success(report);
    }
}
