using ClinicBook.Application.Common.Behaviors;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlots;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class Phase4SlotEngineTests
{
    [Fact]
    public async Task GetProviderSlotsRaw_ShouldGenerateSlots_FromScheduleAndServiceDuration()
    {
        var clinic = new Clinic { Name = "Clinic A", TimeZone = "UTC" };
        var provider = new Provider { ClinicId = clinic.Id, DisplayName = "Dr. A" };
        var service = new Service { ClinicId = clinic.Id, ProviderId = provider.Id, Name = "Checkup", DurationMinutes = 30, PriceMinor = 5000, CurrencyCode = "USD" };
        var date = new DateOnly(2026, 1, 2);
        var schedule = new WorkingSchedule
        {
            ProviderId = provider.Id,
            DayOfWeek = date.DayOfWeek,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(11, 0)
        };

        var providers = new Mock<IRepository<Provider>>();
        providers.Setup(r => r.GetByIdAsync(provider.Id, It.IsAny<CancellationToken>())).ReturnsAsync(provider);
        var clinics = new Mock<IRepository<Clinic>>();
        clinics.Setup(r => r.GetByIdAsync(clinic.Id, It.IsAny<CancellationToken>())).ReturnsAsync(clinic);
        var services = new Mock<IRepository<Service>>();
        services.Setup(r => r.GetByIdAsync(service.Id, It.IsAny<CancellationToken>())).ReturnsAsync(service);
        var schedules = new Mock<IRepository<WorkingSchedule>>();
        schedules.Setup(r => r.ListAsync(It.IsAny<ISpecification<WorkingSchedule>>(), It.IsAny<CancellationToken>())).ReturnsAsync([schedule]);
        var holidays = new Mock<IRepository<Holiday>>();
        holidays.Setup(r => r.ListAsync(It.IsAny<ISpecification<Holiday>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var timeOffs = new Mock<IRepository<TimeOff>>();
        timeOffs.Setup(r => r.ListAsync(It.IsAny<ISpecification<TimeOff>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var appointments = new Mock<IRepository<Appointment>>();
        appointments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Appointment>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var holds = new Mock<IRepository<SlotHold>>();
        holds.Setup(r => r.ListAsync(It.IsAny<ISpecification<SlotHold>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var clock = new Mock<IClock>();
        clock.SetupGet(c => c.UtcNow).Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var handler = new GetProviderSlotsRawQueryHandler(
            providers.Object,
            clinics.Object,
            services.Object,
            schedules.Object,
            holidays.Object,
            timeOffs.Object,
            appointments.Object,
            holds.Object,
            clock.Object,
            Options.Create(new SlotEngineOptions()));

        var result = await handler.Handle(new GetProviderSlotsRawQuery(provider.Id, date, service.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Slots.Should().HaveCount(4);
        result.Value.Slots[0].StartUtc.Should().Be(new DateTime(2026, 1, 2, 9, 0, 0, DateTimeKind.Utc));
        result.Value.Slots[^1].EndUtc.Should().Be(new DateTime(2026, 1, 2, 11, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task GetProviderSlotsRaw_ShouldRejectServiceFromAnotherClinic()
    {
        var clinic = new Clinic { Name = "Clinic A", TimeZone = "UTC" };
        var provider = new Provider { ClinicId = clinic.Id, DisplayName = "Dr. A" };
        var service = new Service { ClinicId = Guid.NewGuid(), Name = "Checkup", DurationMinutes = 30 };

        var providers = new Mock<IRepository<Provider>>();
        providers.Setup(r => r.GetByIdAsync(provider.Id, It.IsAny<CancellationToken>())).ReturnsAsync(provider);
        var clinics = new Mock<IRepository<Clinic>>();
        clinics.Setup(r => r.GetByIdAsync(clinic.Id, It.IsAny<CancellationToken>())).ReturnsAsync(clinic);
        var services = new Mock<IRepository<Service>>();
        services.Setup(r => r.GetByIdAsync(service.Id, It.IsAny<CancellationToken>())).ReturnsAsync(service);

        var handler = new GetProviderSlotsRawQueryHandler(
            providers.Object,
            clinics.Object,
            services.Object,
            Mock.Of<IRepository<WorkingSchedule>>(),
            Mock.Of<IRepository<Holiday>>(),
            Mock.Of<IRepository<TimeOff>>(),
            Mock.Of<IRepository<Appointment>>(),
            Mock.Of<IRepository<SlotHold>>(),
            Mock.Of<IClock>(),
            Options.Create(new SlotEngineOptions()));

        var result = await handler.Handle(new GetProviderSlotsRawQuery(provider.Id, new DateOnly(2026, 1, 2), service.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Service.NotOffered");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task GetProviderSlots_ShouldConvertSlotsToDisplayTimeZone()
    {
        var providerId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var data = new ProviderSlotsData(
            providerId,
            new DateOnly(2026, 1, 2),
            serviceId,
            "UTC",
            [
                new RawSlotDto(
                    new DateTime(2026, 1, 2, 14, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 1, 2, 14, 30, 0, DateTimeKind.Utc),
                    new DateTime(2026, 1, 2, 14, 0, 0),
                    new DateTime(2026, 1, 2, 14, 30, 0))
            ]);
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<IRequest<Result<ProviderSlotsData>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ProviderSlotsData>.Success(data));
        var handler = new GetProviderSlotsQueryHandler(mediator.Object);

        var result = await handler.Handle(
            new GetProviderSlotsQuery(providerId, new DateOnly(2026, 1, 2), serviceId, "America/New_York"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.TimeZoneId.Should().Be("America/New_York");
        result.Value.Slots.Should().HaveCount(1);
        result.Value.Slots[0].DisplayStart.Offset.Should().Be(TimeSpan.FromHours(-5));
        result.Value.Slots[0].DisplayStart.Hour.Should().Be(9);
        result.Value.Slots[0].ClinicLocalStart.Should().Be(new TimeOnly(14, 0));
    }

    [Fact]
    public async Task SlotCacheInvalidator_ShouldRemoveKeysForEachAffectedDate()
    {
        var clinicId = Guid.NewGuid();
        var provider = new Provider { ClinicId = clinicId, DisplayName = "Dr. A" };
        var service = new Service { ClinicId = clinicId, ProviderId = provider.Id, Name = "Checkup", DurationMinutes = 30 };
        var providers = new Mock<IRepository<Provider>>();
        providers.Setup(r => r.GetByIdAsync(provider.Id, It.IsAny<CancellationToken>())).ReturnsAsync(provider);
        var services = new Mock<IRepository<Service>>();
        services.Setup(r => r.ListAsync(It.IsAny<ISpecification<Service>>(), It.IsAny<CancellationToken>())).ReturnsAsync([service]);
        var cache = new Mock<ICacheService>();
        cache.Setup(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var clock = new Mock<IClock>();
        clock.SetupGet(c => c.UtcNow).Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var invalidator = new SlotCacheInvalidator(
            cache.Object,
            providers.Object,
            services.Object,
            clock.Object,
            Options.Create(new SlotEngineOptions { MaximumAdvanceDays = 1 }));

        await invalidator.InvalidateProviderAsync(provider.Id, fromDate: new DateOnly(2026, 1, 2));

        cache.Verify(c => c.RemoveAsync(SlotCacheKeys.Build(provider.Id, new DateOnly(2026, 1, 2), service.Id), It.IsAny<CancellationToken>()), Times.Once);
        cache.Verify(c => c.RemoveAsync(SlotCacheKeys.Build(provider.Id, new DateOnly(2026, 1, 3), service.Id), It.IsAny<CancellationToken>()), Times.Once);
        cache.Verify(c => c.RemoveAsync(SlotCacheKeys.Build(provider.Id, new DateOnly(2026, 1, 4), service.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void SlotCacheKeys_ShouldBeStableAcrossQueries()
    {
        var providerId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var query = new GetProviderSlotsRawQuery(providerId, new DateOnly(2026, 1, 2), serviceId);

        query.CacheKey.Should().Be(SlotCacheKeys.Build(providerId, new DateOnly(2026, 1, 2), serviceId));
        query.CacheDuration.Should().Be(TimeSpan.FromSeconds(30));
        SlotCacheKeys.BuildRange(providerId, new DateOnly(2026, 1, 2), 2, [serviceId]).Should().HaveCount(3);
    }

    [Fact]
    public async Task CachingBehavior_ShouldNotCacheFailedResult()
    {
        var cache = new Mock<ICacheService>();
        cache.Setup(c => c.GetAsync<Result<ProviderSlotsData>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Result<ProviderSlotsData>?)null);
        var behavior = new CachingBehavior<GetProviderSlotsRawQuery, Result<ProviderSlotsData>>(
            cache.Object,
            NullLogger<CachingBehavior<GetProviderSlotsRawQuery, Result<ProviderSlotsData>>>.Instance);
        var failed = Result<ProviderSlotsData>.Failure(new Error("Provider.NotFound", "Missing", ErrorType.NotFound));

        var response = await behavior.Handle(
            new GetProviderSlotsRawQuery(Guid.NewGuid(), new DateOnly(2026, 1, 2), Guid.NewGuid()),
            _ => Task.FromResult(failed),
            CancellationToken.None);

        response.Should().BeSameAs(failed);
        cache.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<Result<ProviderSlotsData>>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void GetProviderSlotsValidators_ShouldRejectInvalidQueries()
    {
        var rawResult = new GetProviderSlotsRawQueryValidator().Validate(
            new GetProviderSlotsRawQuery(Guid.Empty, DateOnly.MinValue, Guid.Empty));
        var result = new GetProviderSlotsQueryValidator().Validate(
            new GetProviderSlotsQuery(Guid.NewGuid(), new DateOnly(2026, 1, 2), Guid.NewGuid(), new string('x', 101)));

        rawResult.IsValid.Should().BeFalse();
        result.IsValid.Should().BeFalse();
    }
}
