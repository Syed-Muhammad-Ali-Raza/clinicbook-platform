using FluentValidation;

namespace ClinicBook.Application.Features.Maintenance.Commands.CleanupExpiredData;

/// <summary>
/// Validates <see cref="CleanupExpiredDataCommand"/>.
/// </summary>
public sealed class CleanupExpiredDataCommandValidator : AbstractValidator<CleanupExpiredDataCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CleanupExpiredDataCommandValidator"/> class.</summary>
    public CleanupExpiredDataCommandValidator()
    {
    }
}
