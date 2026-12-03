using System.Net;
using System.Net.Http.Json;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Library.Api.Endpoints;
using Library.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Library.FunctionalTests;

public sealed class InsightsEndpointsTests : ApiTest
{
    [Fact]
    public async Task MostBorrowed_ReturnsBooks()
    {
        Insights.Setup(c => c.GetMostBorrowedBooksAsync(
                It.IsAny<GetMostBorrowedBooksRequest>(), null, null, It.IsAny<CancellationToken>()))
            .Returns(GrpcCalls.Success(new GetMostBorrowedBooksResponse
            {
                Books = { new BookBorrowCount { BookId = 3, Title = "1984", BorrowCount = 5 } },
            }));

        var result = await Client.GetFromJsonAsync<MostBorrowedBookResponse[]>("/api/books/most-borrowed");

        Assert.Equal([new MostBorrowedBookResponse(3, "1984", 5)], result!);
    }

    [Theory]
    [InlineData("/api/books/most-borrowed", 0)]
    [InlineData("/api/books/most-borrowed?top=5", 5)]
    public async Task MostBorrowed_ForwardsTop_ZeroMeaningDefault(string url, int expectedTop)
    {
        Insights.Setup(c => c.GetMostBorrowedBooksAsync(
                It.IsAny<GetMostBorrowedBooksRequest>(), null, null, It.IsAny<CancellationToken>()))
            .Returns(GrpcCalls.Success(new GetMostBorrowedBooksResponse()));

        var response = await Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Insights.Verify(c => c.GetMostBorrowedBooksAsync(
            It.Is<GetMostBorrowedBooksRequest>(r => r.Top == expectedTop), null, null, It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task TopBorrowers_ConvertsTimeFrameToUtc()
    {
        Insights.Setup(c => c.GetTopBorrowersAsync(
                It.IsAny<GetTopBorrowersRequest>(), null, null, It.IsAny<CancellationToken>()))
            .Returns(GrpcCalls.Success(new GetTopBorrowersResponse
            {
                Borrowers = { new UserBorrowCount { UserId = 1, Name = "Alice", Email = "alice@example.com", BorrowCount = 4 } },
            }));

        var result = await Client.GetFromJsonAsync<TopBorrowerResponse[]>(
            "/api/users/top-borrowers?from=2026-01-01&to=2026-02-01T02:00:00%2B02:00&top=3");

        Assert.Equal([new TopBorrowerResponse(1, "Alice", "alice@example.com", 4)], result!);
        Insights.Verify(c => c.GetTopBorrowersAsync(
            It.Is<GetTopBorrowersRequest>(r =>
                r.From == Timestamp.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)) &&
                r.To == Timestamp.FromDateTime(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)) &&
                r.Top == 3),
            null, null, It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("/api/users/top-borrowers?to=2026-02-01", "from")]
    [InlineData("/api/users/top-borrowers?from=2026-01-01", "to")]
    [InlineData("/api/users/top-borrowers?from=yesterday&to=2026-02-01", "from")]
    [InlineData("/api/books/most-borrowed?top=many", "top")]
    public async Task InvalidQueryParameters_Return400_NamingParameter_WithoutCallingService(
        string url, string parameter)
    {
        var response = await Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(400, problem!.Status);
        Assert.Contains($" {parameter}\"", problem.Detail);
        Insights.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ReadingPace_ForwardsRouteValues_AndRoundsPace()
    {
        Insights.Setup(c => c.GetReadingPaceAsync(
                It.Is<GetReadingPaceRequest>(r => r.UserId == 7 && r.BookId == 9), null, null, It.IsAny<CancellationToken>()))
            .Returns(GrpcCalls.Success(new GetReadingPaceResponse
            {
                UserId = 7,
                BookId = 9,
                PagesPerDay = 137.33333333,
            }));

        var result = await Client.GetFromJsonAsync<ReadingPaceResponse>("/api/users/7/books/9/reading-pace");

        Assert.Equal(new ReadingPaceResponse(7, 9, 137.33), result);
    }

    [Fact]
    public async Task AlsoBorrowed_ForwardsBookIdAndTop()
    {
        Insights.Setup(c => c.GetAlsoBorrowedBooksAsync(
                It.Is<GetAlsoBorrowedBooksRequest>(r => r.BookId == 1 && r.Top == 2), null, null, It.IsAny<CancellationToken>()))
            .Returns(GrpcCalls.Success(new GetAlsoBorrowedBooksResponse
            {
                Books = { new CoBorrowedBookCount { BookId = 3, Title = "1984", BorrowCount = 4 } },
            }));

        var result = await Client.GetFromJsonAsync<AlsoBorrowedBookResponse[]>("/api/books/1/also-borrowed?top=2");

        Assert.Equal([new AlsoBorrowedBookResponse(3, "1984", 4)], result!);
    }

    [Fact]
    public async Task NonNumericRouteValue_Returns404()
    {
        var response = await Client.GetAsync("/api/books/abc/also-borrowed");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Insights.VerifyNoOtherCalls();
    }
}
