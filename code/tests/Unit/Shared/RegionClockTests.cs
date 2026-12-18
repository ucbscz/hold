using FluentAssertions;
using Microsoft.Extensions.Options;
using UCB_Hold.Tests.Helpers;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Tests.Unit.Shared;

[TestFixture]
public class RegionClockTests
{
    private readonly RegionClock _clock = new(Options.Create(TestBranding.Region));

    [Test]
    public void DateOf_LateEveningInRegion_ReturnsRegionCalendarDay()
    {
        var utc = new DateTime(2026, 12, 19, 2, 30, 0, DateTimeKind.Utc);

        _clock.DateOf(utc).Should().Be(new DateOnly(2026, 12, 18));
    }

    [Test]
    public void DateOf_MorningInRegion_ReturnsSameCalendarDay()
    {
        var utc = new DateTime(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc);

        _clock.DateOf(utc).Should().Be(new DateOnly(2026, 12, 18));
    }
}
