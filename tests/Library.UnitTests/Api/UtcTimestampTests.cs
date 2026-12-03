using Library.Api.Endpoints;

namespace Library.UnitTests.Api;

public class UtcTimestampTests
{
    [Theory]
    [InlineData("2026-01-01", "2026-01-01T00:00:00Z")]
    [InlineData("2026-01-01T10:30:00", "2026-01-01T10:30:00Z")]
    [InlineData("2026-01-01T10:30:00Z", "2026-01-01T10:30:00Z")]
    [InlineData("2026-01-01T12:30:00+02:00", "2026-01-01T10:30:00Z")]
    [InlineData("2026-01-01T10:30Z", "2026-01-01T10:30:00Z")]
    [InlineData("2026-01-01T10:30:00.25Z", "2026-01-01T10:30:00.25Z")]
    public void TryParse_ReturnsUtc(string input, string expectedUtc)
    {
        Assert.True(UtcTimestamp.TryParse(input, null, out var result));

        Assert.Equal(DateTimeKind.Utc, result.Value.Kind);
        Assert.Equal(DateTime.Parse(expectedUtc).ToUniversalTime(), result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-date")]
    [InlineData("10:00")]                 // time only
    [InlineData("1/2/2026")]              // culture-specific date
    [InlineData("2026-01-01 10:30:00")]   // space instead of 'T'
    [InlineData("2026-13-01")]            // invalid month
    public void TryParse_Fails_ForInvalidInput(string? input)
    {
        Assert.False(UtcTimestamp.TryParse(input, null, out _));
    }
}
