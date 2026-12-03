using Library.Api.ErrorHandling;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using InsightsClient = Library.Contracts.V1.LibraryInsightsService.LibraryInsightsServiceClient;

namespace Library.FunctionalTests;

/// <summary>
/// Hosts the HTTP API in memory with the gRPC service layer replaced by a mock.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public Mock<InsightsClient> Insights { get; } = new();

    public CapturingLogger<RpcExceptionHandler> RpcErrorLog { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Insights.Object);
            services.AddSingleton<ILogger<RpcExceptionHandler>>(RpcErrorLog);
        });
    }
}

/// <summary>
/// Gives every test a fresh API host and mock, so setups never leak between tests.
/// </summary>
public abstract class ApiTest : IDisposable
{
    private readonly ApiFactory _factory = new();

    protected ApiTest()
    {
        Client = _factory.CreateClient();
    }

    protected HttpClient Client { get; }

    protected Mock<InsightsClient> Insights => _factory.Insights;

    protected CapturingLogger<RpcExceptionHandler> RpcErrorLog => _factory.RpcErrorLog;

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
    }
}
