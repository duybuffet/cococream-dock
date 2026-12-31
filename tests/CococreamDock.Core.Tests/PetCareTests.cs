using CococreamDock.Core.Pets;

namespace CococreamDock.Core.Tests;

public class PetCareTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 31, 8, 0, 0, TimeSpan.FromHours(7));

    [Fact]
    public void AdoptUsesKindTitleWhenNameEmpty()
    {
        var p = PetCare.Adopt(PetKinds.Find("dog"), "  ", T0);
        Assert.Equal("Cún vàng", p.Name);
        Assert.Equal("dog", p.Kind);
    }

    [Fact]
    public void StatsDecayOverTimeAndNeverGoBelowZero()
    {
        var p = PetCare.Adopt(PetKinds.All[0], now: T0);
        PetCare.Tick(p, T0.AddHours(2));
        Assert.Equal(70, p.Food, 3);
        Assert.Equal(66, p.Joy, 3);
        PetCare.Tick(p, T0.AddDays(30));
        Assert.Equal(0, p.Food);
        Assert.Equal(0, p.Joy);
    }

    [Fact]
    public void TiredPetFallsAsleepAndWakesWhenRested()
    {
        var p = PetCare.Adopt(PetKinds.All[0], now: T0);
        PetCare.Tick(p, T0.AddHours(20));
        Assert.True(p.Asleep);
        PetCare.Tick(p, T0.AddHours(25));
        Assert.False(p.Asleep);
        Assert.Equal(100, p.Rest);
    }

    [Fact]
    public void TickIgnoresClockGoingBackwards()
    {
        var p = PetCare.Adopt(PetKinds.All[0], now: T0);
        PetCare.Tick(p, T0.AddHours(-5));
        Assert.Equal(80, p.Food);
    }

    [Fact]
    public void FeedPlayAndStrokeRaiseStatsWithinBounds()
    {
        var p = PetCare.Adopt(PetKinds.All[0], now: T0);
        p.Asleep = true;
        PetCare.Feed(p);
        Assert.False(p.Asleep);
        Assert.Equal(100, p.Food);
        PetCare.Play(p);
        Assert.Equal(100, p.Joy);
        Assert.Equal(70, p.Rest);
        PetCare.Stroke(p);
        Assert.Equal(100, p.Joy);
    }

    [Theory]
    [InlineData(10, 80, 80, false, "Đói bụng")]
    [InlineData(80, 10, 80, false, "Buồn thiu")]
    [InlineData(80, 90, 80, false, "Thích lắm")]
    [InlineData(10, 10, 80, true, "Đang ngủ")]
    public void MoodReflectsStats(double food, double joy, double rest, bool asleep, string mood)
    {
        Assert.Equal(mood, PetCare.Mood(new PetState { Food = food, Joy = joy, Rest = rest, Asleep = asleep }));
    }

    [Fact]
    public void AgeStartsAtDayOne()
    {
        var p = PetCare.Adopt(PetKinds.All[0], now: T0);
        Assert.Equal(1, PetCare.AgeDays(p, T0));
        Assert.Equal(3, PetCare.AgeDays(p, T0.AddDays(2.5)));
    }
}
