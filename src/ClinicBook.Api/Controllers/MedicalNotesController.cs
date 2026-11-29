using ClinicBook.Application.Features.MedicalRecords.Commands.ArchiveMedicalNote;
using ClinicBook.Application.Features.MedicalRecords.Commands.CreateMedicalNote;
using ClinicBook.Application.Features.MedicalRecords.Commands.UpdateMedicalNote;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Application.Features.MedicalRecords.Queries.GetMedicalNote;
using ClinicBook.Application.Features.MedicalRecords.Queries.ListAppointmentMedicalNotes;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Medical note endpoints. Controllers only translate HTTP requests into MediatR requests.
/// </summary>
[Route("api/v1/appointments/{appointmentId:guid}/medical-notes")]
public sealed class MedicalNotesController(IMediator mediator) : ApiControllerBase(mediator)
{
    /// <summary>Creates an encrypted note for an appointment.</summary>
    [HttpPost]
    [EnableRateLimiting("medical-records")]
    public async Task<IActionResult> Create(
        Guid appointmentId,
        [FromBody] CreateMedicalNoteRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(
            await Mediator.Send(
                new CreateMedicalNoteCommand(appointmentId, request.Title, request.Content),
                cancellationToken).ConfigureAwait(false),
            created: true);

    /// <summary>Lists notes for an appointment.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        Guid appointmentId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(
            new ListAppointmentMedicalNotesQuery(appointmentId, page, pageSize),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Gets one note by id.</summary>
    [HttpGet("{noteId:guid}")]
    public async Task<IActionResult> Get(Guid appointmentId, Guid noteId, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new GetMedicalNoteQuery(noteId), cancellationToken).ConfigureAwait(false));

    /// <summary>Updates a note.</summary>
    [HttpPut("{noteId:guid}")]
    [EnableRateLimiting("medical-records")]
    public async Task<IActionResult> Update(
        Guid appointmentId,
        Guid noteId,
        [FromBody] UpdateMedicalNoteRequest request,
        CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(
            new UpdateMedicalNoteCommand(noteId, request.Title, request.Content),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Archives a note.</summary>
    [HttpDelete("{noteId:guid}")]
    [EnableRateLimiting("medical-records")]
    public async Task<IActionResult> Archive(Guid appointmentId, Guid noteId, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new ArchiveMedicalNoteCommand(noteId), cancellationToken).ConfigureAwait(false));
}
