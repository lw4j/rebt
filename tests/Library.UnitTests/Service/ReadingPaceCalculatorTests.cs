using Library.Service.Insights;

namespace Library.UnitTests.Service;

public class ReadingPaceCalculatorTests
{
    [Theory]
    [InlineData(300, 3, 100.0)]
    [InlineData(635, 5, 127.0)]
    [InlineData(100, 4, 25.0)]
    public void PagesPerDay_DividesPagesByWholeDays(int pages, int days, double expected)
    {
        var borrowed = Utc.At(2026, 1, 1, 10);

        var pace = ReadingPaceCalculator.PagesPerDay(pages, borrowed, borrowed.AddDays(days));

        Assert.Equal(expected, pace, precision: 10);
    }

    [Fact]
    public void PagesPerDay_UsesFractionalDays_AboveOneDay()
    {
        var borrowed = Utc.At(2026, 1, 1, 0);

        var pace = ReadingPaceCalculator.PagesPerDay(150, borrowed, borrowed.AddHours(36));

        Assert.Equal(100.0, pace, precision: 10);
    }

    [Theory]
    [InlineData(12 * 60)] // returned the same day
    [InlineData(1)]       // returned a minute later
    [InlineData(24 * 60)] // exactly one day
    public void PagesPerDay_CountsLoansShorterThanADayAsOneDay(int minutes)
    {
        var borrowed = Utc.At(2026, 1, 1, 10);

        var pace = ReadingPaceCalculator.PagesPerDay(120, borrowed, borrowed.AddMinutes(minutes));

        Assert.Equal(120.0, pace, precision: 10);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PagesPerDay_Throws_WhenReturnIsNotAfterBorrow(int offsetHours)
    {
        var borrowed = Utc.At(2026, 1, 1, 10);

        Assert.Throws<ArgumentException>(() =>
            ReadingPaceCalculator.PagesPerDay(100, borrowed, borrowed.AddHours(offsetHours)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void PagesPerDay_Throws_WhenPageCountIsNotPositive(int pageCount)
    {
        var borrowed = Utc.At(2026, 1, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ReadingPaceCalculator.PagesPerDay(pageCount, borrowed, borrowed.AddDays(1)));
    }
}
