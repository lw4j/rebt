using Library.Data;
using Library.Provisioning;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

// Run-once job: exits 0 when the database is ready for the workloads, non-zero otherwise, so the orchestrator
// (compose `service_completed_successfully`, a Kubernetes init container or Job) can halt the deployment.
// Content root is the output folder (where appsettings*.json are copied), not the current directory, so
// `dotnet run --project ...` from the repo root finds the configuration.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddDbContext<LibraryDbContext>((services, options) =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("Library");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Connection string 'Library' is not configured.");
    }

    options.UseLibraryDatabase(connectionString);
});

builder.Services.AddScoped<DatabaseProvisioner>();

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILogger<Program>>();

// If provisioning fails, the orchestrator (compose `service_completed_successfully`,
// a Kubernetes init container or Job) can halt the deployment.
try
{
    await using var scope = host.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseProvisioner>().RunAsync();
    logger.LogInformation("Provisioning completed");
    return 0;
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Provisioning failed");
    return 1;
}
