using Microsoft.EntityFrameworkCore;

namespace Library.Data;

public static class DbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Single place for the provider setup, shared by the app, design-time tooling and tests.
    /// </summary>
    public static DbContextOptionsBuilder UseLibraryDatabase(this DbContextOptionsBuilder builder, string connectionString) =>
        builder
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

    public static DbContextOptionsBuilder<TContext> UseLibraryDatabase<TContext>(
        this DbContextOptionsBuilder<TContext> builder, string connectionString)
        where TContext : DbContext =>
        (DbContextOptionsBuilder<TContext>)(((DbContextOptionsBuilder)builder).UseLibraryDatabase(connectionString));
}
