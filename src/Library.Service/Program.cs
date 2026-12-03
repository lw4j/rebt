using Library.Data;
using Library.Service.Data;
using Library.Service.Grpc;
using Library.Service.Insights;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddScoped<IInsightsService, InsightsService>();

builder.Services.AddGrpc(options => options.Interceptors.Add<ExceptionMappingInterceptor>());
builder.Services.AddGrpcHealthChecks().AddDbContextCheck<LibraryDbContext>();

var app = builder.Build();

app.UseSerilogRequestLogging();

app.MapGrpcService<LibraryInsightsGrpcService>();
app.MapGrpcHealthChecksService();

try
{
    await app.Services.EnsureSchemaIsCurrentAsync();
}
catch (Exception ex)
{
    // Exit explicitly: an exception escaping after Build() leaves the process hanging instead of terminating.
    app.Logger.LogCritical(ex, "Startup check failed");
    return 1;
}

await app.RunAsync();
return 0;
