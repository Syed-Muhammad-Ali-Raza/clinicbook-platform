using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Clinics.Commands.DeleteClinic;

/// <summary>Soft-deletes a clinic.</summary>
public sealed record DeleteClinicCommand(Guid Id)
    : ICommand<Result>, ITransactionalCommand, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => ["Admin"];
}
