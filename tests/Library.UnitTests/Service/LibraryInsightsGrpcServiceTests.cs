using Google.Protobuf.WellKnownTypes;
using Library.Contracts.V1;
using Library.Service.Grpc;
using Library.Service.Insights;
using Moq;

namespace Library.UnitTests.Service;

public class LibraryInsightsGrpcServiceTests
{
    private readonly Mock<IInsightsService> _insights = new();
    private readonly LibraryInsightsGrpcService _service;

    public LibraryInsightsGrpcServiceTests()
    {
        _service = new LibraryInsightsGrpcService(_insights.Object);
    }

    /// Test that the gRPC service correctly maps domain models to protobuf messages.
    [Fact]
    public async Task GetMostBorrowedBooks_MapsBooks()
    {
        _insights.Setup(s => s.GetMostBorrowedBooksAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Library.Service.Insights.BookBorrowCount(3, "1984", 7)]);

        var response = await _service.GetMostBorrowedBooks(
            new GetMostBorrowedBooksRequest { Top = 5 }, new TestServerCallContext());

        var book = Assert.Single(response.Books);
        Assert.Equal((3, "1984", 7), (book.BookId, book.Title, book.BorrowCount));
    }

    // Test the grpc timestamps are mapped to domain-used UTC DateTime values,
    // and that the service passes them to the domain service correctly.
    [Fact]
    public async Task GetTopBorrowers_PassesUtcTimeFrame()
    {
        var from = Utc.At(2026, 1, 1);
        var to = Utc.At(2026, 2, 1);
        _insights.Setup(s => s.GetTopBorrowersAsync(from, to, 0, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Library.Service.Insights.UserBorrowCount(1, "Alice", "alice@example.com", 4)]);

        var response = await _service.GetTopBorrowers(
            new GetTopBorrowersRequest { From = Timestamp.FromDateTime(from), To = Timestamp.FromDateTime(to) },
            new TestServerCallContext());

        var borrower = Assert.Single(response.Borrowers);
        Assert.Equal(
            (1, "Alice", "alice@example.com", 4),
            (borrower.UserId, borrower.Name, borrower.Email, borrower.BorrowCount));
    }

    [Fact]
    public async Task GetTopBorrowers_Throws_WhenTimeFrameMissing()
    {
        await Assert.ThrowsAsync<InvalidQueryException>(() => _service.GetTopBorrowers(
            new GetTopBorrowersRequest { From = Timestamp.FromDateTime(Utc.At(2026, 1, 1)) },
            new TestServerCallContext()));

        _insights.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetReadingPace_MapsResult()
    {
        _insights.Setup(s => s.GetReadingPaceAsync(1, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadingPace(1, 2, 127));

        var response = await _service.GetReadingPace(
            new GetReadingPaceRequest { UserId = 1, BookId = 2 }, new TestServerCallContext());

        Assert.Equal((1, 2, 127d), (response.UserId, response.BookId, response.PagesPerDay));
    }

    [Fact]
    public async Task GetAlsoBorrowedBooks_MapsBooks()
    {
        _insights.Setup(s => s.GetAlsoBorrowedBooksAsync(1, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Library.Service.Insights.CoBorrowedBookCount(3, "1984", 4)]);

        var response = await _service.GetAlsoBorrowedBooks(
            new GetAlsoBorrowedBooksRequest { BookId = 1, Top = 3 }, new TestServerCallContext());

        var book = Assert.Single(response.Books);
        Assert.Equal((3, "1984", 4), (book.BookId, book.Title, book.BorrowCount));
    }
}
