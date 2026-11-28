using ClinicBook.Application.Features.Clinics.Commands.CreateClinic;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Application.Features.Clinics.Queries.GetClinicById;
using ClinicBook.Application.Features.Clinics.Queries.ListClinics;
using ClinicBook.Application.Features.Holidays.Commands.CreateHoliday;
using ClinicBook.Application.Features.Holidays.Commands.DeleteHoliday;
using ClinicBook.Application.Features.Holidays.DTOs;
using ClinicBook.Application.Features.Holidays.Queries.ListHolidays;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Clinic management endpoints.
/// </summary>
[Route("api/v1/clinics")]
public sealed class ClinicsController : ApiControllerBase
{
    /// <summary>Initializes the controller.</summary>
    public ClinicsController(IMediator mediator) : base(mediator) { }

    /// <summary>Lists clinics.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new ListClinicsQuery(page, pageSize, search), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Gets a clinic by id.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetClinicByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Creates a clinic.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateClinicRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateClinicCommand(request.Name, request.Address, request.Phone, request.Email, request.TimeZone, request.IsActive), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true, createdActionName: nameof(GetById), routeValues: result.IsSuccess ? new { id = result.Value!.Id } : null);
    }

    /// <summary>Lists holidays for a clinic.</summary>
    [HttpGet("{clinicId:guid}/holidays")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListHolidays(Guid clinicId, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new ListHolidaysQuery(clinicId), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }

    /// <summary>Creates a clinic holiday.</summary>
    [HttpPost("{clinicId:guid}/holidays")]
    [Authorize(Roles = "Admin,ClinicManager")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateHoliday(Guid clinicId, [FromBody] CreateHolidayRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateHolidayCommand(clinicId, request.Date, request.Name), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true);
    }

    /// <summary>Deletes a clinic holiday.</summary>
    [HttpDelete("{clinicId:guid}/holidays/{holidayId:guid}")]
    [Authorize(Roles = "Admin,ClinicManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHoliday(Guid clinicId, Guid holidayId, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeleteHolidayCommand(clinicId, holidayId), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result);
    }
}
