using CococreamDock.Core.Lunar;

namespace CococreamDock.Core.Tests;

public class VietnameseLunarTests
{
    [Theory]
    [InlineData(2024, 2, 10, 2024)]
    [InlineData(2025, 1, 29, 2025)]
    [InlineData(2026, 2, 17, 2026)]
    [InlineData(2027, 2, 6, 2027)]
    public void TetIsFirstDayOfFirstMonth(int y, int m, int d, int lunarYear)
    {
        Assert.Equal(new LunarDate(1, 1, lunarYear, false), VietnameseLunar.FromSolar(d, m, y));
    }

    [Fact]
    public void DayBeforeTetIsEndOfTwelfthMonthOfPreviousYear()
    {
        var r = VietnameseLunar.FromSolar(16, 2, 2026);
        Assert.Equal((12, 2025), (r.Month, r.Year));
        Assert.True(r.Day is 29 or 30);
    }

    [Fact]
    public void LeapSecondMonthOf2023()
    {
        // Năm Quý Mão có tháng 2 nhuận, bắt đầu 22/3/2023.
        Assert.Equal(new LunarDate(1, 2, 2023, true), VietnameseLunar.FromSolar(22, 3, 2023));
        Assert.Equal(new LunarDate(1, 2, 2023, false), VietnameseLunar.FromSolar(20, 2, 2023));
    }

    [Fact]
    public void YearWhereVietnamDiffersFromChina()
    {
        // Tết 1985: Việt Nam 21/1, Trung Quốc 20/2 vì lệch múi giờ.
        Assert.Equal(new LunarDate(1, 1, 1985, false), VietnameseLunar.FromSolar(21, 1, 1985));
    }

    [Fact]
    public void MidAutumn2026()
    {
        Assert.Equal(new LunarDate(15, 8, 2026, false), VietnameseLunar.FromSolar(25, 9, 2026));
    }
}
