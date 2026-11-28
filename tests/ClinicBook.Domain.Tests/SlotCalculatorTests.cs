using ClinicBook.Domain.Services;
using FluentAssertions;
using Xunit;

namespace ClinicBook.Domain.Tests;

public sealed class SlotCalculatorTests
{
    [Fact]
    public void Calculate_ShouldGenerateOrderedSlots_FromWorkingWindow()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            workingWindows: [Window(2026, 1, 1, 9, 0, 11, 0)]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 0),
            Utc(2026, 1, 1, 9, 30),
            Utc(2026, 1, 1, 10, 0),
            Utc(2026, 1, 1, 10, 30));
        slots.Select(s => s.EndUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 30),
            Utc(2026, 1, 1, 10, 0),
            Utc(2026, 1, 1, 10, 30),
            Utc(2026, 1, 1, 11, 0));
        slots[0].StartLocal.Should().Be(Local(2026, 1, 1, 9, 0));
    }

    [Fact]
    public void Calculate_ShouldRespectMinimumNotice()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1, 8, 0),
            minimumNoticeMinutes: 90,
            workingWindows: [Window(2026, 1, 1, 9, 0, 11, 0)]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 30),
            Utc(2026, 1, 1, 10, 0),
            Utc(2026, 1, 1, 10, 30));
    }

    [Fact]
    public void Calculate_ShouldRespectMaximumAdvanceDays()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1, 8, 0),
            maximumAdvanceDays: 1,
            workingWindows: [Window(2026, 1, 3, 9, 0, 10, 0)]));

        slots.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_ShouldApplyBufferBetweenSlots()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            bufferMinutes: 15,
            workingWindows: [Window(2026, 1, 1, 9, 0, 11, 0)]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 0),
            Utc(2026, 1, 1, 9, 45),
            Utc(2026, 1, 1, 10, 30));
    }

    [Fact]
    public void Calculate_ShouldSubtractBreak()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            workingWindows: [Window(2026, 1, 1, 9, 0, 12, 0)],
            breaks: [Window(2026, 1, 1, 10, 0, 10, 30)]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 0),
            Utc(2026, 1, 1, 9, 30),
            Utc(2026, 1, 1, 10, 30),
            Utc(2026, 1, 1, 11, 0),
            Utc(2026, 1, 1, 11, 30));
    }

    [Fact]
    public void Calculate_ShouldSubtractOverlappingBreaksOnce()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            workingWindows: [Window(2026, 1, 1, 9, 0, 12, 0)],
            breaks:
            [
                Window(2026, 1, 1, 9, 45, 10, 15),
                Window(2026, 1, 1, 10, 0, 10, 45)
            ]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 0),
            Utc(2026, 1, 1, 10, 45),
            Utc(2026, 1, 1, 11, 15));
    }

    [Fact]
    public void Calculate_ShouldSubtractUtcUnavailability()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            workingWindows: [Window(2026, 1, 1, 9, 0, 11, 0)],
            unavailableUtc:
            [
                new UtcInterval(
                    new DateTime(2026, 1, 1, 9, 30, 0),
                    new DateTime(2026, 1, 1, 10, 0, 0))
            ]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 1, 1, 9, 0),
            Utc(2026, 1, 1, 10, 0),
            Utc(2026, 1, 1, 10, 30));
    }

    [Fact]
    public void Calculate_ShouldHandleMidnightCrossingWindow()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            maximumAdvanceDays: 2,
            workingWindows: [Window(2026, 1, 1, 23, 0, 2026, 1, 2, 1, 0)]));

        slots.Select(s => s.StartLocal).Should().Equal(
            Local(2026, 1, 1, 23, 0),
            Local(2026, 1, 1, 23, 30),
            Local(2026, 1, 2, 0, 0),
            Local(2026, 1, 2, 0, 30));
    }

    [Fact]
    public void Calculate_ShouldHandleDaylightSavingSpringForward()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 3, 7, 12, 0),
            timeZone,
            durationMinutes: 60,
            maximumAdvanceDays: 7,
            workingWindows: [Window(2026, 3, 8, 0, 0, 4, 0)]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 3, 8, 5, 0),
            Utc(2026, 3, 8, 6, 0),
            Utc(2026, 3, 8, 7, 0));
        slots[2].StartLocal.Should().Be(Local(2026, 3, 8, 3, 0));
        slots.Select(s => s.StartLocal.Hour).Should().NotContain(2);
    }

    [Fact]
    public void Calculate_ShouldHandleAmbiguousFallBackTime()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 10, 31, 12, 0),
            timeZone,
            durationMinutes: 60,
            maximumAdvanceDays: 7,
            workingWindows: [Window(2026, 11, 1, 1, 0, 2, 0)]));

        slots.Select(s => s.StartUtc).Should().Equal(
            Utc(2026, 11, 1, 5, 0),
            Utc(2026, 11, 1, 6, 0));
        slots.Select(s => s.StartLocal.Hour).Should().Equal(1, 1);
        TimeZoneInfo.ConvertTime(new DateTimeOffset(slots[0].StartUtc), timeZone).Offset.Should().Be(TimeSpan.FromHours(-4));
        TimeZoneInfo.ConvertTime(new DateTimeOffset(slots[1].StartUtc), timeZone).Offset.Should().Be(TimeSpan.FromHours(-5));
    }

    [Fact]
    public void Calculate_ShouldSkipWindowStartingAtInvalidLocalTime()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 3, 7, 12, 0),
            timeZone,
            maximumAdvanceDays: 7,
            workingWindows: [Window(2026, 3, 8, 2, 0, 4, 0)]));

        slots.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_ShouldReturnEmpty_WhenDurationIsInvalid()
    {
        var slots = SlotCalculator.Calculate(CreateRequest(
            Utc(2026, 1, 1),
            durationMinutes: 0,
            workingWindows: [Window(2026, 1, 1, 9, 0, 11, 0)]));

        slots.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_ShouldThrow_WhenRequestIsNull()
    {
        Action act = () => SlotCalculator.Calculate(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Resolve_ShouldFallBackForUnknownTimeZone()
    {
        var resolved = ClinicTimeZoneConverter.Resolve("Not/AZone", TimeZoneInfo.Utc);

        resolved.Id.Should().Be("UTC");
    }

    private static SlotCalculationRequest CreateRequest(
        DateTime utcNow,
        TimeZoneInfo? timeZone = null,
        int durationMinutes = 30,
        int bufferMinutes = 0,
        int minimumNoticeMinutes = 0,
        int maximumAdvanceDays = 30,
        IReadOnlyList<LocalInterval>? workingWindows = null,
        IReadOnlyList<LocalInterval>? breaks = null,
        IReadOnlyList<UtcInterval>? unavailableUtc = null)
        => new(
            timeZone ?? TimeZoneInfo.Utc,
            utcNow,
            durationMinutes,
            bufferMinutes,
            minimumNoticeMinutes,
            maximumAdvanceDays,
            workingWindows ?? [],
            breaks ?? [],
            unavailableUtc ?? []);

    private static LocalInterval Window(int year, int month, int day, int startHour, int startMinute, int endHour, int endMinute)
        => new(Local(year, month, day, startHour, startMinute), Local(year, month, day, endHour, endMinute));

    private static LocalInterval Window(int year, int month, int day, int startHour, int startMinute, int endYear, int endMonth, int endDay, int endHour, int endMinute)
        => new(Local(year, month, day, startHour, startMinute), Local(endYear, endMonth, endDay, endHour, endMinute));

    private static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0)
        => new(year, month, day, hour, minute, 0, DateTimeKind.Utc);

    private static DateTime Local(int year, int month, int day, int hour = 0, int minute = 0)
        => new(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
}
