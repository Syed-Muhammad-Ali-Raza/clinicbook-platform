using FluentValidation;

namespace ClinicBook.Application.Features.TimeOffs.Commands.CreateTimeOff;

public sealed class CreateTimeOffCommandValidator : AbstractValidator<CreateTimeOffCommand>
{
    public CreateTimeOffCommandValidator()
    {
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.StartUtc).LessThan(x => x.EndUtc);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
