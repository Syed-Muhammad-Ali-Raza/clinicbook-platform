using ClinicBook.Application.Features.Providers.Commands.CreateProvider;
using ClinicBook.Application.Features.Providers.Commands.UpdateProvider;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Application.Features.Providers.Queries.GetProviderById;
using ClinicBook.Application.Features.Providers.Queries.ListProviders;
using ClinicBook.Application.Features.Schedules.Commands.UpsertProviderSchedule;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSchedule;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlots;
using ClinicBook.Application.Features.TimeOffs.Commands.CreateTimeOff;
using ClinicBook.Application.Features.TimeOffs.Commands.DeleteTimeOff;
using ClinicBook.Application.Features.TimeOffs.DTOs;
using ClinicBook.Application.Features.TimeOffs.Queries.ListProviderTimeOffs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Provider and scheduling endpoints.
/// </summary>
[Route("api/v1/providers")]
public sealed class ProvidersController : ApiControllerBase
{
    public ProvidersController(IMediator mediator) : base(mediator) { }

    /// <summary>Lists providers.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] Guid? clinicId = null, [FromQuery] Guid? specialtyId = null, CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(new ListProvidersQuery(page, pageSize, search, clinicId, specialtyId), cancellationToken).ConfigureAwait(false));

    /// <summary>Gets a provider by id.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new GetProviderByIdQuery(id), cancellationToken).ConfigureAwait(false));

    /// <summary>Creates a provider.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin,ClinicManager")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateProviderRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateProviderCommand(request.ClinicId, request.UserId, request.DisplayName, request.Bio, request.IsActive, request.AcceptsNewPatients, request.SpecialtyIds), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true, createdActionName: nameof(GetById), routeValues: result.IsSuccess ? new { id = result.Value!.Id } : null);
    }

    /// <summary>Updates a provider.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,ClinicManager")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProviderRequest request, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new UpdateProviderCommand(id, request.DisplayName, request.Bio, request.IsActive, request.AcceptsNewPatients, request.SpecialtyIds), cancellationToken).ConfigureAwait(false));

    /// <summary>Gets a provider's weekly schedule.</summary>
    [HttpGet("{id:guid}/schedule")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSchedule(Guid id, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new GetProviderScheduleQuery(id), cancellationToken).ConfigureAwait(false));

    /// <summary>Lists available slots for a provider, date, and service.</summary>
    [HttpGet("{id:guid}/slots")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSlots(Guid id, [FromQuery] DateOnly date, [FromQuery] Guid serviceId, [FromQuery] string? timeZone = null, CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(new GetProviderSlotsQuery(id, date, serviceId, timeZone), cancellationToken).ConfigureAwait(false));

    /// <summary>Replaces a provider's weekly schedule.</summary>
    [HttpPut("{id:guid}/schedule")]
    [Authorize(Roles = "Admin,ClinicManager,Doctor")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpsertSchedule(Guid id, [FromBody] UpsertProviderScheduleRequest request, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new UpsertProviderScheduleCommand(id, request.Days), cancellationToken).ConfigureAwait(false));

    /// <summary>Lists provider time off entries.</summary>
    [HttpGet("{id:guid}/time-off")]
    [Authorize(Roles = "Admin,ClinicManager,Doctor,Receptionist")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListTimeOff(Guid id, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new ListProviderTimeOffsQuery(id), cancellationToken).ConfigureAwait(false));

    /// <summary>Creates a provider time off entry.</summary>
    [HttpPost("{id:guid}/time-off")]
    [Authorize(Roles = "Admin,ClinicManager,Doctor")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTimeOff(Guid id, [FromBody] CreateTimeOffRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateTimeOffCommand(id, request.StartUtc, request.EndUtc, request.Reason), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true);
    }

    /// <summary>Deletes a provider time off entry.</summary>
    [HttpDelete("{id:guid}/time-off/{timeOffId:guid}")]
    [Authorize(Roles = "Admin,ClinicManager,Doctor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTimeOff(Guid id, Guid timeOffId, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new DeleteTimeOffCommand(id, timeOffId), cancellationToken).ConfigureAwait(false));
}
