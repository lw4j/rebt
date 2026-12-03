using Library.Data;
using Library.Data.Entities;
using Library.Provisioning;
using Library.Provisioning.Seeding;
using Library.Service.Data;
using Library.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Library.IntegrationTests;

/// <summary>
/// Each test gets its own empty database, because provisioning starts from a database without a schema.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ProvisioningTests(MigratedPostgresFixture fixture)
{
    [Fact]
    public async Task Provisioning_MigratesAndSeedsDemoData_AndIsIdempotent()
    {
        var connectionString = await fixture.Postgres.CreateEmptyDatabaseAsync();

        await ProvisionAsync(connectionString);
        await ProvisionAsync(connectionString);

        await using var db = PostgresFixture.CreateDbContext(connectionString);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var demo = DemoData.Create();
        Assert.Equal(demo.Users.Count, await db.Users.CountAsync());
        Assert.Equal(demo.Books.Sum(b => b.Copies.Count), await db.BookCopies.CountAsync());
        Assert.Equal(demo.Loans.Count, await db.BorrowedBooks.CountAsync());
    }

    [Fact]
    public async Task Provisioning_MovesIdentitySequencesPastSeededRows()
    {
        var connectionString = await fixture.Postgres.CreateEmptyDatabaseAsync();
        await ProvisionAsync(connectionString);

        await using var db = PostgresFixture.CreateDbContext(connectionString);
        var user = new User { Name = "New", Email = "new@example.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        Assert.Equal(DemoData.Create().Users.Max(u => u.Id) + 1, user.Id);
    }

    [Fact]
    public async Task ServiceSchemaCheck_FailsUntilDatabaseIsProvisioned()
    {
        var connectionString = await fixture.Postgres.CreateEmptyDatabaseAsync();
        await using var services = new ServiceCollection()
            .AddDbContext<LibraryDbContext>(o => o.UseLibraryDatabase(connectionString))
            .BuildServiceProvider();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => services.EnsureSchemaIsCurrentAsync());
        Assert.Contains("pending migrations", ex.Message);

        await ProvisionAsync(connectionString);
        await services.EnsureSchemaIsCurrentAsync();
    }

    private static async Task ProvisionAsync(string connectionString)
    {
        await using var db = PostgresFixture.CreateDbContext(connectionString);
        var provisioner = new DatabaseProvisioner(db, NullLogger<DatabaseProvisioner>.Instance);

        await provisioner.RunAsync();
    }
}
