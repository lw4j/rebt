using Library.Data;
using Library.Data.Entities;
using Library.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Library.IntegrationTests;

public sealed class SchemaTests(MigratedPostgresFixture fixture) : DatabaseTest(fixture)
{
    private async Task ArrangeAsync(LibraryDataBuilder data)
    {
        await using var db = Postgres.CreateDbContext();
        await data.SaveAsync(db);
    }

    private async Task<string> SaveExpectingFailureAsync(Action<LibraryDbContext> add)
    {
        await using var db = Postgres.CreateDbContext();
        add(db);
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        return Assert.IsType<PostgresException>(ex.InnerException).SqlState;
    }

    private async Task<int> SingleCopyIdAsync()
    {
        await using var db = Postgres.CreateDbContext();
        return await db.BookCopies.Select(c => c.InstanceId).SingleAsync();
    }

    [Fact]
    public async Task RepeatLoansOfSameCopy_AreAllowed()
    {
        await ArrangeAsync(new LibraryDataBuilder()
            .User(1).Book(1)
            .Loan(1, 1, Utc.At(2026, 1, 1), Utc.At(2026, 1, 2))
            .Loan(1, 1, Utc.At(2026, 1, 3)));

        await using var db = Postgres.CreateDbContext();
        Assert.Equal(2, await db.BorrowedBooks.CountAsync());
    }

