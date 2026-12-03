namespace Library.Service.Insights;

public interface IInsightsService
{
    /// <summary>
    /// Books ranked by number of loans across all their copies.
    /// </summary>
    /// <param name="top">Number of results; 0 means the default.</param>
    Task<IReadOnlyList<BookBorrowCount>> GetMostBorrowedBooksAsync(int top, CancellationToken cancellationToken);

    /// <summary>
    /// Users ranked by the number of loans with borrow time in [<paramref name="from"/>, <paramref name="to"/>);
    /// ties are ordered by name, then by user id.
    /// </summary>
    /// <param name="top">Number of results; 0 means the default.</param>
    Task<IReadOnlyList<UserBorrowCount>> GetTopBorrowersAsync(
        DateTime from, DateTime to, int top, CancellationToken cancellationToken);

    /// <summary>
    /// Reading pace based on the user's latest returned loan of the book (loans shorter than a day count as one day).
    /// </summary>
    /// <exception cref="NotFoundException">
    /// The user has no returned loan of the book (including when the user or book does not exist).
    /// </exception>
    Task<ReadingPace> GetReadingPaceAsync(int userId, int bookId, CancellationToken cancellationToken);

    /// <summary>
    /// Other books borrowed by users who borrowed <paramref name="bookId"/>, ranked by how many times those users borrowed them.
    /// </summary>
    /// <param name="top">Number of results; 0 means the default.</param>
    /// <exception cref="NotFoundException">
    /// No other books were borrowed by the book's borrowers (including when the book does not exist).
    /// </exception>
    Task<IReadOnlyList<CoBorrowedBookCount>> GetAlsoBorrowedBooksAsync(int bookId, int top, CancellationToken cancellationToken);
}
