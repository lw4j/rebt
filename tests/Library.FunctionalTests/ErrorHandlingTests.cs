using System.Net;
using System.Net.Http.Json;
using Grpc.Core;
using Library.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace Library.FunctionalTests;

public sealed class ErrorHandlingTests : ApiTest
{
    [Theory]
    [InlineData(StatusCode.NotFound, HttpStatusCode.NotFound, "The requested resource was not found.")]
    [InlineData(StatusCode.InvalidArgument, HttpStatusCode.BadRequest, "The request is invalid. Check the query parameters.")]
    public async Task ClientErrors_ReturnPublicMessage_AndLogServiceMessage(
        StatusCode grpcStatus, HttpStatusCode expected, string publicDetail)
    {
        SetupReadingPaceFailure(grpcStatus, "internal service wording");

        var response = await Client.GetAsync("/api/users/1/books/2/reading-pace");

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)expected, problem!.Status);
        Assert.Equal(publicDetail, problem.Detail);
        var entry = Assert.Single(RpcErrorLog.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("internal service wording", entry.Message);
    }

    [Theory]
    [InlineData(StatusCode.Unavailable, HttpStatusCode.ServiceUnavailable)]
    [InlineData(StatusCode.DeadlineExceeded, HttpStatusCode.GatewayTimeout)]
    [InlineData(StatusCode.Internal, HttpStatusCode.BadGateway)]
    public async Task ServerErrors_HideServiceMessage(StatusCode grpcStatus, HttpStatusCode expected)
    {
        SetupReadingPaceFailure(grpcStatus, "connection refused to 10.0.0.5");

        var response = await Client.GetAsync("/api/users/1/books/2/reading-pace");

        Assert.Equal(expected, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Null(problem!.Detail);
        var entry = Assert.Single(RpcErrorLog.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("connection refused to 10.0.0.5", entry.Message);
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OpenApiDocument_DescribesAllEndpoints()
    {
        var document = await Client.GetStringAsync("/openapi/v1.json");

        Assert.Contains("/api/books/most-borrowed", document);
        Assert.Contains("/api/users/top-borrowers", document);
        Assert.Contains("/api/users/{userId}/books/{bookId}/reading-pace", document);
        Assert.Contains("/api/books/{bookId}/also-borrowed", document);
    }

    [Theory]
    [InlineData("/api/books/most-borrowed", "200,400,499,502,503,504")]
    [InlineData("/api/users/top-borrowers", "200,400,499,502,503,504")]
    [InlineData("/api/users/{userId}/books/{bookId}/reading-pace", "200,400,404,499,502,503,504")]
    [InlineData("/api/books/{bookId}/also-borrowed", "200,400,404,499,502,503,504")]
    public async Task OpenApiDocument_DescribesProblemResponses(string path, string expectedStatusCodes)
    {
        using var document = System.Text.Json.JsonDocument.Parse(await Client.GetStringAsync("/openapi/v1.json"));

        var responses = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty("get").GetProperty("responses");

        Assert.Equal(expectedStatusCodes, string.Join(",", responses.EnumerateObject().Select(r => r.Name).Order()));
    }

    [Fact]
    public async Task SwaggerUi_IsServed()
    {
        var response = await Client.GetAsync("/swagger/index.html");

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    private void SetupReadingPaceFailure(StatusCode code, string detail) =>
        Insights.Setup(c => c.GetReadingPaceAsync(
                It.IsAny<GetReadingPaceRequest>(), null, null, It.IsAny<CancellationToken>()))
            .Returns(GrpcCalls.Failure<GetReadingPaceResponse>(code, detail));
}
