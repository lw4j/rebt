using Library.Service.Insights;

namespace Library.UnitTests.Service;

public class QueryValidatorTests
{
    [Fact]
    public void NormalizeTop_ReturnsDefault_WhenNotSet()
    {
        Assert.Equal(QueryValidator.DefaultTop, QueryValidator.NormalizeTop(0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(QueryValidator.MaxTop)]
    public void NormalizeTop_ReturnsValue_WhenInRange(int top)
    {
        Assert.Equal(top, QueryValidator.NormalizeTop(top));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(QueryValidator.MaxTop + 1)]
    public void NormalizeTop_Throws_WhenOutOfRange(int top)
    {
        Assert.Throws<InvalidQueryException>(() => QueryValidator.NormalizeTop(top));
    }

    [Fact]
    public void ValidateTimeFrame_Accepts_WhenFromIsBeforeTo()
    {
        QueryValidator.ValidateTimeFrame(Utc.At(2026, 1, 1), Utc.At(2026, 2, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateTimeFrame_Throws_WhenFromIsNotBeforeTo(int toOffsetDays)
    {
        var from = Utc.At(2026, 1, 1);

        Assert.Throws<InvalidQueryException>(() => QueryValidator.ValidateTimeFrame(from, from.AddDays(toOffsetDays)));
    }

    [Fact]
    public void ValidateTimeFrame_Throws_WhenNotUtc()
    {
        var local = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local);

        Assert.Throws<InvalidQueryException>(() => QueryValidator.ValidateTimeFrame(local, Utc.At(2026, 2, 1)));
    }
}
