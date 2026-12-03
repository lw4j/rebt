using Library.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Service.Insights;

public sealed class InsightsService(LibraryDbContext db) : IInsightsService
{
    public async Task<IReadOnlyList<BookBorrowCount>> GetMostBorrowedBooksAsync(
        int top, CancellationToken cancellationToken)
    {
        top = QueryValidator.NormalizeTop(top);

        return await db.BorrowedBooks
            .GroupBy(b => new { b.BookCopy.BookId, b.BookCopy.Book.Title })
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key.BookId)
            .Take(top)
            .Select(g => new BookBorrowCount(g.Key.BookId, g.Key.Title, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserBorrowCount>> GetTopBorrowersAsync(
        DateTime from, DateTime to, int top, CancellationToken cancellationToken)
    {
        QueryValidator.ValidateTimeFrame(from, to);
        top = QueryValidator.NormalizeTop(top);

        return await db.BorrowedBooks
            .Where(b => b.BorrowedAt >= from && b.BorrowedAt < to)
            .GroupBy(b => new { b.UserId, b.User.Name, b.User.Email })
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key.Name)
            .ThenBy(g => g.Key.UserId)
            .Take(top)
            .Select(g => new UserBorrowCount(g.Key.UserId, g.Key.Name, g.Key.Email, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<ReadingPace> GetReadingPaceAsync(int userId, int bookId, CancellationToken cancellationToken)
    {
        // An unknown user or book simply has no returned loan(as well as known but not yet returned),
        // so no separate existence checks are needed.
        var loan = await db.BorrowedBooks
                       .Where(b => b.UserId == userId && b.BookCopy.BookId == bookId && b.ReturnedAt != null)
                       .OrderByDescending(b => b.BorrowedAt)
                       .ThenByDescending(b => b.BorrowEventId) // two copies borrowed at the same instant
                       .Select(b => new { b.BorrowedAt, ReturnedAt = b.ReturnedAt!.Value, b.BookCopy.Book.PageCount })
                       .FirstOrDefaultAsync(cancellationToken)
                   ?? throw new NotFoundException($"User {userId} has no returned loan of book {bookId}.");

        var pagesPerDay = ReadingPaceCalculator.PagesPerDay(loan.PageCount, loan.BorrowedAt, loan.ReturnedAt);
        return new ReadingPace(userId, bookId, pagesPerDay);
    }

    public async Task<IReadOnlyList<CoBorrowedBookCount>> GetAlsoBorrowedBooksAsync(
        int bookId, int top, CancellationToken cancellationToken)
    {
        top = QueryValidator.NormalizeTop(top);

        // One statement, so the result comes from a single consistent snapshot. An unknown book simply has
        // no co-borrowed books, so no separate existence check is needed.
        // If the known book has no co-borrowed books, the result is empty, so a NotFoundException is fine.
        var books = await db.BorrowedBooks
            .Where(b => b.BookCopy.BookId != bookId
                        && db.BorrowedBooks.Any(t => t.UserId == b.UserId && t.BookCopy.BookId == bookId))
            .GroupBy(b => new { b.BookCopy.BookId, b.BookCopy.Book.Title })
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key.BookId)
            .Take(top)
            .Select(g => new CoBorrowedBookCount(g.Key.BookId, g.Key.Title, g.Count()))
            .ToListAsync(cancellationToken);

        return books.Count > 0
            ? books
            : throw new NotFoundException($"No other books were borrowed by borrowers of book {bookId}.");
    }
}
