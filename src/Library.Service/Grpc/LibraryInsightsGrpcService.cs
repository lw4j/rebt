using Grpc.Core;
using Library.Service.Insights;
using Proto = Library.Contracts.V1;

namespace Library.Service.Grpc;

/// <summary>
/// gRPC transport for <see cref="IInsightsService"/>: maps protobuf messages to and from domain models.
/// </summary>
public sealed class LibraryInsightsGrpcService(IInsightsService insights)
    : Proto.LibraryInsightsService.LibraryInsightsServiceBase
{
    public override async Task<Proto.GetMostBorrowedBooksResponse> GetMostBorrowedBooks(
        Proto.GetMostBorrowedBooksRequest request, ServerCallContext context)
    {
        var books = await insights.GetMostBorrowedBooksAsync(request.Top, context.CancellationToken);

        return new Proto.GetMostBorrowedBooksResponse
        {
            Books =
            {
                books.Select(b => new Proto.BookBorrowCount
                {
                    BookId = b.BookId,
                    Title = b.Title,
                    BorrowCount = b.BorrowCount,
                }),
            },
        };
    }

    public override async Task<Proto.GetTopBorrowersResponse> GetTopBorrowers(
        Proto.GetTopBorrowersRequest request, ServerCallContext context)
    {
        if (request.From is null || request.To is null)
        {
            throw new InvalidQueryException("'from' and 'to' are required.");
        }

        var borrowers = await insights.GetTopBorrowersAsync(
            request.From.ToDateTime(), request.To.ToDateTime(), request.Top, context.CancellationToken);

        return new Proto.GetTopBorrowersResponse
        {
            Borrowers =
            {
                borrowers.Select(b => new Proto.UserBorrowCount
                {
                    UserId = b.UserId,
                    Name = b.Name,
                    Email = b.Email,
                    BorrowCount = b.BorrowCount,
                }),
            },
        };
    }

    public override async Task<Proto.GetReadingPaceResponse> GetReadingPace(
        Proto.GetReadingPaceRequest request, ServerCallContext context)
    {
        var pace = await insights.GetReadingPaceAsync(request.UserId, request.BookId, context.CancellationToken);

        return new Proto.GetReadingPaceResponse
        {
            UserId = pace.UserId,
            BookId = pace.BookId,
            PagesPerDay = pace.PagesPerDay,
        };
    }

    public override async Task<Proto.GetAlsoBorrowedBooksResponse> GetAlsoBorrowedBooks(
        Proto.GetAlsoBorrowedBooksRequest request, ServerCallContext context)
    {
        var books = await insights.GetAlsoBorrowedBooksAsync(request.BookId, request.Top, context.CancellationToken);

        return new Proto.GetAlsoBorrowedBooksResponse
        {
            Books =
            {
                books.Select(b => new Proto.CoBorrowedBookCount
                {
                    BookId = b.BookId,
                    Title = b.Title,
                    BorrowCount = b.BorrowCount,
                }),
            },
        };
    }
}
