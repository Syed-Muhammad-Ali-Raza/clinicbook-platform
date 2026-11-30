using ClinicBook.Application.Features.Admin.Commands.UpdateAdminUser;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Application.Features.Admin.Queries.GetDashboardSummary;
using ClinicBook.Application.Features.Admin.Queries.GetNoShowReport;
using ClinicBook.Application.Features.Admin.Queries.GetRevenueReport;
using ClinicBook.Application.Features.Admin.Queries.GetUtilizationReport;
using ClinicBook.Application.Features.Admin.Queries.ListAdminUsers;
using ClinicBook.Application.Features.Admin.Queries.ListAuditLogs;
using ClinicBook.Application.Features.Clinics.Commands.DeleteClinic;
using ClinicBook.Application.Features.Clinics.Commands.UpdateClinic;
using ClinicBook.Application.Features.Clinics.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Administrative dashboard, reports, audit trail, and management endpoints.
/// </summary>
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public sealed class AdminController : ApiControllerBase
{
    /// <summary>Initializes the controller.</summary>
    public AdminController(IMediator mediator) : base(mediator) { }

    /// <summary>Gets dashboard KPIs for an optional UTC window.</summary>
    [HttpGet("reports/overview")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] Guid? clinicId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new GetDashboardSummaryQuery(fromUtc, toUtc, clinicId),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Gets a revenue report for an optional UTC window.</summary>
    [HttpGet("reports/revenue")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRevenue(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] Guid? clinicId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new GetRevenueReportQuery(fromUtc, toUtc, clinicId),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Gets a no-show report for an optional UTC window.</summary>
    [HttpGet("reports/no-shows")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNoShows(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] Guid? clinicId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new GetNoShowReportQuery(fromUtc, toUtc, clinicId),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Gets a provider utilization report for an optional UTC window.</summary>
    [HttpGet("reports/utilization")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUtilization(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] Guid? clinicId,
        [FromQuery] Guid? providerId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new GetUtilizationReportQuery(fromUtc, toUtc, clinicId, providerId),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Lists audit log entries.</summary>
    [HttpGet("audit-logs")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAuditLogs(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string? userId,
        [FromQuery] string? action,
        [FromQuery] string? outcome,
        [FromQuery] string? entityType,
        [FromQuery] string? entityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(
            new ListAuditLogsQuery(fromUtc, toUtc, userId, action, outcome, entityType, entityId, page, pageSize),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Lists identity users.</summary>
    [HttpGet("users")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] Guid? clinicId,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(
            new ListAdminUsersQuery(search, role, clinicId, isActive, page, pageSize),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Replaces a user's roles and updates clinic scope and active state.</summary>
    [HttpPut("users/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(
        Guid id,
        [FromBody] UpdateAdminUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new UpdateAdminUserCommand(id, request.Roles, request.ClinicId, request.IsActive),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Updates a clinic.</summary>
    [HttpPut("clinics/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateClinic(
        Guid id,
        [FromBody] UpdateClinicRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new UpdateClinicCommand(id, request.Name, request.Address, request.Phone, request.Email, request.TimeZone, request.IsActive),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Soft-deletes a clinic.</summary>
    [HttpDelete("clinics/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteClinic(Guid id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeleteClinicCommand(id), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }
}
