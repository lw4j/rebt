using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Google.Protobuf;
using Grpc.Core;
using Library.Api.Endpoints;
using Library.Api.Grpc;
using Library.Contracts.V1;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Library.FunctionalTests;

/// <summary>
/// Exercises the real gRPC client pipeline (retry policy, deadline) against a fake upstream at the HTTP level.
/// </summary>
public sealed class UpstreamRetryTests : IDisposable
{
    private readonly FakeUpstreamHandler _upstream = new();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public UpstreamRetryTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureTestServices(services => services.ConfigureAll<HttpClientFactoryOptions>(options =>
                options.HttpMessageHandlerBuilderActions.Add(handlers => handlers.PrimaryHandler = _upstream)));
        });
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task TransientUnavailable_IsRetried()
    {
        _upstream.FailuresBeforeSuccess = 1;

        var response = await _client.GetAsync("/api/books/most-borrowed");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([new MostBorrowedBookResponse(3, "1984", 6)],
            (await response.Content.ReadFromJsonAsync<MostBorrowedBookResponse[]>())!);
        Assert.Equal(2, _upstream.Attempts);
    }

    [Fact]
    public async Task PersistentUnavailable_GivesUpAfterMaxAttempts()
    {
        _upstream.FailuresBeforeSuccess = int.MaxValue;

        var response = await _client.GetAsync("/api/books/most-borrowed");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(UpstreamServiceConfig.MaxAttempts, _upstream.Attempts);
    }

    [Fact]
    public async Task NonTransientError_IsNotRetried()
    {
        _upstream.FailuresBeforeSuccess = int.MaxValue;
        _upstream.FailureStatus = StatusCode.Internal;

        var response = await _client.GetAsync("/api/books/most-borrowed");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(1, _upstream.Attempts);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>
    /// Speaks just enough of the gRPC wire protocol: trailers-only error responses and a single unary response message.
    /// </summary>
    private sealed class FakeUpstreamHandler : HttpMessageHandler
    {
        private int _attempts;

        public int FailuresBeforeSuccess { get; set; }

        public StatusCode FailureStatus { get; set; } = StatusCode.Unavailable;

        public int Attempts => _attempts;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var attempt = Interlocked.Increment(ref _attempts);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Version = HttpVersion.Version20,
                RequestMessage = request,
            };

            if (attempt <= FailuresBeforeSuccess)
            {
                response.Content = GrpcContent([]);
                response.Headers.Add("grpc-status", ((int)FailureStatus).ToString());
                response.Headers.Add("grpc-message", "upstream failure");
                return Task.FromResult(response);
            }

            var message = new GetMostBorrowedBooksResponse
            {
                Books = { new BookBorrowCount { BookId = 3, Title = "1984", BorrowCount = 6 } },
            }.ToByteArray();
            var frame = new byte[5 + message.Length];
            BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(1, 4), (uint)message.Length);
            message.CopyTo(frame, 5);

            response.Content = GrpcContent(frame);
            response.TrailingHeaders.Add("grpc-status", "0");
            return Task.FromResult(response);
        }

        private static ByteArrayContent GrpcContent(byte[] body)
        {
            var content = new ByteArrayContent(body);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
            return content;
        }
    }
}
