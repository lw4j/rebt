using Xunit;

namespace WarmupExercises.Tests;

public class WarmupExercisesTests
{
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(4UL)]
    [InlineData(1024UL)]
    [InlineData(1UL << 63)]
    public void IsPowerOfTwo_ReturnsTrue_ForPowersOfTwo(ulong number)
    {
        Assert.True(WarmupExercises.IsPowerOfTwo(number));
    }

    [Theory]
    [InlineData(0UL)]
    [InlineData(3UL)]
    [InlineData(5UL)]
    [InlineData(100UL)]
    [InlineData(ulong.MaxValue)]
    public void IsPowerOfTwo_ReturnsFalse_ForNonPowersOfTwo(ulong number)
    {
        Assert.False(WarmupExercises.IsPowerOfTwo(number));
    }

    [Theory]
    [InlineData("Moby Dick", "kciD yboM")]
    [InlineData("A", "A")]
    [InlineData("a b c", "c b a")]
    public void ReverseBookTitle_ReversesWordsAndCharacters(string title, string expected)
    {
        Assert.Equal(expected, WarmupExercises.ReverseBookTitle(title));
    }

    [Fact]
    public void ReverseBookTitle_KeepsWhitespaceAsIs()
    {
        var result = WarmupExercises.ReverseBookTitle(" Moby  Dick\t");

        Assert.Equal("\tkciD  yboM ", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReverseBookTitle_Throws_ForNullOrEmptyOrWhitespace(string? title)
    {
        Assert.Throws<ArgumentException>(() => WarmupExercises.ReverseBookTitle(title!));
    }

    [Fact]
    public void ReverseBookTitle_Throws_WhenLongerThan1000Characters()
    {
        var title = new string('a', 1001);

        Assert.Throws<ArgumentException>(() => WarmupExercises.ReverseBookTitle(title));
    }

    [Fact]
    public void ReverseBookTitle_HandlesSurrogatePairsAndGraphemeClusters()
    {
        // "👍🏽" is a grapheme cluster (emoji + skin tone modifier) made of two surrogate pairs,
        // it should remain intact and not be split apart when reversed.
        var result = WarmupExercises.ReverseBookTitle("abc 👍🏽");

        Assert.Equal("👍🏽 cba", result);
    }

    [Fact]
    public void ReverseBookTitle_KeepsCombiningAccentOnItsBaseCharacter()
    {
        // The combining acute accent (U+0301) belongs to the preceding space, not to the following "b",
        // so it must stay with the space when reversed.
        var result = WarmupExercises.ReverseBookTitle("a \u0301b");

        Assert.Equal("b \u0301a", result);
    }

    [Theory]
    [InlineData("Read", 3, "ReadReadRead")]
    [InlineData("ab", 3, "ababab")]
    [InlineData("x", 1, "x")]
    public void ReplicateBookTitle_RepeatsTitleGivenCount(string title, int repeatCount, string expected)
    {
        Assert.Equal(expected, WarmupExercises.ReplicateBookTitle(title, repeatCount));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReplicateBookTitle_Throws_ForNullOrEmptyOrWhitespaceTitle(string? title)
    {
        Assert.Throws<ArgumentException>(() => WarmupExercises.ReplicateBookTitle(title!, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ReplicateBookTitle_Throws_WhenRepeatCountIsNotPositive(int repeatCount)
    {
        Assert.Throws<ArgumentException>(() => WarmupExercises.ReplicateBookTitle("title", repeatCount));
    }

    [Fact]
    public void ReplicateBookTitle_Throws_WhenResultLongerThan1000Characters()
    {
        var title = new string('a', 101);

        Assert.Throws<ArgumentException>(() => WarmupExercises.ReplicateBookTitle(title, 10));
    }

    [Fact]
    public void ReplicateBookTitle_Throws_WhenLengthTimesRepeatCountWouldOverflowInt32()
    {
        // title.Length * repeatCount = 50000 * 50000 would overflow a 32-bit int and
        // wrap to a negative number, incorrectly passing the "> 1000" guard if computed
        // using unchecked 32-bit int arithmetic. Verify that the implementation handles this.
        var title = new string('a', 50000);

        Assert.Throws<ArgumentException>(() => WarmupExercises.ReplicateBookTitle(title, 50000));
    }

    [Fact]
    public void PrintOddNumbersFrom0To100_WritesOnlyOddNumbersInRange()
    {
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            WarmupExercises.PrintOddNumbersFrom0To100();
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        var lines = writer.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(int.Parse)
            .ToList();

        Assert.Equal(Enumerable.Range(0, 50).Select(i => i * 2 + 1), lines);
    }
}
