using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Services.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Services.Commands.CreateService;

public sealed record CreateServiceCommand(Guid ClinicId, Guid? ProviderId, string Name, string? Description, int DurationMinutes, long PriceMinor, string CurrencyCode, bool IsActive)
    : IRequest<Result<ServiceDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
