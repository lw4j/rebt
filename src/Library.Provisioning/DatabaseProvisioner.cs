using Library.Data;
using Library.Provisioning.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Provisioning;

/// <summary>
/// Brings the database to the schema expected by the current release and seeds demo data into an empty database.
/// Safe to run repeatedly: applied migrations are skipped and seeding only happens on an empty database.
/// </summary>
public sealed class DatabaseProvisioner(
    LibraryDbContext db, ILogger<DatabaseProvisioner> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        logger.LogInformation("Applying {Count} pending migration(s): {Migrations}", pending.Count, pending);
        await db.Database.MigrateAsync(cancellationToken);

        // Seed if no data is there, otherwise ignore.        
        // Additional settings could be added to control seeding, but this is a demo app so we keep it simple.
        if (await db.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Database already contains data; skipping demo data");
            return;
        }

        logger.LogInformation("Seeding demo data");
        await SeedDemoDataAsync(cancellationToken);
    }

    private async Task SeedDemoDataAsync(CancellationToken cancellationToken)
    {
        var data = DemoData.Create();
        db.Users.AddRange(data.Users);
        db.Books.AddRange(data.Books);
        db.BorrowedBooks.AddRange(data.Loans);
        await db.SaveChangesAsync(cancellationToken);

        // Explicit user and book ids bypass the identity sequences; move them past the seeded rows.
        await db.Database.ExecuteSqlRawAsync(
            """
            SELECT setval(pg_get_serial_sequence('users', 'id'), (SELECT MAX(id) FROM users));
            SELECT setval(pg_get_serial_sequence('books', 'id'), (SELECT MAX(id) FROM books));
            """,
            cancellationToken);
    }
}
