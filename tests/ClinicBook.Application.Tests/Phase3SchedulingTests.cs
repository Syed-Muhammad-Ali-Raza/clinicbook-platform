using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Clinics.Commands.CreateClinic;
using ClinicBook.Application.Features.Providers.Commands.CreateProvider;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.Schedules.Commands.UpsertProviderSchedule;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Application.Features.TimeOffs.Commands.CreateTimeOff;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using FluentAssertions;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class Phase3SchedulingTests
{
    [Fact]
    public async Task CreateClinic_ShouldSucceed()
    {
        var repo = new Mock<IRepository<Clinic>>();
        var uow = new Mock<IUnitOfWork>();
        repo.Setup(r => r.AddAsync(It.IsAny<Clinic>(), It.IsAny<CancellationToken>())).ReturnsAsync((Clinic c, CancellationToken _) => c);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var handler = new CreateClinicCommandHandler(repo.Object, uow.Object);

        var result = await handler.Handle(new CreateClinicCommand("Main Clinic", "Addr", "123", "a@b.com", "UTC", true), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Name.Should().Be("Main Clinic");
        repo.Verify(r => r.AddAsync(It.IsAny<Clinic>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateProvider_ShouldFail_WhenClinicMissing()
    {
        var providers = new Mock<IRepository<Provider>>();
        var clinics = new Mock<IRepository<Clinic>>();
        var specialties = new Mock<IRepository<Specialty>>();
        var uow = new Mock<IUnitOfWork>();
        clinics.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Clinic?)null);
        var handler = new CreateProviderCommandHandler(providers.Object, clinics.Object, specialties.Object, uow.Object);

        var result = await handler.Handle(new CreateProviderCommand(Guid.NewGuid(), null, "Dr. A", null, true, true, null), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task UpsertSchedule_ShouldFail_WhenBreakOutsideWindow()
    {
        var provider = new Provider { ClinicId = Guid.NewGuid(), DisplayName = "Dr. A" };
        var providerId = provider.Id;
        var providers = new Mock<IRepository<Provider>>();
        providers.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>())).ReturnsAsync(provider);
        var schedules = new Mock<IRepository<WorkingSchedule>>();
        schedules.Setup(x => x.ListAsync(It.IsAny<ISpecification<WorkingSchedule>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.Roles).Returns(["Admin"]);
        currentUser.SetupGet(x => x.UserId).Returns(Guid.NewGuid());
        var uow = new Mock<IUnitOfWork>();
        var cacheInvalidator = new Mock<ISlotCacheInvalidator>();
        var handler = new UpsertProviderScheduleCommandHandler(providers.Object, schedules.Object, currentUser.Object, uow.Object, cacheInvalidator.Object);

        var cmd = new UpsertProviderScheduleCommand(providerId,
        [
            new UpsertScheduleDayRequest(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0), true,
            [
                new ScheduleBreakDto(null, new TimeOnly(8, 0), new TimeOnly(8, 30), "Too early")
            ])
        ]);

        var result = await handler.Handle(cmd, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Schedule.InvalidBreak");
    }

    [Fact]
    public async Task CreateTimeOff_ShouldFail_WhenDoctorNotOwner()
    {
        var provider = new Provider { ClinicId = Guid.NewGuid(), DisplayName = "Dr. A", UserId = Guid.NewGuid() };
        var providerId = provider.Id;
        var providers = new Mock<IRepository<Provider>>();
        providers.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>())).ReturnsAsync(provider);
        var timeOffs = new Mock<IRepository<TimeOff>>();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(Guid.NewGuid());
        currentUser.SetupGet(x => x.Roles).Returns(["Doctor"]);
        var uow = new Mock<IUnitOfWork>();
        var cacheInvalidator = new Mock<ISlotCacheInvalidator>();
        var handler = new CreateTimeOffCommandHandler(providers.Object, timeOffs.Object, currentUser.Object, uow.Object, cacheInvalidator.Object);

        var result = await handler.Handle(new CreateTimeOffCommand(providerId, DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(2), "Vacation"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public void CreateProviderValidator_ShouldFail_WhenMissingName()
    {
        var validator = new CreateProviderCommandValidator();
        var result = validator.Validate(new CreateProviderCommand(Guid.NewGuid(), null, "", null, true, true, null));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void UpsertScheduleValidator_ShouldFail_WhenStartAfterEnd()
    {
        var validator = new UpsertProviderScheduleCommandValidator();
        var cmd = new UpsertProviderScheduleCommand(Guid.NewGuid(), [new UpsertScheduleDayRequest(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(9, 0))]);
        var result = validator.Validate(cmd);
        result.IsValid.Should().BeFalse();
    }
}
