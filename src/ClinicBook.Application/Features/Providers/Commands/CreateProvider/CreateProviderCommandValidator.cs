using FluentValidation;

namespace ClinicBook.Application.Features.Providers.Commands.CreateProvider;

public sealed class CreateProviderCommandValidator : AbstractValidator<CreateProviderCommand>
{
    public CreateProviderCommandValidator()
    {
        RuleFor(x => x.ClinicId).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Bio).MaximumLength(4000);
        RuleForEach(x => x.SpecialtyIds).NotEmpty().When(x => x.SpecialtyIds is not null);
    }
}
