using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using DotNet.Testcontainers.Networks;
using Testcontainers.PostgreSql;

namespace Library.SystemTests;

[CollectionDefinition(Name)]
public sealed class SystemCollection : ICollectionFixture<LibraryStackFixture>
{
    public const string Name = "System";
}

/// <summary>
/// Builds the real Docker images and runs Postgres, the provisioning job, the gRPC service and the HTTP API on a
/// private network, mirroring docker-compose.yml. Set <c>SYSTEM_TESTS_BASE_URL</c> to test an already running stack
/// (seeded with demo data) instead.
/// </summary>
public sealed class LibraryStackFixture : IAsyncLifetime
{
    private const string BaseUrlVariable = "SYSTEM_TESTS_BASE_URL";
    private const int AppPort = 8080;
    private const string ConnectionString = "Host=postgres;Port=5432;Database=library;Username=library;Password=library";

    private readonly List<IContainer> _containers = [];
    private INetwork? _network;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var baseUrl = Environment.GetEnvironmentVariable(BaseUrlVariable);
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            Client = new HttpClient { BaseAddress = new Uri(baseUrl) };
            return;
        }

        try
        {
            await StartStackAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to start the system under test.{await CollectLogsAsync()}", ex);
        }
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        foreach (var container in Enumerable.Reverse(_containers))
        {
            await container.DisposeAsync();
        }

        if (_network is not null)
        {
            await _network.DisposeAsync();
        }
    }

    private async Task StartStackAsync()
    {
        var serviceImage = BuildImage("src/Library.Service/Dockerfile", "library-service");
        var apiImage = BuildImage("src/Library.Api/Dockerfile", "library-api");
        _network = new NetworkBuilder().Build();

        await Task.WhenAll(
            ProvisioningImage.Value, serviceImage.CreateAsync(), apiImage.CreateAsync(), _network.CreateAsync());

        var postgres = new PostgreSqlBuilder("postgres:17-alpine")
            .WithNetwork(_network)
            .WithNetworkAliases("postgres")
            .WithDatabase("library")
            .WithUsername("library")
            .WithPassword("library")
            .Build();
        await StartAsync(postgres);

        var provisioning = CreateProvisioning(ConnectionString, _network);
        await StartAsync(provisioning);
        var exitCode = await provisioning.GetExitCodeAsync();
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Provisioning exited with code {exitCode}.");
        }

        // The image HEALTHCHECK runs grpc_health_probe, which reports healthy once the database is reachable.
        var service = new ContainerBuilder(serviceImage)
            .WithNetwork(_network)
            .WithNetworkAliases("service")
            .WithEnvironment("ConnectionStrings__Library", ConnectionString)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilContainerIsHealthy())
            .Build();
        await StartAsync(service);

        var api = new ContainerBuilder(apiImage)
            .WithNetwork(_network)
            .WithEnvironment("LibraryService__Address", $"http://service:{AppPort}")
            .WithPortBinding(AppPort, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(AppPort).ForPath("/health")))
            .Build();
        await StartAsync(api);

        Client = new HttpClient
        {
            BaseAddress = new UriBuilder(Uri.UriSchemeHttp, api.Hostname, api.GetMappedPublicPort(AppPort)).Uri,
        };
    }

    /// <summary>
    /// Runs the provisioning job to completion and returns its exit code.
    /// </summary>
    public async Task<long> RunProvisioningAsync(string connectionString)
    {
        await ProvisioningImage.Value;
        await using var provisioning = CreateProvisioning(connectionString, network: null);
        await provisioning.StartAsync();
        return await provisioning.GetExitCodeAsync();
    }

    private static readonly Lazy<Task> ProvisioningImage = new(() =>
        BuildImage("src/Library.Provisioning/Dockerfile", "library-provisioning").CreateAsync());

    private static IContainer CreateProvisioning(string connectionString, INetwork? network)
    {
        var builder = new ContainerBuilder("library-provisioning:system-tests")
            .WithEnvironment("ConnectionStrings__Library", connectionString);

        return (network is null ? builder : builder.WithNetwork(network)).Build();
    }

    private static IFutureDockerImage BuildImage(string dockerfile, string name) =>
        new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetGitDirectory(), string.Empty)
            .WithDockerfile(dockerfile)
            .WithName($"{name}:system-tests")
            .WithCleanUp(false)
            .Build();

    private async Task StartAsync(IContainer container)
    {
        _containers.Add(container);
        await container.StartAsync();
    }

    private async Task<string> CollectLogsAsync()
    {
        var logs = new System.Text.StringBuilder();
        foreach (var container in _containers)
        {
            var (stdout, stderr) = await container.GetLogsAsync();
            logs.AppendLine().AppendLine($"===== {container.Image.FullName} =====").Append(stdout).Append(stderr);
        }

        return logs.ToString();
    }
}
