using Library.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Service.Data;

public static class SchemaVerification
{
    /// <summary>
    /// Fails fast when the database is missing migrations this build depends on, i.e. provisioning did not run.
    /// A database that is ahead of this build is accepted, so a newer schema can be rolled out before the service.
    /// </summary>
    public static async Task EnsureSchemaIsCurrentAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
        {
            throw new InvalidOperationException(
                $"Database schema is out of date (pending migrations: {string.Join(", ", pending)}). " +
                "Run Library.Provisioning before starting the service.");
        }
    }
}
