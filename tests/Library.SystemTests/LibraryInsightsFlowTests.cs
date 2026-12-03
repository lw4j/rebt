using System.Net;
using System.Net.Http.Json;

namespace Library.SystemTests;

/// <summary>
/// End-to-end user flows against the demo data set seeded by the provisioning job (see DemoData.cs).
/// </summary>
[Collection(SystemCollection.Name)]
[Trait("Category", "System")]
public sealed class LibraryInsightsFlowTests(LibraryStackFixture stack)
{
    private readonly HttpClient _client = stack.Client;

    [Fact]
    public async Task Librarian_FindsMostBorrowedBooks_CountingAllCopies()
    {
        var books = await _client.GetFromJsonAsync<Book[]>("/api/books/most-borrowed?top=2");

        Assert.Equal([new Book(3, "1984", 6), new Book(1, "Moby Dick", 5)], books!);
    }

    [Fact]
    public async Task Librarian_FindsTopBorrowersOfJanuary_InAnyTimeZone()
    {
        // 2026-01-01T01:00+01:00 is midnight UTC: the same window as [2026-01-01Z, 2026-02-01Z).
        var borrowers = await _client.GetFromJsonAsync<Borrower[]>(
            "/api/users/top-borrowers?from=2026-01-01T01:00:00%2B01:00&to=2026-02-01T00:00:00Z&top=3");

        Assert.Equal(
            [
                new Borrower(1, "Alice Johnson", "alice@example.com", 4),
                new Borrower(2, "Bob Smith", "bob@example.com", 3),
                new Borrower(3, "Carol White", "carol@example.com", 3),
            ],
            borrowers!);
    }

    [Fact]
    public async Task Reader_GetsReadingPaceOfLatestReturnedLoan()
    {
        var pace = await _client.GetFromJsonAsync<ReadingPace>("/api/users/1/books/1/reading-pace");

        Assert.Equal(new ReadingPace(1, 1, 127), pace);
    }

    [Fact]
    public async Task Reader_DiscoversBooksBorrowedTogether_WithMostBorrowedBook()
    {
        var mostBorrowed = (await _client.GetFromJsonAsync<Book[]>("/api/books/most-borrowed?top=1"))!.Single();

        var related = await _client.GetFromJsonAsync<RelatedBook[]>($"/api/books/{mostBorrowed.BookId}/also-borrowed");

        Assert.NotEmpty(related!);
        Assert.DoesNotContain(related!, book => book.BookId == mostBorrowed.BookId);
        Assert.Equal(related!.OrderByDescending(book => book.BorrowCount), related);
    }

    [Fact]
    public async Task AlsoBorrowed_RanksOtherBooksByBorrowCount()
    {
        var related = await _client.GetFromJsonAsync<RelatedBook[]>("/api/books/1/also-borrowed");

        Assert.Equal(
            [
                new RelatedBook(3, "1984", 4),
                new RelatedBook(7, "The Great Gatsby", 2),
                new RelatedBook(4, "The Hobbit", 1),
                new RelatedBook(5, "Dune", 1),
            ],
            related!);
    }

    private const string NotFoundDetail = "The requested resource was not found.";
    private const string InvalidDetail = "The request is invalid. Check the query parameters.";

    [Theory]
    [InlineData("/api/users/999/books/1/reading-pace", HttpStatusCode.NotFound, NotFoundDetail)]
    [InlineData("/api/users/2/books/5/reading-pace", HttpStatusCode.NotFound, NotFoundDetail)] // book still on loan
    [InlineData("/api/books/999/also-borrowed", HttpStatusCode.NotFound, NotFoundDetail)]
    [InlineData("/api/users/top-borrowers?from=2026-02-01&to=2026-01-01", HttpStatusCode.BadRequest, InvalidDetail)]
    [InlineData("/api/books/most-borrowed?top=101", HttpStatusCode.BadRequest, InvalidDetail)]
    public async Task ServiceErrors_SurfaceAsProblemDetails(string url, HttpStatusCode expected, string detail)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<Problem>();
        Assert.Equal(new Problem((int)expected, problem!.Title, detail), problem);
    }
}
