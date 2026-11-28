using ClinicBook.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Base controller with MediatR and Result mapping helpers.
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Mediator sender.</summary>
    protected IMediator Mediator { get; }

    /// <summary>Initializes the base controller.</summary>
    protected ApiControllerBase(IMediator mediator) => Mediator = mediator;

    /// <summary>Maps a Result to an action result.</summary>
    protected IActionResult ToActionResult(Result result)
    {
        if (result.IsSuccess)
        {
            return NoContent();
        }

        return ProblemFromError(result.Error!);
    }

    /// <summary>Maps a Result{T} to an action result.</summary>
    protected IActionResult ToActionResult<T>(Result<T> result, Func<T, object>? onSuccess = null, bool created = false, string? createdActionName = null, object? routeValues = null)
    {
        if (result.IsSuccess)
        {
            var payload = onSuccess is not null ? onSuccess(result.Value!) : result.Value;
            if (created)
            {
                if (!string.IsNullOrWhiteSpace(createdActionName))
                {
                    return CreatedAtAction(createdActionName, routeValues, payload);
                }

                return StatusCode(StatusCodes.Status201Created, payload);
            }
            return Ok(payload);
        }

        return ProblemFromError(result.Error!);
    }

    /// <summary>Creates a ProblemDetails response from a domain error.</summary>
    protected ObjectResult ProblemFromError(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = error.Code,
            Detail = error.Message,
            Instance = HttpContext.Request.Path
        };
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return StatusCode(status, problem);
    }
}
