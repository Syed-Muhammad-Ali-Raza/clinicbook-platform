using ClinicBook.Application.Features.Specialties.Commands.CreateSpecialty;
using ClinicBook.Application.Features.Specialties.DTOs;
using ClinicBook.Application.Features.Specialties.Queries.ListSpecialties;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Specialty endpoints.
/// </summary>
[Route("api/v1/specialties")]
public sealed class SpecialtiesController : ApiControllerBase
{
    public SpecialtiesController(IMediator mediator) : base(mediator) { }

    /// <summary>Lists specialties.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new ListSpecialtiesQuery(), cancellationToken).ConfigureAwait(false));

    /// <summary>Creates a specialty.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin,ClinicManager")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateSpecialtyRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateSpecialtyCommand(request.Name, request.Description), cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true);
    }
}
