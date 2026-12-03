using Library.Testing;

namespace Library.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<MigratedPostgresFixture>
{
    public const string Name = "Database";
}

public sealed class MigratedPostgresFixture : IAsyncLifetime
{
    public PostgresFixture Postgres { get; } = new();

    public async Task InitializeAsync()
    {
        await Postgres.InitializeAsync();
        await Postgres.MigrateAsync();
    }

    public Task DisposeAsync() => Postgres.DisposeAsync();
}

/// <summary>
/// Base class that gives every test an empty, migrated database.
/// </summary>
[Collection(DatabaseCollection.Name)]
public abstract class DatabaseTest(MigratedPostgresFixture fixture) : IAsyncLifetime
{
    protected PostgresFixture Postgres => fixture.Postgres;

    public Task InitializeAsync() => Postgres.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
