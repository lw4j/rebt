namespace Library.Service.Insights;

public static class ReadingPaceCalculator
{
    /// <summary>
    /// Loans shorter than this count as this long, so a quick return (e.g. minutes later) cannot produce
    /// an absurd pace; the pace is therefore never higher than the page count.
    /// </summary>
    private static readonly TimeSpan MinimumReadingTime = TimeSpan.FromDays(1);

    /// <summary>
    /// Pages read per day, assuming the whole book was read continuously between borrowing and returning it.
    /// Loans shorter than one day count as one day.
    /// </summary>
    public static double PagesPerDay(int pageCount, DateTime borrowedAt, DateTime returnedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageCount);

        var duration = returnedAt - borrowedAt;
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentException("Return time must be later than borrow time.", nameof(returnedAt));
        }

        var readingTime = duration < MinimumReadingTime ? MinimumReadingTime : duration;
        return pageCount / readingTime.TotalDays;
    }
}
