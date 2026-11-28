using ClinicBook.Application.Features.Appointments.Commands.CancelAppointment;
using ClinicBook.Application.Features.Appointments.Commands.ConfirmAppointment;
using ClinicBook.Application.Features.Appointments.Commands.HoldAppointment;
using ClinicBook.Application.Features.Appointments.Commands.RescheduleAppointment;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Application.Features.Appointments.Queries.GetAppointmentById;
using ClinicBook.Application.Features.Appointments.Queries.ListMyAppointments;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Appointment booking endpoints. Controllers only translate HTTP to MediatR requests.
/// </summary>
[Route("api/v1/appointments")]
public sealed class AppointmentsController(IMediator mediator) : ApiControllerBase(mediator)
{
    /// <summary>Holds an available slot for ten minutes.</summary>
    [HttpPost("hold")]
    [EnableRateLimiting("booking")]
    public async Task<IActionResult> Hold(
        [FromBody] HoldSlotRequest request,
        CancellationToken cancellationToken)
    {
        var idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        var result = await Mediator.Send(
            new HoldAppointmentCommand(
                request.ProviderId,
                request.ServiceId,
                request.StartUtc,
                string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true);
    }

    /// <summary>Confirms an appointment once payment requirements are satisfied.</summary>
    [HttpPost("{id:guid}/confirm")]
    [EnableRateLimiting("booking")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new ConfirmAppointmentCommand(id), cancellationToken).ConfigureAwait(false));

    /// <summary>Cancels an appointment and applies the refund policy.</summary>
    [HttpPost("{id:guid}/cancel")]
    [EnableRateLimiting("booking")]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody] CancelAppointmentRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(
            new CancelAppointmentCommand(id, request.Reason),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Reschedules an unpaid appointment to another available slot.</summary>
    [HttpPost("{id:guid}/reschedule")]
    [EnableRateLimiting("booking")]
    public async Task<IActionResult> Reschedule(
        Guid id,
        [FromBody] RescheduleAppointmentRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(
            new RescheduleAppointmentCommand(id, request.StartUtc),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Lists the current patient's appointments.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(
            new ListMyAppointmentsQuery { Page = page, PageSize = pageSize },
            cancellationToken).ConfigureAwait(false));

    /// <summary>Gets an appointment by id.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new GetAppointmentByIdQuery(id), cancellationToken).ConfigureAwait(false));
}
