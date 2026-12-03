using Library.Service.Insights;
using Library.Testing;

namespace Library.IntegrationTests;

public sealed class InsightsServiceTests(MigratedPostgresFixture fixture) : DatabaseTest(fixture)
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private async Task<T> QueryAsync<T>(Func<InsightsService, Task<T>> query)
    {
        await using var db = Postgres.CreateDbContext();
        return await query(new InsightsService(db));
    }

    private async Task ArrangeAsync(LibraryDataBuilder data)
    {
        await using var db = Postgres.CreateDbContext();
        await data.SaveAsync(db);
    }

    // ---- Most borrowed books ----

    [Fact]
    public async Task MostBorrowed_SumsLoansAcrossCopies_OrderedByCountThenBookId()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).User(2)
            .Book(1, "A").Book(2, "B", copies: 2).Book(3, "C")
            .Loan(1, 1, Utc.At(2026, 1, 1))
            .Loan(1, 2, Utc.At(2026, 1, 2), copy: 1)
            .Loan(2, 2, Utc.At(2026, 1, 3), copy: 2)    // other copy of B counts towards B
            .Loan(1, 3, Utc.At(2026, 1, 4)));

        var result = await QueryAsync(s => s.GetMostBorrowedBooksAsync(0, Ct));

        Assert.Equal(
            [
                new BookBorrowCount(2, "B", 2),
                new BookBorrowCount(1, "A", 1),
                new BookBorrowCount(3, "C", 1),
            ],
            result);
    }

    [Fact]
    public async Task MostBorrowed_IncludesOngoingLoans_AndRespectsTop()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1)
            .Book(1).Book(2)
            .Loan(1, 1, Utc.At(2026, 1, 1))
            .Loan(1, 2, Utc.At(2026, 1, 1), Utc.At(2026, 1, 2)));

        var result = await QueryAsync(s => s.GetMostBorrowedBooksAsync(1, Ct));

        Assert.Equal([new BookBorrowCount(1, "Book 1", 1)], result);
    }

    [Fact]
    public async Task MostBorrowed_EmptyDatabase_ReturnsEmpty()
    {
        var result = await QueryAsync(s => s.GetMostBorrowedBooksAsync(0, Ct));

        Assert.Empty(result);
    }

    // ---- Top limit (proto: defaults to 10 when not set, max is 100) ----

    public enum TopQuery { MostBorrowed, TopBorrowers, AlsoBorrowed }

    private static async Task<int> CountAsync(InsightsService s, TopQuery query, int top) => query switch
    {
        TopQuery.MostBorrowed => (await s.GetMostBorrowedBooksAsync(top, Ct)).Count,
        TopQuery.TopBorrowers => (await s.GetTopBorrowersAsync(Utc.At(2026, 1, 1), Utc.At(2026, 2, 1), top, Ct)).Count,
        TopQuery.AlsoBorrowed => (await s.GetAlsoBorrowedBooksAsync(1, top, Ct)).Count,
        _ => throw new ArgumentOutOfRangeException(nameof(query)),
    };

    /// <summary>
    /// 12 users each borrow book 1 and one other book: 13 ranked books, 12 ranked users, 12 books related to book 1.
    /// </summary>
    private Task ArrangeMoreThanDefaultTopAsync()
    {
        var data = new LibraryDataBuilder().Book(1);
        for (var i = 1; i <= 12; i++)
        {
            data.User(i).Book(i + 1)
                .Loan(i, 1, Utc.At(2026, 1, i), Utc.At(2026, 1, i, 6))
                .Loan(i, i + 1, Utc.At(2026, 1, i, 12));
        }

        return ArrangeAsync(data);
    }

    [Theory]
    [InlineData(TopQuery.MostBorrowed, 0, QueryValidator.DefaultTop)]
    [InlineData(TopQuery.TopBorrowers, 0, QueryValidator.DefaultTop)]
    [InlineData(TopQuery.AlsoBorrowed, 0, QueryValidator.DefaultTop)]
    [InlineData(TopQuery.MostBorrowed, 11, 11)]
    [InlineData(TopQuery.TopBorrowers, 11, 11)]
    [InlineData(TopQuery.AlsoBorrowed, 11, 11)]
    [InlineData(TopQuery.MostBorrowed, QueryValidator.MaxTop, 13)]
    [InlineData(TopQuery.TopBorrowers, QueryValidator.MaxTop, 12)]
    [InlineData(TopQuery.AlsoBorrowed, QueryValidator.MaxTop, 12)]
    public async Task Top_DefaultsToTen_AndAcceptsUpToMax(TopQuery query, int top, int expectedCount)
    {
        await ArrangeMoreThanDefaultTopAsync();

        var count = await QueryAsync(s => CountAsync(s, query, top));

        Assert.Equal(expectedCount, count);
    }

    [Theory]
    [InlineData(TopQuery.MostBorrowed, -1)]
    [InlineData(TopQuery.TopBorrowers, -1)]
    [InlineData(TopQuery.AlsoBorrowed, -1)]
    [InlineData(TopQuery.MostBorrowed, QueryValidator.MaxTop + 1)]
    [InlineData(TopQuery.TopBorrowers, QueryValidator.MaxTop + 1)]
    [InlineData(TopQuery.AlsoBorrowed, QueryValidator.MaxTop + 1)]
    public async Task Top_OutOfRange_Throws(TopQuery query, int top)
    {
        await ArrangeMoreThanDefaultTopAsync();

        await Assert.ThrowsAsync<InvalidQueryException>(() => QueryAsync(s => CountAsync(s, query, top)));
    }

    // ---- Top borrowers ----

    [Fact]
    public async Task TopBorrowers_CountsLoansInHalfOpenRange_TiesByNameThenUserId()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1, "Ben").User(2, "Ann").User(3, "Cid").User(4, "Ann")
            .Book(1, copies: 4)
            .Loan(3, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 2))           // inclusive lower bound
            .Loan(3, 1, Utc.At(2026, 1, 5), Utc.At(2026, 1, 6), copy: 2)
            .Loan(2, 1, Utc.At(2026, 1, 10))
            .Loan(1, 1, Utc.At(2026, 1, 11), copy: 3)
            .Loan(1, 1, Utc.At(2026, 2, 1), copy: 2)                       // exclusive upper bound
            .Loan(2, 1, Utc.At(2025, 12, 31, 23), Utc.At(2026, 1, 1), copy: 2)
            .Loan(4, 1, Utc.At(2026, 1, 20), copy: 4));

        var result = await QueryAsync(s => s.GetTopBorrowersAsync(Utc.At(2026, 1, 1), Utc.At(2026, 2, 1), 0, Ct));

        Assert.Equal(
            [
                new UserBorrowCount(3, "Cid", "user3@example.com", 2),
                new UserBorrowCount(2, "Ann", "user2@example.com", 1),
                new UserBorrowCount(4, "Ann", "user4@example.com", 1),
                new UserBorrowCount(1, "Ben", "user1@example.com", 1),
            ],
            result);
    }

    [Fact]
    public async Task TopBorrowers_RespectsTop()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).User(2)
            .Book(1)
            .Loan(1, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 2))
            .Loan(2, 1, Utc.At(2026, 1, 2)));

        var result = await QueryAsync(s => s.GetTopBorrowersAsync(Utc.At(2026, 1, 1), Utc.At(2026, 2, 1), 1, Ct));

        Assert.Single(result);
    }

    [Fact]
    public async Task TopBorrowers_InvalidRange_Throws()
    {
        await Assert.ThrowsAsync<InvalidQueryException>(() =>
            QueryAsync(s => s.GetTopBorrowersAsync(Utc.At(2026, 2, 1), Utc.At(2026, 1, 1), 0, Ct)));
    }

    // ---- Reading pace ----

    [Fact]
    public async Task ReadingPace_UsesLatestReturnedLoan_IgnoringOngoingAndOtherUsers()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).User(2)
            .Book(1, "Long Book", pageCount: 300, copies: 2)
            .Loan(1, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 31))         // older: 10 pages/day
            .Loan(1, 1, Utc.At(2026, 3, 1), Utc.At(2026, 3, 4))          // latest returned: 100 pages/day
            .Loan(1, 1, Utc.At(2026, 4, 1), copy: 2)               // ongoing, ignored
            .Loan(2, 1, Utc.At(2026, 5, 1), Utc.At(2026, 5, 2)));

        var result = await QueryAsync(s => s.GetReadingPaceAsync(1, 1, Ct));

        Assert.Equal(new ReadingPace(1, 1, 100), result);
    }

    [Fact]
    public async Task ReadingPace_SameDayReturn_CountsAsOneDay()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1)
            .Book(1, pageCount: 120)
            .Loan(1, 1, Utc.At(2026, 1, 1, 9), Utc.At(2026, 1, 1, 9).AddMinutes(30)));

        var result = await QueryAsync(s => s.GetReadingPaceAsync(1, 1, Ct));

        Assert.Equal(120, result.PagesPerDay, 6);
    }

    [Fact]
    public async Task ReadingPace_SameBorrowInstant_UsesLatestRecordedLoan()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1)
            .Book(1, pageCount: 300, copies: 2)
            .Loan(1, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 4))             // 100 pages/day
            .Loan(1, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 31), copy: 2)); // recorded later: 10 pages/day

        var result = await QueryAsync(s => s.GetReadingPaceAsync(1, 1, Ct));

        Assert.Equal(10, result.PagesPerDay, 6);
    }

    [Theory]
    [InlineData(1, 1)]  // only an ongoing loan
    [InlineData(1, 2)]  // never borrowed by the user (returned by someone else)
    [InlineData(99, 2)] // unknown user
    [InlineData(1, 99)] // unknown book
    public async Task ReadingPace_NoReturnedLoan_ThrowsNotFound(int userId, int bookId)
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).User(2)
            .Book(1).Book(2)
            .Loan(1, 1, Utc.At(2026, 1, 1))
            .Loan(2, 2, Utc.At(2026, 1, 1), Utc.At(2026, 1, 2)));

        await Assert.ThrowsAsync<NotFoundException>(() => QueryAsync(s => s.GetReadingPaceAsync(userId, bookId, Ct)));
    }

    // ---- Also borrowed ----

    [Fact]
    public async Task AlsoBorrowed_RanksOtherBooksByTotalLoansOfCoBorrowers()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).User(2).User(3)
            .Book(1, "Target").Book(2, "Popular", copies: 2).Book(3, "Niche").Book(4, "Unrelated")
            .Loan(1, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 2))
            .Loan(2, 1, Utc.At(2026, 1, 2), Utc.At(2026, 1, 3))
            .Loan(1, 1, Utc.At(2026, 1, 9))                 // repeat loan of the target: no effect
            .Loan(1, 2, Utc.At(2026, 1, 3), Utc.At(2026, 1, 4))
            .Loan(1, 2, Utc.At(2026, 1, 4), copy: 2)  // different copy, same book
            .Loan(2, 2, Utc.At(2026, 1, 5))
            .Loan(2, 3, Utc.At(2026, 1, 6))
            .Loan(3, 4, Utc.At(2026, 1, 7)));               // user 3 never borrowed the target

        var result = await QueryAsync(s => s.GetAlsoBorrowedBooksAsync(1, 0, Ct));

        Assert.Equal([new CoBorrowedBookCount(2, "Popular", 3), new CoBorrowedBookCount(3, "Niche", 1)], result);
    }

    [Fact]
    public async Task AlsoBorrowed_TiesByBookId_AndRespectsTop()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1)
            .Book(1).Book(2).Book(3)
            .Loan(1, 1, Utc.At(2026, 1, 1))
            .Loan(1, 3, Utc.At(2026, 1, 2))
            .Loan(1, 2, Utc.At(2026, 1, 3)));

        var result = await QueryAsync(s => s.GetAlsoBorrowedBooksAsync(1, 1, Ct));

        Assert.Equal([new CoBorrowedBookCount(2, "Book 2", 1)], result);
    }

    [Theory]
    [InlineData(1)]  // never borrowed
    [InlineData(3)]  // its borrower borrowed nothing else
    [InlineData(42)] // unknown book
    public async Task AlsoBorrowed_NothingCoBorrowed_ThrowsNotFound(int bookId)
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).User(2)
            .Book(1).Book(2).Book(3)
            .Loan(1, 2, Utc.At(2026, 1, 1))
            .Loan(2, 3, Utc.At(2026, 1, 1)));

        await Assert.ThrowsAsync<NotFoundException>(() => QueryAsync(s => s.GetAlsoBorrowedBooksAsync(bookId, 0, Ct)));
    }
}