    // Days of January 2026; null = not returned yet.
    [Theory]
    [InlineData(10, null, 15, null)] // two open loans
    [InlineData(10, null, 1, null)]  // open loan started before an open loan
    [InlineData(10, null, 1, 11)]    // closed loan running into an open loan
    [InlineData(10, 20, 15, null)]   // open loan starting inside a closed loan
    [InlineData(10, 20, 5, 15)]      // partial overlap
    [InlineData(10, 20, 12, 18)]     // nested
    [InlineData(10, 20, 10, 20)]     // identical period
    public async Task OverlappingLoansOfSameCopy_AreRejected(int existingFrom, int? existingTo, int newFrom, int? newTo)
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).User(2).Book(1)
            .Loan(1, 1, Jan(existingFrom), JanOrNull(existingTo)));
        var copyId = await SingleCopyIdAsync();

        var state = await SaveExpectingFailureAsync(db => db.BorrowedBooks.Add(new BorrowedBook
        {
            UserId = 2, InstanceId = copyId, BorrowedAt = Jan(newFrom), ReturnedAt = JanOrNull(newTo),
        }));

        Assert.Equal(PostgresErrorCodes.ExclusionViolation, state);
    }

    [Theory]
    [InlineData(10, 20, 20, 25)]   // borrowed again at the instant it was returned
    [InlineData(10, 20, 20, null)] // open loan starting at the return instant
    [InlineData(10, 20, 1, 10)]    // returned at the instant the next loan starts
    public async Task AdjacentLoansOfSameCopy_AreAllowed(int firstFrom, int? firstTo, int secondFrom, int? secondTo)
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).User(2).Book(1)
            .Loan(1, 1, Jan(firstFrom), JanOrNull(firstTo))
            .Loan(2, 1, Jan(secondFrom), JanOrNull(secondTo)));

        await using var db = Postgres.CreateDbContext();
        Assert.Equal(2, await db.BorrowedBooks.CountAsync());
    }

    [Fact]
    public async Task SimultaneousLoansOfDifferentCopies_AreAllowed()
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).User(2).Book(1, copies: 2)
            .Loan(1, 1, Jan(10))
            .Loan(2, 1, Jan(10), copy: 2));

        await using var db = Postgres.CreateDbContext();
        Assert.Equal(2, await db.BorrowedBooks.CountAsync());
    }

    private static DateTime Jan(int day) => Utc.At(2026, 1, day);

    private static DateTime? JanOrNull(int? day) => day is null ? null : Jan(day.Value);

    [Fact]
    public async Task LoanOfMissingCopy_IsRejected()
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).Book(1));

        var missingCopyId = await SingleCopyIdAsync() + 1;

        var state = await SaveExpectingFailureAsync(db => db.BorrowedBooks.Add(new BorrowedBook
        {
            UserId = 1, InstanceId = missingCopyId, BorrowedAt = Utc.At(2026, 1, 1),
        }));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, state);
    }

    [Theory]
    [InlineData(0)]   // returned at the same instant
    [InlineData(-1)]  // returned before borrowed
    public async Task ReturnNotAfterBorrow_IsRejected(int hoursAfterBorrow)
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).Book(1));
        var copyId = await SingleCopyIdAsync();

        var state = await SaveExpectingFailureAsync(db => db.BorrowedBooks.Add(new BorrowedBook
        {
            UserId = 1, InstanceId = copyId,
            BorrowedAt = Utc.At(2026, 1, 1, 12),
            ReturnedAt = Utc.At(2026, 1, 1, 12).AddHours(hoursAfterBorrow),
        }));

        Assert.Equal(PostgresErrorCodes.CheckViolation, state);
    }

    [Fact]
    public async Task NonPositivePageCount_IsRejected()
    {
        var state = await SaveExpectingFailureAsync(db =>
            db.Books.Add(new Book { Id = 1, Title = "Empty", PageCount = 0 }));

        Assert.Equal(PostgresErrorCodes.CheckViolation, state);
    }

    [Fact]
    public async Task DuplicateEmail_IsRejected()
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1));

        var state = await SaveExpectingFailureAsync(db =>
            db.Users.Add(new User { Id = 2, Name = "Other", Email = "user1@example.com" }));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, state);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public async Task BlankBookTitle_IsRejected(string title)
    {
        var state = await SaveExpectingFailureAsync(db => db.Books.Add(new Book { Id = 1, Title = title, PageCount = 100 }));

        Assert.Equal(PostgresErrorCodes.CheckViolation, state);
    }

    [Theory]
    [InlineData("", "user@example.com")]
    [InlineData("   ", "user@example.com")]
    [InlineData("Name", "")]
    [InlineData("Name", "\t\n")]
    public async Task BlankUserNameOrEmail_IsRejected(string name, string email)
    {
        var state = await SaveExpectingFailureAsync(db => db.Users.Add(new User { Id = 1, Name = name, Email = email }));

        Assert.Equal(PostgresErrorCodes.CheckViolation, state);
    }

    [Fact]
    public async Task DeletingUser_CascadesToLoans()
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).User(2).Book(1, copies: 2)
            .Loan(1, 1, Utc.At(2026, 1, 1))
            .Loan(2, 1, Utc.At(2026, 1, 1), copy: 2));

        await using var db = Postgres.CreateDbContext();
        await db.Users.Where(u => u.Id == 1).ExecuteDeleteAsync();

        Assert.Equal([2], await db.BorrowedBooks.Select(b => b.UserId).ToListAsync());
    }

    [Fact]
    public async Task DeletingBook_CascadesToCopiesAndLoans()
    {
        await ArrangeAsync(new LibraryDataBuilder().User(1).Book(1, copies: 2).Book(2)
            .Loan(1, 1, Utc.At(2026, 1, 1))
            .Loan(1, 2, Utc.At(2026, 1, 1)));

        await using var db = Postgres.CreateDbContext();
        await db.Books.Where(b => b.Id == 1).ExecuteDeleteAsync();

        Assert.Equal([2], await db.BookCopies.Select(c => c.BookId).ToListAsync());
        Assert.Equal([2], await db.BorrowedBooks.Select(b => b.BookCopy.BookId).ToListAsync());
    }

    [Fact]
    public async Task Timestamps_RoundTripAsUtc()
    {
        var borrowedAt = new DateTime(2026, 1, 1, 10, 30, 15, 123, DateTimeKind.Utc);
        await ArrangeAsync(new LibraryDataBuilder().User(1).Book(1).Loan(1, 1, borrowedAt, borrowedAt.AddDays(1)));

        await using var db = Postgres.CreateDbContext();
        var loan = await db.BorrowedBooks.SingleAsync();

        Assert.Equal(borrowedAt, loan.BorrowedAt);
        Assert.Equal(DateTimeKind.Utc, loan.BorrowedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, loan.ReturnedAt!.Value.Kind);
    }
}
