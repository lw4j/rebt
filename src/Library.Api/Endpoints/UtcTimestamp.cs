using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Library.Api.Endpoints;

/// <summary>
/// Query-string timestamp in ISO-8601 (date, or date and time with optional fraction and offset). Values without an
/// offset are treated as UTC; values with one are converted to UTC. Other formats are rejected, so culture-specific
/// input such as <c>1/2/2026</c> can't be silently misread.
/// </summary>
public readonly record struct UtcTimestamp(DateTime Value)
{
    private static readonly string[] Formats =
    [
        "yyyy-MM-dd",
        "yyyy-MM-dd'T'HH:mmK",
        "yyyy-MM-dd'T'HH:mm:ssK",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK",
    ];

    public static bool TryParse(string? input, IFormatProvider? provider, [MaybeNullWhen(false)] out UtcTimestamp result)
    {
        if (DateTime.TryParseExact(
                input,
                Formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            result = new UtcTimestamp(parsed);
            return true;
        }

        result = default;
        return false;
    }
}
