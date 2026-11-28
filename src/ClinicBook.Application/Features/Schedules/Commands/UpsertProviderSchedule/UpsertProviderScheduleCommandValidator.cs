using ClinicBook.Application.Features.Schedules.DTOs;
using FluentValidation;

namespace ClinicBook.Application.Features.Schedules.Commands.UpsertProviderSchedule;

public sealed class UpsertProviderScheduleCommandValidator : AbstractValidator<UpsertProviderScheduleCommand>
{
    public UpsertProviderScheduleCommandValidator()
    {
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.Days).NotNull();
        RuleForEach(x => x.Days).SetValidator(new DayValidator());
    }

    private sealed class DayValidator : AbstractValidator<UpsertScheduleDayRequest>
    {
        public DayValidator()
        {
            RuleFor(x => x.StartTime).LessThan(x => x.EndTime).WithMessage("StartTime must be before EndTime.");
            RuleForEach(x => x.Breaks).ChildRules(b =>
            {
                b.RuleFor(x => x.StartTime).LessThan(x => x.EndTime).WithMessage("Break StartTime must be before EndTime.");
                b.RuleFor(x => x.Label).MaximumLength(100);
            });
        }
    }
}
