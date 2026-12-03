using Google.Protobuf.WellKnownTypes;
using Library.Contracts.V1;
using Microsoft.AspNetCore.Http.HttpResults;
using InsightsClient = Library.Contracts.V1.LibraryInsightsService.LibraryInsightsServiceClient;

namespace Library.Api.Endpoints;

public static class InsightsEndpoints
{
    public static IEndpointRouteBuilder MapInsightsEndpoints(this IEndpointRouteBuilder app)
    {
        // Error responses written by the exception handlers (see RpcExceptionHandler) for every endpoint.
        var api = app.MapGroup("/api").WithTags("Insights")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status499ClientClosedRequest)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        api.MapGet("/books/most-borrowed", GetMostBorrowedBooks)
            .WithSummary("Books ranked by number of loans across all their copies.");

        api.MapGet("/users/top-borrowers", GetTopBorrowers)
            .WithSummary("Users ranked by number of loans started within [from, to).");

        api.MapGet("/users/{userId:int}/books/{bookId:int}/reading-pace", GetReadingPace)
            .WithSummary("Pages per day for the user's latest returned loan of the book; 404 if there is none.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapGet("/books/{bookId:int}/also-borrowed", GetAlsoBorrowedBooks)
            .WithSummary("Other books borrowed by users who borrowed this book, ranked by how many times those users borrowed them.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<MostBorrowedBookResponse[]>> GetMostBorrowedBooks(
        InsightsClient client, int? top, CancellationToken cancellationToken)
    {
        var response = await client.GetMostBorrowedBooksAsync(
            new GetMostBorrowedBooksRequest { Top = top ?? 0 }, cancellationToken: cancellationToken);

        return TypedResults.Ok(response.Books
            .Select(b => new MostBorrowedBookResponse(b.BookId, b.Title, b.BorrowCount))
            .ToArray());
    }

    private static async Task<Ok<TopBorrowerResponse[]>> GetTopBorrowers(
        InsightsClient client, UtcTimestamp from, UtcTimestamp to, int? top, CancellationToken cancellationToken)
    {
        var response = await client.GetTopBorrowersAsync(
            new GetTopBorrowersRequest
            {
                From = Timestamp.FromDateTime(from.Value),
                To = Timestamp.FromDateTime(to.Value),
                Top = top ?? 0,
            },
            cancellationToken: cancellationToken);

        return TypedResults.Ok(response.Borrowers
            .Select(b => new TopBorrowerResponse(b.UserId, b.Name, b.Email, b.BorrowCount))
            .ToArray());
    }

    private static async Task<Ok<ReadingPaceResponse>> GetReadingPace(
        InsightsClient client, int userId, int bookId, CancellationToken cancellationToken)
    {
        var response = await client.GetReadingPaceAsync(
            new GetReadingPaceRequest { UserId = userId, BookId = bookId }, cancellationToken: cancellationToken);

        return TypedResults.Ok(new ReadingPaceResponse(
            response.UserId,
            response.BookId,
            Math.Round(response.PagesPerDay, 2)));
    }

    private static async Task<Ok<AlsoBorrowedBookResponse[]>> GetAlsoBorrowedBooks(
        InsightsClient client, int bookId, int? top, CancellationToken cancellationToken)
    {
        var response = await client.GetAlsoBorrowedBooksAsync(
            new GetAlsoBorrowedBooksRequest { BookId = bookId, Top = top ?? 0 }, cancellationToken: cancellationToken);

        return TypedResults.Ok(response.Books
            .Select(b => new AlsoBorrowedBookResponse(b.BookId, b.Title, b.BorrowCount))
            .ToArray());
    }
}
