using Xunit;
using Library.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Library.Testing;

/// <summary>
/// Starts a disposable PostgreSQL container shared by all tests in a collection.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public LibraryDbContext CreateDbContext() => CreateDbContext(ConnectionString);

    public static LibraryDbContext CreateDbContext(string connectionString) =>
        new(new DbContextOptionsBuilder<LibraryDbContext>().UseLibraryDatabase(connectionString).Options);

    /// <summary>
    /// Creates a new, empty database in the same container and returns its connection string.
    /// </summary>
    public async Task<string> CreateEmptyDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await command.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = name }.ConnectionString;
    }

    public async Task MigrateAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Removes all rows and resets identity sequences so each test starts from an empty schema.
    /// </summary>
    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE borrowed_books, book_copies, books, users RESTART IDENTITY CASCADE;");
    }
}
