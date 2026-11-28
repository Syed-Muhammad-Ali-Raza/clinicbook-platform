using ClinicBook.Application.Features.Services.Commands.CreateService;
using ClinicBook.Application.Features.Services.DTOs;
using ClinicBook.Application.Features.Services.Queries.ListServices;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Service management endpoints.
/// </summary>
[Route("api/v1/services")]
public sealed class ServicesController : ApiControllerBase
{
    public ServicesController(IMediator mediator) : base(mediator) { }

    /// <summary>Lists services.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] Guid? clinicId = null, [FromQuery] Guid? providerId = null, [FromQuery] bool? isActive = null, CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(new ListServicesQuery(page, pageSize, clinicId, providerId, isActive), cancellationToken).ConfigureAwait(false));

    /// <summary>Creates a service.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin,ClinicManager")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateServiceRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateServiceCommand(request.ClinicId, request.ProviderId, request.Name, request.Description, request.DurationMinutes, request.PriceMinor, request.CurrencyCode, request.IsActive), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true);
    }
}
