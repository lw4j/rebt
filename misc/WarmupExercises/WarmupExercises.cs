using System.Globalization;

namespace WarmupExercises;

/// <summary>
/// Contains implementation for the warmup exercises mentioned in the test assignment.
/// </summary>
public static class WarmupExercises
{
    /// <summary>
    /// Checks if a number is 2^x.
    /// </summary>
    public static bool IsPowerOfTwo(ulong number)
    {
        return number > 0 && (number & (number - 1)) == 0;
    }

    /// <summary>
    /// Takes a book title as input and returns it reversed
    /// (Example: "Moby Dick" → "kciD yboM").
    /// Reverses by grapheme cluster, so surrogate pairs, emoji sequences and combining marks stay intact.
    /// The title is used as is, whitespace included.
    /// 
    /// Passing empty or null titles will throw an <see cref="ArgumentException"/>,
    /// titles containing whitespace only are considered empty.
    ///
    /// Passing titles longer than 1000 characters will throw an <see cref="ArgumentException"/>.
    /// </summary>
    public static string ReverseBookTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null, empty or contain only whitespace.", nameof(title)); 
        }

        if (title.Length > 1000)
        {
            throw new ArgumentException("Title cannot be longer than 1000 characters.", nameof(title));
        }

        // Writes each grapheme cluster, front to back, into the result buffer from the end backwards.
        return string.Create(title.Length, title, static (destination, source) =>
        {
            var remaining = source.AsSpan();
            var position = destination.Length;
            while (!remaining.IsEmpty)
            {
                var length = StringInfo.GetNextTextElementLength(remaining);
                position -= length;
                remaining[..length].CopyTo(destination[position..]);
                remaining = remaining[length..];
            }
        });
    }

    /// <summary>
    /// Repeats a given book title specified number of times given as a positive number <paramref name="repeatCount"/>.
    /// 
    /// Passing empty or null titles will throw an <see cref="ArgumentException"/>,
    /// titles containing whitespace only are considered empty.
    /// 
    /// If the resulting title gets longer than 1000 characters an <see cref="ArgumentException"/> will be thrown.
    /// </summary>
    public static string ReplicateBookTitle(string title, int repeatCount)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null, empty or contain only whitespace.", nameof(title)); 
        }
        
        if (repeatCount <= 0)
        {
            throw new ArgumentException("Repeat count must be greater than zero.", nameof(repeatCount));
        }

        if ((long)title.Length * repeatCount > 1000)
        {
            throw new ArgumentException("Resulting title cannot be longer than 1000 characters.", nameof(title));
        }

        return string.Create(title.Length * repeatCount, title, static (destination, source) =>
        {
            for (var position = 0; position < destination.Length; position += source.Length)
            {
                source.AsSpan().CopyTo(destination[position..]);
            }
        });
    }

    /// <summary>
    /// Prints all odd numbers from 0 to 100 to the console.
    /// </summary>
    public static void PrintOddNumbersFrom0To100()
    {
        PrintOddNumbers(0, 100);     
    }    
    
    /// <summary>
    /// Prints all odd numbers in the range A to B to the console(B inclusive), where A &lt;= B.
    /// </summary>
    private static void PrintOddNumbers(int a, int b)
    {
        for (var i = (a | 1); i <= b; i += 2)
        {
            Console.WriteLine(i);
        }
    }    
    
}