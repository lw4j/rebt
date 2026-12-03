namespace Library.Service.Insights;

public static class QueryValidator
{
    public const int DefaultTop = 10;
    public const int MaxTop = 100;

    /// <summary>
    /// Returns <see cref="DefaultTop"/> when <paramref name="top"/> is considered not set (0),
    /// otherwise validates the range.
    /// </summary>
    public static int NormalizeTop(int top)
    {
        if (top is < 0 or > MaxTop)
        {
            throw new InvalidQueryException($"'top' must be between 1 and {MaxTop} (0 or omitted = default {DefaultTop}).");
        }

        return top == 0 ? DefaultTop : top;
    }

    /// <summary>
    /// Validates the half-open range [<paramref name="from"/>, <paramref name="to"/>); both must be UTC.
    /// </summary>
    public static void ValidateTimeFrame(DateTime from, DateTime to)
    {
        if (from.Kind != DateTimeKind.Utc || to.Kind != DateTimeKind.Utc)
        {
            throw new InvalidQueryException("'from' and 'to' must be UTC.");
        }

        if (from >= to)
        {
            throw new InvalidQueryException("'from' must be earlier than 'to'.");
        }
    }
}
